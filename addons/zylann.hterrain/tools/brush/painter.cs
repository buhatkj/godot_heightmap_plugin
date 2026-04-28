using Godot;
using System;
using System.Collections.Generic;
using GodotDict = Godot.Collections.Dictionary;

[Tool]
public partial class HTPainter : Node
{
	// All painting shaders can use these common parameters
	public const string SHADER_PARAM_SRC_TEXTURE = "u_src_texture";
	public const string SHADER_PARAM_SRC_RECT = "u_src_rect";
	public const string SHADER_PARAM_OPACITY = "u_opacity";

	public const int UNDO_CHUNK_SIZE = 64;

	private static readonly string[] _API_SHADER_PARAMS = {
		SHADER_PARAM_SRC_TEXTURE,
		SHADER_PARAM_SRC_RECT,
		SHADER_PARAM_OPACITY
	};

	// Emitted when a region of the painted texture actually changed.
	// Note 1: the image might not have changed yet at this point.
	// Note 2: the user could still be in the middle of dragging the brush.
	[Signal]
	public delegate void TextureRegionChangedEventHandler(Rect2 rect);

	// Godot doesn't support 32-bit float rendering, so painting is limited to 16-bit depth.
	private static readonly Image.Format[] _hdrFormats = {
		Image.Format.Rh,
		Image.Format.Rgh,
		Image.Format.Rgbh,
		Image.Format.Rgbah
	};

	private static readonly Image.Format[] _supportedFormats = {
		Image.Format.R8,
		Image.Format.Rg8,
		Image.Format.Rgb8,
		Image.Format.Rgba8,
		Image.Format.L8
	};

	// - SubViewport (size of edited region + margin to allow quad rotation)
	//   |- Background
	//   |    Fills pixels with unmodified source image.
	//   |- Brush sprite
	//        Size of actual brush, scaled/rotated, modifies source image.
	//        Assigned texture is the brush texture, src image is a shader param

	private SubViewport _viewport;
	private Sprite2D _viewportBgSprite;
	private Sprite2D _viewportBrushSprite;
	private int _brushSize = 32;
	private float _brushScale = 1.0f;
	private Vector2 _brushPosition;
	private float _brushOpacity = 1.0f;
	private ImageTexture _brushTexture;
	private Vector2 _lastBrushPosition;
	private ShaderMaterial _brushMaterial = new ShaderMaterial();
	private ShaderMaterial _noBlendMaterial;
	private Image _image;
	private ImageTexture _texture;
	private bool _cmdPaint = false;
	private bool _pendingPaintRender = false;
	private Dictionary<Vector2, bool> _modifiedChunks = new Dictionary<Vector2, bool>();
	private Dictionary<string, bool> _modifiedShaderParams = new Dictionary<string, bool>();

	private TextureRect _debugDisplay;
	private HTLoggerBase _logger;

	public override void _EnterTree()
	{
		_logger = HTLogger.GetFor(this);

		_viewport = new SubViewport();
		_viewport.Size = new Vector2I(_brushSize, _brushSize);
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		_viewport.RenderTargetClearMode = SubViewport.ClearMode.Once;
		_viewport.TransparentBg = true;

		// There is no "blend_disabled" option on standard CanvasItemMaterial...
		_noBlendMaterial = new ShaderMaterial();
		_noBlendMaterial.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/no_blend.gdshader");
		_viewportBgSprite = new Sprite2D();
		_viewportBgSprite.Centered = false;
		_viewportBgSprite.Material = _noBlendMaterial;
		_viewport.AddChild(_viewportBgSprite);

		_viewportBrushSprite = new Sprite2D();
		_viewportBrushSprite.Centered = true;
		_viewportBrushSprite.Material = _brushMaterial;
		_viewportBrushSprite.Position = _viewport.Size / 2.0f;
		_viewport.AddChild(_viewportBrushSprite);

		AddChild(_viewport);
	}

	public void SetDebugDisplay(TextureRect dd)
	{
		_debugDisplay = dd;
		_debugDisplay.Texture = _viewport.GetTexture();
	}

