using Godot;
using System;

[Tool]
public partial class HTBrushEditor : Control
{
    private Slider _sizeSlider;
    private SpinBox _sizeSpinBox;
    private Slider _opacitySlider;
    private Control _opacityControl;
    private SpinBox _opacitySpinBox;
    private Label _opacityLabel;

    private Control _flattenHeightContainer;
    private SpinBox _flattenHeightBox;
    private Label _flattenHeightLabel;
    private Button _flattenHeightPickButton;

    private ColorPickerButton _colorPicker;
    private Label _colorLabel;

    private Slider _densitySlider;
    private Label _densityLabel;

    private Label _holesLabel;
    private CheckBox _holesCheckbox;

    private Label _slopeLimitLabel;
    private HTIntervalSlider _slopeLimitControl;

    private TextureRect _shapeTextureRect;

    private HTTerrainPainter _terrainPainter;
    private HTBrushSettingsDialog _brushSettingsDialog = null;
    private HTLoggerBase _logger;

    private Control _tempNode;
    private GridContainer _gridContainer;

    public override void _EnterTree()
    {
        _logger = HTLogger.GetFor(this);

        _sizeSlider = GetNode<Slider>("GridContainer/BrushSizeControl/Slider");
        _sizeSpinBox = GetNode<SpinBox>("GridContainer/BrushSizeControl/SpinBox");

        _opacitySlider = GetNode<Slider>("GridContainer/BrushOpacityControl/Slider");
        _opacityControl = GetNode<Control>("GridContainer/BrushOpacityControl");
        _opacitySpinBox = GetNode<SpinBox>("GridContainer/BrushOpacityControl/SpinBox");
        _opacityLabel = GetNode<Label>("GridContainer/BrushOpacityLabel");

        _flattenHeightContainer = GetNode<Control>("GridContainer/HB");
        _flattenHeightBox = GetNode<SpinBox>("GridContainer/HB/FlattenHeightControl");
        _flattenHeightLabel = GetNode<Label>("GridContainer/FlattenHeightLabel");
        _flattenHeightPickButton = GetNode<Button>("GridContainer/HB/FlattenHeightPickButton");

        _colorPicker = GetNode<ColorPickerButton>("GridContainer/ColorPickerButton");
        _colorLabel = GetNode<Label>("GridContainer/ColorLabel");

        _densitySlider = GetNode<Slider>("GridContainer/DensitySlider");
        _densityLabel = GetNode<Label>("GridContainer/DensityLabel");

        _holesLabel = GetNode<Label>("GridContainer/HoleLabel");
        _holesCheckbox = GetNode<CheckBox>("GridContainer/HoleCheckbox");

        _slopeLimitLabel = GetNode<Label>("GridContainer/SlopeLimitLabel");
        _slopeLimitControl = GetNode<HTIntervalSlider>("GridContainer/SlopeLimit");

        _shapeTextureRect = GetNode<TextureRect>("BrushShapeButton/TextureRect");

        _tempNode = GetNode<Control>("Temp");
        _gridContainer = GetNode<GridContainer>("GridContainer");
    }

    public override void _Ready()
    {
        _sizeSlider.ValueChanged += OnSizeSliderValueChanged;
        _sizeSlider.Share(_sizeSpinBox);
        _opacitySlider.ValueChanged += OnOpacitySliderValueChanged;
        _opacitySlider.Share(_opacitySpinBox);
        _flattenHeightBox.ValueChanged += OnFlattenHeightBoxValueChanged;
        _colorPicker.ColorChanged += OnColorPickerColorChanged;
        _densitySlider.ValueChanged += OnDensitySliderChanged;
        _holesCheckbox.Toggled += OnHolesCheckboxToggled;
        _slopeLimitControl.Changed += OnSlopeLimitChanged;

        _sizeSlider.MaxValue = HTBrush.MAX_SIZE_FOR_SLIDERS;
        _sizeSlider.MinValue = HTBrush.MIN_SIZE_FOR_SLIDERS;
        _opacitySlider.MaxValue = HTBrush.MAX_OPACITY_FOR_SLIDERS;
        _opacitySlider.MinValue = HTBrush.MIN_OPACITY_FOR_SLIDERS;
    }

