using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;

[Tool]
public partial class HTGeneratorDialog : AcceptDialog
{
	private const int MaxViewportResolution = 512;

	[Export] public Control InspectorContainer { get; set; }
	[Export] public Control PreviewContainer { get; set; }
	[Export] public ProgressBar ProgressBar { get; set; }

	private HTInspector _inspector;
	private HTTerrainPreview _preview;
	private HTTextureGenerator _generator;
	private ImageTexture _dummyTexture;
	private HTerrain _terrain;
	private bool _applying = false;
	private ImageTexture[] _generatedTextures = new Texture2D[2];
	private bool _dialogVisible = false;
	private Godot.Collections.Dictionary<int, string> _undoMapIds = new();
	private HTImageFileCache _imageCache;
	private EditorUndoRedoManager _undoRedoManager;
	private HTLoggerBase _logger;
	private int _viewportResolution = MaxViewportResolution;
	private Window _progressWindow;

	public static Shader GetShader(string shaderName)
	{
		var path = $"res://addons/zylann.hterrain/tools/generator/shaders/{shaderName}.gdshader";
		return GD.Load<Shader>(path);
	}

	public override void _Ready()
	{
		// Godot 4 does not have a plain WindowDialog class
		GetOkButton().Hide();

		// Load progress window scene
		var progressWindowScene = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/progress_window.tscn");
		if (progressWindowScene != null)
		{
			_progressWindow = (Window)progressWindowScene.Instantiate();
			AddChild(_progressWindow);
		}

		_logger = HTLogger.GetFor(this);
		_dummyTexture = GD.Load<ImageTexture>("res://addons/zylann.hterrain/tools/icons/empty.png");

		// Get references to UI elements
		_inspector = GetNode<HTInspector>("VBoxContainer/Editor/Settings/Inspector");
		_preview = GetNode<HTTerrainPreview>("VBoxContainer/Editor/Preview/TerrainPreview");
		ProgressBar = GetNode<ProgressBar>("VBoxContainer/Editor/Preview/ProgressBar");
		InspectorContainer = GetNode<Control>("VBoxContainer/Editor/Settings");
		PreviewContainer = GetNode<Control>("VBoxContainer/Editor/Preview");

		// Setup inspector prototype
		_SetupInspectorPrototype();

		// Setup generator
		_generator = new HTTextureGenerator();
		_generator.SetResolution(new Vector2I(_viewportResolution, _viewportResolution));
		_generator.SetOutputPadding(new Godot.Collections.Array { 0, 1, 0, 1 });
		_generator.ProgressReported += _OnTextureGeneratorProgressReported;
		_generator.OutputGenerated += _OnTextureGeneratorOutputGenerated;
		_generator.Completed += _OnTextureGeneratorCompleted;
		AddChild(_generator);

		// TEST
		if (!Engine.IsEditorHint())
		{
			CallDeferred("PopupCentered");
		}
	}

