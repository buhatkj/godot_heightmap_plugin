using Godot;
using System;
using System.Collections.Generic;

[Tool]
public partial class HTGeneratorDialog : AcceptDialog
{
	private const int MaxViewportResolution = 512;

	[Export] public Control InspectorContainer { get; set; }
	[Export] public ProgressBar ProgressBar { get; set; }

	private HTTextureGenerator _generator;
	private Texture2D _dummyTexture;
	private HTerrain _terrain;
	private bool _applying = false;
	private Texture2D[] _generatedTextures = new Texture2D[2];
	private bool _dialogVisible = false;
	private Dictionary<int, string> _undoMapIds = new();
	private HTImageFileCache _imageCache;
	private EditorUndoRedoManager _undoRedoManager;
	private HTLoggerBase _logger;
	private int _viewportResolution = MaxViewportResolution;
	private Window _progressWindow;

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged)
		{
			if (HTUtil.IsInEditedScene(this))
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
				_UpdateGenerator(true);
			}
			else
			{
				for (int i = 0; i < _generatedTextures.Length; i++)
				{
					_generatedTextures[i] = null;
				}
				_dialogVisible = false;
			}
		}
	}

	public override void _Ready()
	{
		_logger = HTLogger.GetFor(this);
		_dummyTexture = GD.Load<Texture2D>("res://addons/zylann.hterrain/tools/icons/empty.png");

		_generator = new HTTextureGenerator();
		_generator.SetResolution(new Vector2I(_viewportResolution, _viewportResolution));
		_generator.SetOutputPadding(new Godot.Collections.Array { 0, 1, 0, 1 });
		_generator.ProgressReported += _OnTextureGeneratorProgressReported;
		_generator.OutputGenerated += _OnTextureGeneratorOutputGenerated;
		_generator.Completed += _OnTextureGeneratorCompleted;
		AddChild(_generator);

		GetOkButton().Hide();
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

	private void _UpdateGenerator(bool preview)
	{
		_generator.ClearPasses();
		// TODO: Implement full generator logic once inspector and other dependencies are available
	}

	private void _OnCancelButtonPressed()
	{
		Hide();
	}

	private void _OnApplyButtonPressed()
	{
		_Apply();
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

		_applying = true;
		_UpdateGenerator(false);
	}

	private void _OnTextureGeneratorProgressReported(Godot.Collections.Dictionary info)
	{
		if (_applying)
		{
			return;
		}
		if (ProgressBar != null)
		{
			ProgressBar.Show();
			if (info.TryGetValue("pass_index", out var passIndex) && passIndex is int pi && pi == 1)
			{
				if (info.TryGetValue("iteration", out var iter) && iter is int i &&
				    info.TryGetValue("iteration_count", out var iterCount) && iterCount is int ic)
				{
					ProgressBar.Ratio = (float)i / ic;
				}
			}
		}
	}

	private void _OnTextureGeneratorOutputGenerated(Image image, Variant metadata)
	{
		if (!_applying)
		{
			// Update preview
			// TODO: Implement preview texture updates
		}
		else
		{
			// Apply to terrain
			// TODO: Implement terrain application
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
		Hide();
	}

	public override void _Process(double unusedDelta)
	{
		if (_applying)
		{
			// Poke the renderer to update viewports
			QueueRedraw();
		}
	}
}