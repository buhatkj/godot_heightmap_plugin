using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;

/// <summary>
/// Holds a viewport on which several passes may run to generate a final image.
/// Passes can have different shaders and re-use what was drawn by a previous pass.
/// </summary>
[Tool]
public partial class HTTextureGenerator : Node
{
	private class TextureGeneratorViewport
	{
		public SubViewport Viewport { get; set; }
		public TextureRect TextureRect { get; set; }
	}

	[Signal]
	public delegate void ProgressReportedEventHandler(Godot.Collections.Dictionary info);

	[Signal]
	public delegate void OutputGeneratedEventHandler(Image image, Variant metadata);

	[Signal]
	public delegate void CompletedEventHandler();

	private const string DummyTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	private Godot.Collections.Array _passes = new();
	private Vector2I _resolution = new(512, 512);
	private Godot.Collections.Array _outputPadding = new() { 0, 0, 0, 0 };

	private TextureGeneratorViewport[] _viewports = new TextureGeneratorViewport[2];
	private int _viewportIndex = 0;

	private ImageTexture _dummyTexture;
	private bool _running = false;
	private bool _rerun = false;

	private Godot.Collections.Array _runningPasses = new();
	private int _runningPassIndex = 0;
	private int _runningIteration = 0;
	private ShaderMaterial _shaderMaterial;

	private HTLoggerBase _logger;

	public override void _Ready()
	{
		_logger = HTLogger.GetFor(this);
		_dummyTexture = GD.Load<ImageTexture>(DummyTexturePath);
		if (_dummyTexture == null)
		{
			_logger.Error($"Failed to load dummy texture {DummyTexturePath}");
		}

		for (int viewportIndex = 0; viewportIndex < _viewports.Length; viewportIndex++)
		{
			var viewport = new SubViewport();
			viewport.OwnWorld3D = true;
			viewport.World3D = new World3D();
			viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			viewport.TransparentBg = true;
			AddChild(viewport);

			var textureRect = new TextureRect();
			textureRect.StretchMode = TextureRect.StretchModeEnum.Scale;
			textureRect.Texture = _dummyTexture;
			viewport.AddChild(textureRect);

			var vp = new TextureGeneratorViewport();
			vp.Viewport = viewport;
			vp.TextureRect = textureRect;
			_viewports[viewportIndex] = vp;
		}

		_shaderMaterial = new ShaderMaterial();
		SetProcess(false);
	}

	public bool IsRunning()
	{
		return _running;
	}

	public void ClearPasses()
	{
		_passes.Clear();
	}

	public void AddPass(HTTextureGeneratorPass p)
	{
		GDCompat.AssertMsg(_passes.IndexOf(p) == -1, "Pass already added");
		GDCompat.AssertMsg(p.Iterations > 0, "Pass iterations must be > 0");
		_passes.Add(p);
	}

	public void AddOutput(Variant meta)
	{
		GDCompat.AssertMsg(_passes.Count > 0, "No passes added");
		var p = (HTTextureGeneratorPass)_passes[_passes.Count - 1];
		p.Output = true;
		p.Metadata = meta;
	}

	/// <summary>
	/// Sets at which base resolution the generator will work on.
	/// In tiled rendering, this is the resolution of one tile.
	/// The internal viewport may be larger if some passes need more room,
	/// and the resulting images might include some of these pixels if output padding is used.
	/// </summary>
	public void SetResolution(Vector2I res)
	{
		GDCompat.AssertMsg(!_running, "Cannot set resolution while running");
		_resolution = res;
	}

	/// <summary>
	/// Tell image outputs to include extra pixels on the edges.
	/// This extends the resolution of images compared to the base resolution.
	/// The initial use case for this is to generate terrain tiles where edge pixels are
	/// shared with the neighbor tiles.
	/// </summary>
	public void SetOutputPadding(Godot.Collections.Array p)
	{
		GDCompat.AssertMsg(p is Array, "Output padding must be an Array");
		GDCompat.AssertMsg(p.Count == 4, "Output padding must have 4 elements");
		foreach (var v in p)
		{
			GDCompat.AssertMsg(v is int, "All padding values must be integers");
		}
		_outputPadding = p;
	}