	private void _SetupInspectorPrototype()
	{
		if (_inspector == null)
			return;

		var prototype = new Dictionary
		{
			{ "seed", new Dictionary { { "type", Variant.Type.Int }, { "randomizable", true }, { "range", new Dictionary { { "min", -100 }, { "max", 100 } } }, { "slidable", false } } },
			{ "offset", new Dictionary { { "type", Variant.Type.Vector2 } } },
			{ "base_height", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", -500.0 }, { "max", 500.0 }, { "step", 0.1 } } }, { "default_value", -50.0 } } },
			{ "height_range", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 2000.0 }, { "step", 0.1 } } }, { "default_value", 150.0 } } },
			{ "scale", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 1.0 }, { "max", 1000.0 }, { "step", 1.0 } } }, { "default_value", 100.0 } } },
			{ "roughness", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 }, { "step", 0.01 } } }, { "default_value", 0.4 } } },
			{ "curve", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 1.0 }, { "max", 10.0 }, { "step", 0.1 } } }, { "default_value", 1.0 } } },
			{ "octaves", new Dictionary { { "type", Variant.Type.Int }, { "range", new Dictionary { { "min", 1 }, { "max", 10 }, { "step", 1 } } }, { "default_value", 6 } } },
			{ "erosion_steps", new Dictionary { { "type", Variant.Type.Int }, { "range", new Dictionary { { "min", 0 }, { "max", 100 }, { "step", 1 } } }, { "default_value", 0 } } },
			{ "erosion_weight", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 } } }, { "default_value", 0.5 } } },
			{ "erosion_slope_factor", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 } } }, { "default_value", 0.0 } } },
			{ "erosion_slope_direction", new Dictionary { { "type", Variant.Type.Vector2 }, { "default_value", Vector2.Zero } } },
			{ "erosion_slope_invert", new Dictionary { { "type", Variant.Type.Bool }, { "default_value", false } } },
			{ "dilation", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 } } }, { "default_value", 0.0 } } },
			{ "island_weight", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 }, { "step", 0.01 } } }, { "default_value", 0.0 } } },
			{ "island_sharpness", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 }, { "step", 0.01 } } }, { "default_value", 0.0 } } },
			{ "island_height_ratio", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", -1.0 }, { "max", 1.0 }, { "step", 0.01 } } }, { "default_value", -1.0 } } },
			{ "island_shape", new Dictionary { { "type", Variant.Type.Float }, { "range", new Dictionary { { "min", 0.0 }, { "max", 1.0 }, { "step", 0.01 } } }, { "default_value", 0.0 } } },
			{ "additive_heightmap", new Dictionary { { "type", Variant.Type.Bool }, { "default_value", false } } },
			{ "show_sea", new Dictionary { { "type", Variant.Type.Bool }, { "default_value", true } } },
			{ "shadows", new Dictionary { { "type", Variant.Type.Bool }, { "default_value", true } } }
		};

		_inspector.SetPrototype(prototype);
	}

	public void ApplyDpiScale(float dpiScale)
	{
		MinSize = (Vector2I)(MinSize * dpiScale);
		if (InspectorContainer != null)
		{
			InspectorContainer.CustomMinimumSize = (Vector2)(InspectorContainer.CustomMinimumSize * dpiScale);
		}
	}

	public void SetTerrain(HTerrain terrain)
	{
		_terrain = terrain;
		_AdjustViewportResolution();
	}

	private void _AdjustViewportResolution()
	{
		if (_terrain == null)
		{
			return;
		}
		var data = _terrain.GetData();
		if (data == null)
		{
			return;
		}
		int terrainResolution = data.GetResolution();

		int vpRes = MaxViewportResolution;
		while (vpRes > terrainResolution)
		{
			vpRes /= 2;
		}

		_generator.SetResolution(new Vector2I(vpRes, vpRes));
		_viewportResolution = vpRes;
	}

	public void SetImageCache(HTImageFileCache imageCache)
	{
		_imageCache = imageCache;
	}

	public void SetUndoRedo(EditorUndoRedoManager ur)
	{
		_undoRedoManager = ur;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged)
		{
			if (HTUtil.IsInEditedScene(this))
			{
				return;
			}

			if (_inspector == null)
			{
				return;
			}

			if (Visible)
			{
				if (_dialogVisible)
				{
					return;
				}
				_dialogVisible = true;

				_AdjustViewportResolution();

				if (_preview != null)
				{
					_preview.SetSeaVisible((bool)_inspector.GetValue("show_sea"));
					_preview.SetShadowsEnabled((bool)_inspector.GetValue("shadows"));
				}

				_UpdateGenerator(true);
			}
			else
			{
				if (_preview != null)
				{
					_preview.Cleanup();
				}
				for (int i = 0; i < _generatedTextures.Length; i++)
				{
					_generatedTextures[i] = null;
				}
				_dialogVisible = false;
			}
		}
	}

	private void _UpdateGenerator(bool preview)
	{
		float scale = (float)_inspector.GetValue("scale");
		// Scale is inverted in the shader
		if (Mathf.Abs(scale) < 0.01f)
		{
			scale = 0.0f;
		}
		else
		{
			scale = 1.0f / scale;
		}
		scale *= _viewportResolution;

		float previewScale = 4.0f; // As if 2049x2049
		var sectors = new Godot.Collections.Array();
		int terrainSize = 513;

		ImageTexture additiveHeightmap = null;

		// For testing
		if (!Engine.IsEditorHint() && _terrain == null)
		{
			sectors.Add(Vector2.Zero);
		}

		// Get preview scale and sectors to generate
		if (_terrain != null && _terrain.GetData() != null)
		{
			var terrainData = _terrain.GetData();
			terrainSize = terrainData.GetResolution();

			if ((bool)_inspector.GetValue("additive_heightmap"))
			{
				additiveHeightmap = terrainData.GetTexture(HTerrainData.ChannelHeight);
			}

			if (preview)
			{
				previewScale = (float)terrainSize / _viewportResolution;
				sectors.Add(Vector2.Zero);
			}
			else
			{
				if (additiveHeightmap != null)
				{
					additiveHeightmap = additiveHeightmap.Duplicate() as ImageTexture;
				}

				previewScale = 1.0f;

				int cw = terrainSize / _viewportResolution;
				int ch = terrainSize / _viewportResolution;

				for (int y = 0; y < ch; y++)
				{
					for (int x = 0; x < cw; x++)
					{
						sectors.Add(new Vector2(x, y));
					}
				}
			}
		}

		int erosionIterations = (int)_inspector.GetValue("erosion_steps");
		erosionIterations /= (int)previewScale;

		_generator.ClearPasses();

		var baseOffsetNdc = (Vector2)_inspector.GetValue("offset");

		for (int i = 0; i < sectors.Count; i++)
		{
			var sector = (Vector2)sectors[i];
			float progress = (float)i / sectors.Count;

			var p = new HTTextureGeneratorPass();
			p.Clear = true;
			p.Shader = GetShader("perlin_noise");
			p.TilePos = sector;
			p.Params = new Godot.Collections.Dictionary
			{
				{ "u_octaves", _inspector.GetValue("octaves") },
				{ "u_seed", _inspector.GetValue("seed") },
				{ "u_scale", scale },
				{ "u_offset", baseOffsetNdc },
				{ "u_base_height", (float)_inspector.GetValue("base_height") / previewScale },
				{ "u_height_range", (float)_inspector.GetValue("height_range") / previewScale },
				{ "u_roughness", _inspector.GetValue("roughness") },
				{ "u_curve", _inspector.GetValue("curve") },
				{ "u_island_weight", _inspector.GetValue("island_weight") },
				{ "u_island_sharpness", _inspector.GetValue("island_sharpness") },
				{ "u_island_height_ratio", _inspector.GetValue("island_height_ratio") },
				{ "u_island_shape", _inspector.GetValue("island_shape") },
				{ "u_additive_heightmap", additiveHeightmap },
				{ "u_additive_heightmap_factor", (additiveHeightmap != null ? 1.0f : 0.0f) / previewScale },
				{ "u_terrain_size", terrainSize / previewScale },
				{ "u_tile_size", _viewportResolution }
			};
			_generator.AddPass(p);

			if (erosionIterations > 0)
			{
				p = new HTTextureGeneratorPass();
				p.Shader = GetShader("erode");
				p.Params = new Godot.Collections.Dictionary
				{
					{ "u_slope_factor", _inspector.GetValue("erosion_slope_factor") },
					{ "u_slope_invert", _inspector.GetValue("erosion_slope_invert") },
					{ "u_slope_up", _inspector.GetValue("erosion_slope_direction") },
					{ "u_weight", _inspector.GetValue("erosion_weight") },
					{ "u_dilation", _inspector.GetValue("dilation") }
				};
				p.Iterations = erosionIterations;
				p.Padding = erosionIterations;
				_generator.AddPass(p);
			}

			_generator.AddOutput(new Godot.Collections.Dictionary
			{
				{ "maptype", HTerrainData.ChannelHeight },
				{ "sector", sector },
				{ "progress", progress }
			});

			p = new HTTextureGeneratorPass();
			p.Shader = GetShader("bump2normal");
			p.Padding = 1;
			_generator.AddPass(p);

			_generator.AddOutput(new Godot.Collections.Dictionary
			{
				{ "maptype", HTerrainData.ChannelNormal },
				{ "sector", sector },
				{ "progress", progress }
			});
		}

		_generator.Run();
	}

	private void _OnCancelButtonPressed()
	{
		Hide();
	}

	private void _OnApplyButtonPressed()
	{
		_Apply();
	}

	private void _OnInspectorPropertyChanged(string key, Variant value)
	{
		switch (key)
		{
			case "show_sea":
				if (_preview != null)
				{
					_preview.SetSeaVisible((bool)value);
				}
				break;
			case "shadows":
				if (_preview != null)
				{
					_preview.SetShadowsEnabled((bool)value);
				}
				break;
			default:
				_UpdateGenerator(true);
				break;
		}
	}

	private void _OnTerrainPreviewDragged(Vector2 relative, int buttonMask)
	{
		if ((buttonMask & (int)MouseButtonMask.Left) != 0)
		{
			var offset = (Vector2)_inspector.GetValue("offset");
			offset += relative;
			_inspector.SetValue("offset", offset);
		}
	}

	private void _Apply()
	{
		if (_terrain == null)
		{
			_logger.Error("Cannot apply, terrain is null");
			return;
		}

		var data = _terrain.GetData();
		if (data == null)
		{
			_logger.Error("Cannot apply, terrain data is null");
			return;
		}

		var dstHeights = data.GetImage(HTerrainData.ChannelHeight);
		if (dstHeights == null)
		{
			_logger.Error("Terrain heightmap image isn't loaded");
			return;
		}

		var dstNormals = data.GetImage(HTerrainData.ChannelNormal);
		if (dstNormals == null)
		{
			_logger.Error("Terrain normal image isn't loaded");
			return;
		}

		_applying = true;

		_undoMapIds[HTerrainData.ChannelHeight] = _imageCache.SaveImage(dstHeights);
		_undoMapIds[HTerrainData.ChannelNormal] = _imageCache.SaveImage(dstNormals);

		_UpdateGenerator(false);
	}

	private void _OnTextureGeneratorProgressReported(Godot.Collections.Dictionary info)
	{
		if (_applying)
		{
			return;
		}
		float p = 0.0f;
		if (info.TryGetValue("pass_index", out var passIndexVar) && passIndexVar is int passIndex && passIndex == 1)
		{
			if (info.TryGetValue("iteration", out var iterVar) && iterVar is int iter &&
				info.TryGetValue("iteration_count", out var iterCountVar) && iterCountVar is int iterCount)
			{
				p = (float)iter / iterCount;
			}
		}
		if (ProgressBar != null)
		{
			ProgressBar.Show();
			ProgressBar.Ratio = p;
		}
	}

	private void _OnTextureGeneratorOutputGenerated(Image image, Variant metadata)
	{
		var infoDict = (Dictionary)metadata;
		if (!infoDict.TryGetValue("maptype", out var maptypeVar))
		{
			return;
		}
		int maptype = (int)maptypeVar;

		// TODO check terrain's image format
		if (maptype == HTerrainData.ChannelHeight)
		{
			// Workaround Godot 4.0 not supporting RF viewports
			if (image.GetFormat() == Image.Format.Rgba8)
			{
				var newImage = Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rf, image.GetData());
				image = newImage;
			}
		}

		if (!_applying)
		{
			// Update preview
			var tex = _generatedTextures[maptype];
			if (tex == null)
			{
				tex = ImageTexture.CreateFromImage(image);
				_generatedTextures[maptype] = tex;
			}
			else
			{
				tex.Update(image);
			}

			int numSet = 0;
			for (int i = 0; i < _generatedTextures.Length; i++)
			{
				if (_generatedTextures[i] != null)
				{
					numSet += 1;
				}
			}
			if (numSet == _generatedTextures.Length && _preview != null)
			{
				_preview.Setup(
					_generatedTextures[HTerrainData.ChannelHeight],
					_generatedTextures[HTerrainData.ChannelNormal]);
			}
		}
		else
		{
			GDCompat.AssertMsg(_terrain != null, "Terrain is null during apply");
			var data = _terrain.GetData();
			GDCompat.AssertMsg(data != null, "Terrain data is null during apply");
			var dst = data.GetImage(maptype);
			GDCompat.AssertMsg(dst != null, "Destination image is null during apply");

			// Convert if necessary
			if (image.GetFormat() != dst.GetFormat())
			{
				image.Convert(dst.GetFormat());
			}

			if (infoDict.TryGetValue("sector", out var sectorVar))
			{
				var sector = (Vector2)sectorVar;
				dst.BlitRect(image,
					new Rect2I(0, 0, image.GetWidth(), image.GetHeight()),
					(Vector2I)(sector * _viewportResolution));
			}

			if (infoDict.TryGetValue("progress", out var progressVar))
			{
				var progress = (float)progressVar;
				_NotifyProgress(new Godot.Collections.Dictionary
				{
					{ "progress", progress },
					{ "message", $"Calculating sector ({(infoDict.TryGetValue("sector", out var s) ? ((Vector2)s).X : 0)}, {(infoDict.TryGetValue("sector", out var s2) ? ((Vector2)s2).Y : 0)})" }
				});
			}
		}
	}

	private void _OnTextureGeneratorCompleted()
	{
		if (ProgressBar != null)
		{
			ProgressBar.Hide();
		}

		if (!_applying)
		{
			return;
		}
		_applying = false;

		GDCompat.AssertMsg(_terrain != null, "Terrain is null when completed");
		var data = _terrain.GetData();
		int resolution = data.GetResolution();
		data.NotifyRegionChange(new Rect2(0, 0, resolution, resolution), HTerrainData.ChannelHeight);

		var redoMapIds = new Godot.Collections.Dictionary();
		foreach (var mapType in _undoMapIds.Keys)
		{
			redoMapIds[(int)mapType] = _imageCache.SaveImage(data.GetImage((int)mapType));
		}

		var undoRedo = _undoRedoManager.GetHistoryUndoRedo(
			_undoRedoManager.GetObjectHistoryId(data));

		data.EditSetDisableApplyUndo(true);
		undoRedo.CreateAction("Generate terrain");
		undoRedo.AddDoMethod(Callable.From(() => data.EditApplyMapsFromFileCache(_imageCache, redoMapIds)));
		undoRedo.AddUndoMethod(Callable.From(() => data.EditApplyMapsFromFileCache(_imageCache, _undoMapIds)));
		undoRedo.CommitAction();
		data.EditSetDisableApplyUndo(false);

		_NotifyProgress(new Godot.Collections.Dictionary { { "finished", true } });
		_logger.Debug("Done");

		Hide();
	}

	private void _NotifyProgress(Godot.Collections.Dictionary info)
	{
		if (_progressWindow != null)
		{
			_progressWindow.Call("handle_progress", info);
		}
	}

	public override void _Process(double unusedDelta)
	{
		if (_applying && _preview != null)
		{
			// Workaround Godot 4 viewport update behavior
			_preview.QueueRedraw();
		}
	}
}
