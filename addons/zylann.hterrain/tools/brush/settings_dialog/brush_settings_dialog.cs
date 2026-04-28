using Godot;
using System;
using System.Collections.Generic;

[Tool]
public partial class HTBrushSettingsDialog : AcceptDialog
{
	private ItemList _shapeList;
	private Button _removeShapeButton;
	private Button _changeShapeButton;
	private HTSpinSlider _sizeSlider;
	private HTSpinSlider _opacitySlider;
	private CheckBox _pressureEnabledCheckbox;
	private HTSpinSlider _pressureOverSizeSlider;
	private HTSpinSlider _pressureOverOpacitySlider;
	private HTSpinSlider _frequencyDistanceSlider;
	private HTSpinSlider _frequencyTimeSlider;
	private CheckBox _randomRotationCheckbox;
	private CheckBox _shapeCyclingCheckbox;
	private HTPreviewScratchpad _scratchpad;

	private HTBrush _brush;
	private EditorFileDialog _loadImageDialog;
	private int _loadImageIndex = -1;
	private HTLoggerBase _logger;

	public override void _EnterTree()
	{
		_logger = HTLogger.GetFor(this);
		_scratchpad = GetNode<HTPreviewScratchpad>("VB/HB/VB3/PreviewScratchpad");

		_shapeList = GetNode<ItemList>("VB/HB/VB/ShapeList");
		_removeShapeButton = GetNode<Button>("VB/HB/VB/HBoxContainer/RemoveShape");
		_changeShapeButton = GetNode<Button>("VB/HB/VB/ChangeShape");

		_sizeSlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/Size");
		_opacitySlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/Opacity");
		_pressureEnabledCheckbox = GetNode<CheckBox>("VB/HB/VB2/Settings/PressureEnabled");
		_pressureOverSizeSlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/PressureOverSize");
		_pressureOverOpacitySlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/PressureOverOpacity");
		_frequencyDistanceSlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/FrequencyDistance");
		_frequencyTimeSlider = GetNode<HTSpinSlider>("VB/HB/VB2/Settings/FrequencyTime");
		_randomRotationCheckbox = GetNode<CheckBox>("VB/HB/VB2/Settings/RandomRotation");
		_shapeCyclingCheckbox = GetNode<CheckBox>("VB/HB/VB2/Settings/ShapeCycling");
	}

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
		{
			return;
		}

		_sizeSlider.SetMaxValue(HTBrush.MAX_SIZE_FOR_SLIDERS);
		_sizeSlider.SetMinValue(HTBrush.MIN_SIZE_FOR_SLIDERS);
		_opacitySlider.SetMaxValue(HTBrush.MAX_OPACITY_FOR_SLIDERS);
		_opacitySlider.SetMinValue(HTBrush.MIN_OPACITY_FOR_SLIDERS);
		_sizeSlider.SetGreaterMaxValue(HTBrush.MAX_SIZE);