	public void Run()
	{
		GDCompat.AssertMsg(_passes.Count > 0, "No passes added");

		if (_running)
		{
			_rerun = true;
			return;
		}

		foreach (var vp in _viewports)
		{
			GDCompat.AssertMsg(vp?.Viewport != null, "Viewport is null");
			GDCompat.AssertMsg(vp?.TextureRect != null, "TextureRect is null");
		}

		// Copy passes
		var passes = new Godot.Collections.Array();
		passes.Resize(_passes.Count);
		for (int i = 0; i < _passes.Count; i++)
		{
			var pass = (HTTextureGeneratorPass)_passes[i];
			passes[i] = pass.Duplicate();
		}
		_runningPasses = passes;

		// Pad pixels according to largest padding
		int largestPadding = 0;
		foreach (var p in passes)
		{
			var pass = (HTTextureGeneratorPass)p;
			if (pass.Padding > largestPadding)
			{
				largestPadding = pass.Padding;
			}
		}
		foreach (var v in _outputPadding)
		{
			if ((int)v > largestPadding)
			{
				largestPadding = (int)v;
			}
		}

		var paddedSize = _resolution + 2 * new Vector2I(largestPadding, largestPadding);

		foreach (var vp in _viewports)
		{
			vp.TextureRect.Size = paddedSize;
			vp.Viewport.Size = paddedSize;
		}

		var firstVp = _viewports[_viewportIndex];
		firstVp.Viewport.RenderTargetClearMode = SubViewport.ClearMode.Once;
		firstVp.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;

		foreach (var vp in _viewports)
		{
			if (vp != firstVp)
			{
				vp.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			}
		}

		_runningPassIndex = 0;
		_runningIteration = 0;
		_running = true;
		SetProcess(true);
	}

	public override void _Process(double unusedDelta)
	{
		// TODO because of https://github.com/godotengine/godot/issues/7894
		if (!IsProcessing())
		{
			return;
		}

		int prevVpi = _viewportIndex == 1 ? 0 : 1;
		var prevVp = _viewports[prevVpi];

		if (_runningPassIndex > 0)
		{
			var prevPass = (HTTextureGeneratorPass)_runningPasses[_runningPassIndex - 1];
			if (prevPass.Output)
			{
				_CreateOutputImage(prevPass.Metadata, prevVp);
			}
		}

		if (_runningPassIndex >= _runningPasses.Count)
		{
			_running = false;
			EmitSignal(SignalName.Completed);

			if (_rerun)
			{
				// run() was requested again before we complete...
				_rerun = false;
				Run();
			}
			else
			{
				// Done
				foreach (var vp in _viewports)
				{
					vp.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
				}
				SetProcess(false);
				return;
			}
			return;
		}

		var p = (HTTextureGeneratorPass)_runningPasses[_runningPassIndex];

		var vp = _viewports[_viewportIndex];
		vp.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
		prevVp.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;

		if (_runningIteration == 0)
		{
			_SetupPass(p, vp);
		}

		_SetupIteration(vp, prevVp);

		_ReportProgress(_runningPasses, _runningPassIndex, _runningIteration);
		
		_runningIteration += 1;

		if (_runningIteration == p.Iterations)
		{
			_runningIteration = 0;
			_runningPassIndex += 1;
		}

		// Swap viewport for next pass
		_viewportIndex = (_viewportIndex + 1) % 2;
	}