	public void SetImage(Image image, ImageTexture texture)
	{
		GDCompat.AssertMsg((image == null && texture == null) || (image != null && texture != null),
			"Image and texture must both be null or both be non-null");
		_image = image;
		_texture = texture;
		_viewportBgSprite.Texture = _texture;
		_brushMaterial.SetShaderParameter(SHADER_PARAM_SRC_TEXTURE, _texture);
		if (image != null)
		{
			if (image.GetFormat() == Image.Format.Rf || image.GetFormat() == Image.Format.Rh)
			{
				_noBlendMaterial.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/no_blend_rf.gdshader");
			}
			else
			{
				_noBlendMaterial.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/no_blend.gdshader");
			}
		}
	}

	public void SetBrushSize(int newSize)
	{
		_brushSize = newSize;
	}

	public int GetBrushSize()
	{
		return _brushSize;
	}

	public void SetBrushRotation(float rotation)
	{
		_viewportBrushSprite.Rotation = rotation;
	}

	public float GetBrushRotation()
	{
		return _viewportBgSprite.Rotation;
	}

	public void SetBrushScale(float s)
	{
		_brushScale = Mathf.Clamp(s, 0.0f, 1.0f);
	}

	public float GetBrushScale()
	{
		return _viewportBgSprite.Scale.X;
	}

	public void SetBrushOpacity(float opacity)
	{
		_brushOpacity = Mathf.Clamp(opacity, 0.0f, 1.0f);
	}

	public float GetBrushOpacity()
	{
		return _brushOpacity;
	}

	public void SetBrushTexture(ImageTexture texture)
	{
		_viewportBrushSprite.Texture = texture;
	}

	public void SetBrushShader(Shader shader)
	{
		if (_brushMaterial.Shader != shader)
		{
			_brushMaterial.Shader = shader;
		}
	}

	public void SetBrushShaderParam(string p, Variant v)
	{
		GDCompat.AssertMsg(!System.Array.Exists(_API_SHADER_PARAMS, x => x == p),
			"Cannot set API shader param via SetBrushShaderParam");
		_modifiedShaderParams[p] = true;
		_brushMaterial.SetShaderParameter(p, v);
	}

	public void ClearBrushShaderParams()
	{
		foreach (var key in _modifiedShaderParams.Keys)
			_brushMaterial.SetShaderParameter(key, new Variant());
		_modifiedShaderParams.Clear();
	}

	private static Vector2I GetSizeFitForRotation(Vector2 srcSize)
	{
		int d = (int)Mathf.Ceil(srcSize.Length());
		return new Vector2I(d, d);
	}

	public void PaintInput(Vector2 centerPos)
	{
		var vpSize = GetSizeFitForRotation(new Vector2(_brushSize, _brushSize));
		if (_viewport.Size != vpSize)
		{
			// Do this lazily so the brush slider won't lag while adjusting it
			_viewport.Size = vpSize;
			_viewportBrushSprite.Position = (Vector2)_viewport.Size / 2.0f;
		}

		// Need to floor the position in case the brush has an odd size
		var brushPos = (centerPos - (Vector2)_viewport.Size * 0.5f).Round();
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		_viewport.RenderTargetClearMode  = SubViewport.ClearMode.Once;
		_viewportBgSprite.Position = -brushPos;
		_brushPosition = brushPos;
		_cmdPaint = true;

		_viewportBrushSprite.Scale =
			_brushScale * new Vector2(_brushSize, _brushSize)
			/ (Vector2)_viewportBrushSprite.Texture.GetSize();

		// Encode brush rect as a Color (Godot doesn't understand vec4 uniform directly)
		var rect = new Color(
			brushPos.X / _texture.GetWidth(),
			brushPos.Y / _texture.GetHeight(),
			(float)_viewport.Size.X / _texture.GetWidth(),
			(float)_viewport.Size.Y / _texture.GetHeight());
		_brushMaterial.SetShaderParameter(SHADER_PARAM_SRC_RECT, rect);
		_brushMaterial.SetShaderParameter(SHADER_PARAM_OPACITY, _brushOpacity);
	}

	/// <summary>Don't commit until this returns false.</summary>
	public bool IsOperationPending()
	{
		return _pendingPaintRender || _cmdPaint;
	}

	/// <summary>
	/// Applies changes to the Image and returns modified chunks for UndoRedo.
	/// </summary>
	public GodotDict Commit()
	{
		if (IsOperationPending())
			_logger.Error("Painter Commit() was called while an operation is still pending");
		return CommitModifiedChunks();
	}

	public bool HasModifiedChunks()
	{
		return _modifiedChunks.Count > 0;
	}