		// TESTING
		if (!Engine.IsEditorHint())
		{
			SetupDialogs(this);
			CallDeferred(MethodName.Popup);
		}
	}

	public void SetBrush(HTBrush brush)
	{
		GDCompat.AssertMsg(brush != null, "Brush must not be null");
		_brush = brush;
		UpdateControlsFromBrush();
	}

	public void SetupDialogs(Node baseControl)
	{
		GDCompat.AssertMsg(_loadImageDialog == null, "Load image dialog must not be already created");
		_loadImageDialog = HTEditorUtil.CreateOpenFileDialog();
		_loadImageDialog.FileMode = EditorFileDialog.FileModeEnum.OpenFile;
		_loadImageDialog.AddFilter("*.exr ; EXR files");
		_loadImageDialog.Unresizable = false;
		_loadImageDialog.Access = EditorFileDialog.AccessEnum.Filesystem;
		_loadImageDialog.CurrentDir = HTBrush.SHAPES_DIR;
		_loadImageDialog.FileSelected += OnLoadImageDialogFileSelected;
		_loadImageDialog.FilesSelected += OnLoadImageDialogFilesSelected;
		AddChild(_loadImageDialog);
	}

	public override void _ExitTree()
	{
		if (_loadImageDialog != null)
		{
			_loadImageDialog.QueueFree();
			_loadImageDialog = null;
		}
	}

	private ImageTexture[] GetShapesFromGui()
	{
		var shapes = new List<ImageTexture>();
		for (int i = 0; i < _shapeList.GetItemCount(); i++)
		{
			var icon = _shapeList.GetItemIcon(i);
			GDCompat.AssertMsg(icon != null, "Icon must not be null");
			shapes.Add(icon);
		}
		return shapes.ToArray();
	}

	private void UpdateShapesGui(ImageTexture[] shapes)
	{
		_shapeList.Clear();
		foreach (var shape in shapes)
		{
			GDCompat.AssertMsg(shape != null, "Shape must not be null");
			GDCompat.AssertMsg(shape is ImageTexture, "Shape must be ImageTexture");
			_shapeList.AddIconItem(shape);
		}
		UpdateShapeListButtons();
	}

	public void OnAddShapePressed()
	{
		_loadImageIndex = -1;
		_loadImageDialog.FileMode = EditorFileDialog.FileModeEnum.OpenFiles;
		_loadImageDialog.PopupCenteredRatio(0.7f);
	}

	public void OnRemoveShapePressed()
	{
		var selectedIndices = _shapeList.GetSelectedItems();
		if (selectedIndices.Length == 0)
		{
			return;
		}

		var index = selectedIndices[0];
		_shapeList.RemoveItem(index);

		var shapes = GetShapesFromGui();
		foreach (var brush in GetBrushes())
		{
			brush.SetShapes(shapes);
		}

		UpdateShapeListButtons();
	}

	public void OnShapeListItemActivated(int index)
	{
		RequestModifyShape(index);
	}

	public void OnChangeShapePressed()
	{
		var selected = _shapeList.GetSelectedItems();
		if (selected.Length == 0)
		{
			return;
		}
		RequestModifyShape(selected[0]);
	}

	private void RequestModifyShape(int index)
	{
		_loadImageIndex = index;
		_loadImageDialog.FileMode = EditorFileDialog.FileModeEnum.OpenFile;
		_loadImageDialog.PopupCenteredRatio(0.7f);
	}

	private void OnLoadImageDialogFilesSelected(string[] fpaths)
	{
		var shapes = new List<ImageTexture>(GetShapesFromGui());

		foreach (var fpath in fpaths)
		{
			var tex = HTBrush.LoadShapeFromImageFile(fpath, _logger);
			if (tex == null)
			{
				// Failed
				continue;
			}
			shapes.Add(tex);
		}

		foreach (var brush in GetBrushes())
		{
			brush.SetShapes(shapes.ToArray());
		}

		UpdateShapesGui(shapes.ToArray());
	}

	private void OnLoadImageDialogFileSelected(string fpath)
	{
		var tex = HTBrush.LoadShapeFromImageFile(fpath, _logger);
		if (tex == null)
		{
			// Failed
			return;
		}

		var shapes = new List<ImageTexture>(GetShapesFromGui());
		if (_loadImageIndex == -1 || _loadImageIndex >= shapes.Count)
		{
			// Add
			shapes.Add(tex);
		}
		else
		{
			// Replace
			GDCompat.AssertMsg(_loadImageIndex >= 0, "Load image index must be >= 0");
			shapes[_loadImageIndex] = tex;
		}

		foreach (var brush in GetBrushes())
		{
			brush.SetShapes(shapes.ToArray());
		}

		UpdateShapesGui(shapes.ToArray());
	}

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged)
		{
			// Testing the scratchpad because visibility can not only change before entering the tree
			// since Godot 4 port, it can also change between entering the tree and being _ready...
			if (Visible && _scratchpad != null)
			{
				UpdateControlsFromBrush();
			}
		}
	}

	private void UpdateControlsFromBrush()
	{
		var brush = _brush;

		if (brush == null)
		{
			// To allow testing
			brush = _scratchpad.GetPainter().GetBrush();
		}

		UpdateShapesGui(brush.GetShapes());

		_sizeSlider.SetValue(brush.GetSize(), false);
		_opacitySlider.SetValue(brush.GetOpacity() * 100.0f, false);
		_pressureEnabledCheckbox.ButtonPressed = brush.IsPressureEnabled();
		_pressureOverSizeSlider.SetValue(brush.GetPressureOverScale() * 100.0f, false);
		_pressureOverOpacitySlider.SetValue(brush.GetPressureOverOpacity() * 100.0f, false);
		_frequencyDistanceSlider.SetValue(brush.GetFrequencyDistance(), false);
		_frequencyTimeSlider.SetValue(
			1000.0f / Mathf.Max(0.1f, (float)brush.GetFrequencyTimeMs()), false);
		_randomRotationCheckbox.ButtonPressed = brush.IsRandomRotationEnabled();
		_shapeCyclingCheckbox.ButtonPressed = brush.IsShapeCyclingEnabled();
	}

	public void OnClearScratchpadPressed()
	{
		_scratchpad.ResetImage();
	}

	public void OnSizeValueChanged(float value)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetSize((int)value);
		}
	}

	public void OnOpacityValueChanged(float value)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetOpacity(value / 100.0f);
		}
	}

	public void OnPressureEnabledToggled(bool buttonPressed)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetPressureEnabled(buttonPressed);
		}
	}

	public void OnPressureOverSizeValueChanged(float value)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetPressureOverScale(value / 100.0f);
		}
	}

	public void OnPressureOverOpacityValueChanged(float value)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetPressureOverOpacity(value / 100.0f);
		}
	}

	public void OnFrequencyDistanceValueChanged(float value)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetFrequencyDistance(value);
		}
	}

	public void OnFrequencyTimeValueChanged(float fps)
	{
		fps = Mathf.Max(1.0f, fps);
		var ms = 1000.0f / fps;
		if (Mathf.IsEqualApprox(fps, 60.0f))
		{
			ms = 0;
		}
		foreach (var brush in GetBrushes())
		{
			brush.SetFrequencyTimeMs((int)ms);
		}
	}

	public void OnRandomRotationToggled(bool buttonPressed)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetRandomRotationEnabled(buttonPressed);
		}
	}

	public void OnShapeCyclingToggled(bool buttonPressed)
	{
		foreach (var brush in GetBrushes())
		{
			brush.SetShapeCyclingEnabled(buttonPressed);
		}
	}

	private HTBrush[] GetBrushes()
	{
		if (_brush != null)
		{
			// We edit both the preview brush and the terrain brush
			// TODO Could we simply share the brush?
			return new HTBrush[] { _brush, _scratchpad.GetPainter().GetBrush() };
		}
		// When testing the dialog in isolation, the edited brush might be null
		return new HTBrush[] { _scratchpad.GetPainter().GetBrush() };
	}

	public void OnShapeListItemSelected(int index)
	{
		UpdateShapeListButtons();
		foreach (var brush in GetBrushes())
		{
			brush.SetShapeIndex(index);
		}
	}

	private void UpdateShapeListButtons()
	{
		var selectedCount = _shapeList.GetSelectedItems().Length;
		// There must be at least one shape
		_removeShapeButton.Disabled = _shapeList.GetItemCount() == 1 || selectedCount == 0;
		_changeShapeButton.Disabled = selectedCount == 0;
	}

	public void OnShapeListEmptyClicked(Vector2 unusedAtPosition, int unusedMouseButtonIndex)
	{
		UpdateShapeListButtons();
	}
}