	/// <summary>
	/// Called at the beginning of each pass
	/// </summary>
	private void _SetupPass(HTTextureGeneratorPass p, TextureGeneratorViewport vp)
	{
		if (p.Texture != null)
		{
			vp.TextureRect.Texture = p.Texture;
		}
		else
		{
			vp.TextureRect.Texture = _dummyTexture;
		}

		if (p.Shader != null)
		{
			if (_shaderMaterial == null)
			{
				_shaderMaterial = new ShaderMaterial();
			}
			_shaderMaterial.Shader = p.Shader;

			vp.TextureRect.Material = _shaderMaterial;

			if (p.Params != null)
			{
				foreach (var paramName in p.Params.Keys)
				{
					_shaderMaterial.SetShaderParameter((string)paramName, p.Params[paramName]);
				}
			}

			var vpSizeF = (Vector2)vp.Viewport.Size;
			var resF = (Vector2)_resolution;
			var scaleNdc = vpSizeF / resF;
			var padOffsetNdc = ((vpSizeF - resF) / 2.0f) / vpSizeF;
			var offsetNdc = -padOffsetNdc + p.TilePos / scaleNdc;

			// Because padding may be used around the generated area,
			// the shader can use these predefined parameters,
			// and apply the following to SCREEN_UV to adjust its calculations:
			// 	vec2 uv = (SCREEN_UV + u_uv_offset) * u_uv_scale;

			if (p.Params == null || !p.Params.ContainsKey("u_uv_scale"))
			{
				_shaderMaterial.SetShaderParameter("u_uv_scale", scaleNdc);
			}

			if (p.Params == null || !p.Params.ContainsKey("u_uv_offset"))
			{
				_shaderMaterial.SetShaderParameter("u_uv_offset", offsetNdc);
			}
		}
		else
		{
			vp.TextureRect.Material = null;
		}

		if (p.Clear)
		{
			vp.Viewport.RenderTargetClearMode = SubViewport.ClearMode.Once;
		}
	}

	/// <summary>
	/// Called for every iteration of every pass
	/// </summary>
	private void _SetupIteration(TextureGeneratorViewport vp, TextureGeneratorViewport prevVp)
	{
		GDCompat.AssertMsg(vp != prevVp, "Viewports must be different");
		if (_shaderMaterial != null)
		{
			_shaderMaterial.SetShaderParameter("u_previous_pass", prevVp.Viewport.GetTexture());
		}
	}

	private void _CreateOutputImage(Variant metadata, TextureGeneratorViewport vp)
	{
		var tex = vp.Viewport.GetTexture();
		var src = tex.GetImage();

		// Pick the center of the image
		var subrect = new Rect2I(
			(src.GetWidth() - _resolution.X) / 2,
			(src.GetHeight() - _resolution.Y) / 2,
			_resolution.X,
			_resolution.Y);

		subrect.Position = new Vector2I(
			subrect.Position.X - (int)_outputPadding[0],
			subrect.Position.Y - (int)_outputPadding[2]);
		subrect.Size = new Vector2I(
			subrect.Size.X + (int)_outputPadding[0] + (int)_outputPadding[1],
			subrect.Size.Y + (int)_outputPadding[2] + (int)_outputPadding[3]);

		Image dst;
		if (subrect == new Rect2I(0, 0, src.GetWidth(), src.GetHeight()))
		{
			dst = src;
		}
		else
		{
			dst = Image.CreateEmpty(
				_resolution.X + (int)_outputPadding[0] + (int)_outputPadding[1],
				_resolution.Y + (int)_outputPadding[2] + (int)_outputPadding[3],
				false,
				src.GetFormat());
			dst.BlitRect(src, subrect, Vector2I.Zero);
		}

		EmitSignal(SignalName.OutputGenerated, dst, metadata);
	}

	private void _ReportProgress(Godot.Collections.Array passes, int passIndex, int iteration)
	{
		var p = (HTTextureGeneratorPass)passes[passIndex];
		var info = new Godot.Collections.Dictionary
		{
			{ "name", p.DebugName },
			{ "pass_index", passIndex },
			{ "pass_count", passes.Count },
			{ "iteration", iteration },
			{ "iteration_count", p.Iterations }
		};
		EmitSignal(SignalName.ProgressReported, info);
	}
}