	public override void _Process(double delta)
	{
		if (_pendingPaintRender)
		{
			_pendingPaintRender = false;

			var viewportImage = _viewport.GetTexture().GetImage();

			if (_image.GetFormat() == Image.Format.Rf)
			{
				// Reinterpret RGBA8 as RF
				GDCompat.Assert(viewportImage.GetFormat() == Image.Format.Rgba8);
				viewportImage = Image.CreateFromData(
					viewportImage.GetWidth(), viewportImage.GetHeight(),
					false, Image.Format.Rf, viewportImage.GetData());
			}
			else if (_image.GetFormat() == Image.Format.Rh)
			{
				GDCompat.Assert(viewportImage.GetFormat() == Image.Format.Rgba8);
				viewportImage = Image.CreateFromData(
					viewportImage.GetWidth(), viewportImage.GetHeight(),
					false, Image.Format.Rf, viewportImage.GetData());
				viewportImage.Convert(Image.Format.Rh);
			}
			else
			{
				viewportImage.Convert(_image.GetFormat());
			}

			var brushPos = _lastBrushPosition;

			int dstX = (int)Mathf.Clamp(brushPos.X, 0, _texture.GetWidth());
			int dstY = (int)Mathf.Clamp(brushPos.Y, 0, _texture.GetHeight());

			int srcX = (int)Mathf.Max(-brushPos.X, 0);
			int srcY = (int)Mathf.Max(-brushPos.Y, 0);
			int srcW = (int)Mathf.Min(Mathf.Max(_viewport.Size.X - srcX, 0), _texture.GetWidth()  - dstX);
			int srcH = (int)Mathf.Min(Mathf.Max(_viewport.Size.Y - srcY, 0), _texture.GetHeight() - dstY);

			if (srcW != 0 && srcH != 0)
			{
				MarkModifiedChunks(dstX, dstY, srcW, srcH);
				HTUtil.UpdateTexturePartial(_texture, viewportImage,
					new Rect2I(srcX, srcY, srcW, srcH), new Vector2I(dstX, dstY));
				EmitSignal(SignalName.TextureRegionChanged, new Rect2(dstX, dstY, srcW, srcH));
			}
		}

		// Input is handled just before process, so we still have to wait till next frame
		if (_cmdPaint)
		{
			_pendingPaintRender = true;
			_lastBrushPosition  = _brushPosition;
			_cmdPaint           = false;
		}
	}

	private void MarkModifiedChunks(int bx, int by, int bw, int bh)
	{
		int cs    = UNDO_CHUNK_SIZE;
		int cminX = bx / cs;
		int cminY = by / cs;
		int cmaxX = (bx + bw - 1) / cs + 1;
		int cmaxY = (by + bh - 1) / cs + 1;

		for (int cy = cminY; cy < cmaxY; cy++)
			for (int cx = cminX; cx < cmaxX; cx++)
				_modifiedChunks[new Vector2(cx, cy)] = true;
	}

	private GodotDict CommitModifiedChunks()
	{
		ulong timeBefore = Time.GetTicksMsec();

		int cs = UNDO_CHUNK_SIZE;
		var chunkPositions   = new Godot.Collections.Array();
		var chunksInitial    = new Godot.Collections.Array();
		var chunksFinal      = new Godot.Collections.Array();

		var finalImage = _texture.GetImage();
		foreach (var cpos in _modifiedChunks.Keys)
		{
			int cx = (int)cpos.X;
			int cy = (int)cpos.Y;
			int x  = cx * cs;
			int y  = cy * cs;
			int w  = Mathf.Min(cs, _image.GetWidth()  - x);
			int h  = Mathf.Min(cs, _image.GetHeight() - y);

			var rect        = new Rect2I(x, y, w, h);
			var initialData = _image.GetRegion(rect);
			var finalData   = finalImage.GetRegion(rect);

			chunkPositions.Add(cpos);
			chunksInitial.Add(initialData);
			chunksFinal.Add(finalData);

			_image.BlitRect(finalImage, rect, rect.Position);
		}

		_modifiedChunks.Clear();

		ulong timeSpent = Time.GetTicksMsec() - timeBefore;
		_logger.Debug($"Spent {timeSpent} ms to commit paint operation");

		return new GodotDict
		{
			{ "chunk_positions",    chunkPositions },
			{ "chunk_initial_datas", chunksInitial },
			{ "chunk_final_datas",  chunksFinal }
		};
	}
}