    public void SetupDialogs(Node baseControl)
    {
        GDCompat.AssertMsg(_brushSettingsDialog == null, "Brush settings dialog must not be already created");
        var scene = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/brush/settings_dialog/brush_settings_dialog.tscn");
        _brushSettingsDialog = scene.Instantiate<HTBrushSettingsDialog>();
        baseControl.AddChild(_brushSettingsDialog);

        // That dialog has sub-dialogs
        _brushSettingsDialog.SetupDialogs(baseControl);
        _brushSettingsDialog.SetBrush(_terrainPainter.GetBrush());
    }

    public override void _ExitTree()
    {
        if (_brushSettingsDialog != null)
        {
            _brushSettingsDialog.QueueFree();
            _brushSettingsDialog = null;
        }
    }

    private void SetVisibilityOf(Control node, bool v)
    {
        node.GetParent().RemoveChild(node);
        if (v)
        {
            _gridContainer.AddChild(node);
        }
        else
        {
            _tempNode.AddChild(node);
        }
        node.Visible = v;
    }

    public void SetTerrainPainter(HTTerrainPainter terrainPainter)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.FlattenHeightChanged -= OnFlattenHeightChanged;
            _terrainPainter.GetBrush().ShapesChanged -= OnBrushShapesChanged;
            _terrainPainter.GetBrush().ShapeIndexChanged -= OnBrushShapeIndexChanged;
            _terrainPainter.GetBrush().SizeChanged -= OnBrushSizeChanged;
            _terrainPainter.GetBrush().OpacityChanged -= OnBrushOpacityChanged;
        }

        _terrainPainter = terrainPainter;

        if (_terrainPainter != null)
        {
            // TODO Had an issue in Godot 3.2.3 where mismatching type would silently cast to null...
            // It happens if the argument went through a Variant (for example if call_deferred is used)
            GDCompat.AssertMsg(_terrainPainter != null, "Terrain painter must not be null");
        }

        if (_terrainPainter != null)
        {
            // Initial brush params
            _sizeSlider.Value = _terrainPainter.GetBrush().GetSize();
            _opacitySlider.Value = _terrainPainter.GetBrush().GetOpacity() * _opacitySlider.MaxValue;
            // Initial specific params
            _flattenHeightBox.Value = _terrainPainter.GetFlattenHeight();
            _colorPicker.GetPicker().Color = _terrainPainter.GetColor();
            _densitySlider.Value = _terrainPainter.GetDetailDensity();
            _holesCheckbox.ButtonPressed = !_terrainPainter.GetMaskFlag();

            var low = Mathf.RadToDeg(_terrainPainter.GetSlopeLimitLowAngle());
            var high = Mathf.RadToDeg(_terrainPainter.GetSlopeLimitHighAngle());
            _slopeLimitControl.SetValues(low, high);

            SetDisplayMode(_terrainPainter.GetMode());

            // Load default brush
            var brush = _terrainPainter.GetBrush();
            var defaultShapeFpath = HTBrush.DEFAULT_BRUSH_TEXTURE_PATH;
            var defaultShape = HTBrush.LoadShapeFromImageFile(defaultShapeFpath, _logger);
            brush.SetShapes(new ImageTexture[] { defaultShape });
            UpdateShapePreview();

            _terrainPainter.FlattenHeightChanged += OnFlattenHeightChanged;
            brush.ShapesChanged += OnBrushShapesChanged;
            brush.ShapeIndexChanged += OnBrushShapeIndexChanged;
            brush.SizeChanged += OnBrushSizeChanged;
            brush.OpacityChanged += OnBrushOpacityChanged;
        }
    }

    private void OnFlattenHeightChanged()
    {
        _flattenHeightBox.Value = _terrainPainter.GetFlattenHeight();
        _flattenHeightPickButton.ButtonPressed = false;
    }

    private void OnBrushShapesChanged()
    {
        UpdateShapePreview();
    }

    private void OnBrushSizeChanged(int newSize)
    {
        UpdateBrushSize(newSize);
    }

    private void OnBrushOpacityChanged(float newOpacity)
    {
        UpdateBrushOpacity(newOpacity);
    }

    private void OnBrushShapeIndexChanged()
    {
        UpdateShapePreview();
    }

    private void UpdateShapePreview()
    {
        var brush = _terrainPainter.GetBrush();
        var i = brush.GetShapeIndex();
        _shapeTextureRect.Texture = brush.GetShape(i);
    }

    private void UpdateBrushSize(int newSize)
    {
        if (_terrainPainter != null)
        {
            _sizeSlider.SetValueNoSignal(newSize);
        }
    }

    private void UpdateBrushOpacity(float newOpacity)
    {
        if (_terrainPainter != null)
        {
            _opacitySlider.SetValueNoSignal(newOpacity * _opacitySlider.MaxValue);
        }
    }

    public void SetDisplayMode(int mode)
    {
        var showFlatten = mode == HTTerrainPainter.ModeFlatten;
        var showColor = mode == HTTerrainPainter.ModeColor;
        var showDensity = mode == HTTerrainPainter.ModeDetail;
        var showOpacity = mode != HTTerrainPainter.ModeMask;
        var showHoles = mode == HTTerrainPainter.ModeMask;
        var showSlopeLimit =
            mode == HTTerrainPainter.ModeSplat || mode == HTTerrainPainter.ModeDetail;

        SetVisibilityOf(_opacityLabel, showOpacity);
        SetVisibilityOf(_opacityControl, showOpacity);

        SetVisibilityOf(_colorLabel, showColor);
        SetVisibilityOf(_colorPicker, showColor);

        SetVisibilityOf(_flattenHeightLabel, showFlatten);
        SetVisibilityOf(_flattenHeightContainer, showFlatten);

        SetVisibilityOf(_densityLabel, showDensity);
        SetVisibilityOf(_densitySlider, showDensity);

        SetVisibilityOf(_holesLabel, showHoles);
        SetVisibilityOf(_holesCheckbox, showHoles);

        SetVisibilityOf(_slopeLimitLabel, showSlopeLimit);
        SetVisibilityOf(_slopeLimitControl, showSlopeLimit);

        _flattenHeightPickButton.ButtonPressed = false;
    }

    private void OnSizeSliderValueChanged(double v)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.SetBrushSize((int)v);
        }
    }

    private void OnOpacitySliderValueChanged(double v)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.SetOpacity((float)_opacitySlider.Ratio);
        }
    }

    private void OnFlattenHeightBoxValueChanged(double v)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.SetFlattenHeight((float)v);
        }
    }

    private void OnColorPickerColorChanged(Color v)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.SetColor(v);
        }
    }

    private void OnDensitySliderChanged(double v)
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.SetDetailDensity((float)v);
        }
    }

    private void OnHolesCheckboxToggled(bool v)
    {
        if (_terrainPainter != null)
        {
            // When checked, we draw holes. When unchecked, we clear holes
            _terrainPainter.SetMaskFlag(!v);
        }
    }

    public void OnBrushShapeButtonPressed()
    {
        _brushSettingsDialog.PopupCentered();
    }

    public void OnFlattenHeightPickButtonPressed()
    {
        _terrainPainter.SetMeta("pick_height", true);
    }

    private void OnSlopeLimitChanged()
    {
        var low = Mathf.DegToRad(_slopeLimitControl.GetLowValue());
        var high = Mathf.DegToRad(_slopeLimitControl.GetHighValue());
        _terrainPainter.SetSlopeLimitAngles(low, high);
    }
}
