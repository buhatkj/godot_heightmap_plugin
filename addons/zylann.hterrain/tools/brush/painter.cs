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
	private Texture2D _brushTexture;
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
		_viewport.Size = new Vector2(_brushSize, _brushSize);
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
		GD.AssertMsg((image == null && texture == null) || (image != null && texture != null),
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

	public void SetBrushTexture(Texture2D texture)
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
}