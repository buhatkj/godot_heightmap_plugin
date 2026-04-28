using Godot;
using System;

[Tool]
public partial class HTBrushEditorOverlay : Control
{
	private const int MIN_UI_CIRCLE_SIZE = 40;
	private const int MAX_UI_CIRCLE_SIZE = 500;

	[Export]
	public float BrushSizeFactor { get; set; } = 2.5f;

	[Export]
	public float MinValue { get; set; } = -1;

	[Export]
	public float MaxValue { get; set; } = -1;

	[Signal]
	public delegate void OnValueSelectedEventHandler(int newValue);

	[Signal]
	public delegate void OnCancelEventHandler();

	private TextureRect _brushSizeBackground;
	private TextureRect _brushSizePreview;
	private Label _valueLabel;
	private Label _overlayNameLabel;
	private HSlider _exponentialSlider;

	private Color _brushPreviewColor = Color.Color8(144, 238, 144);
	private float _dpiScale = 1.0f;
	private float _value = 0.0f;
	private int _backgroundMargin = 10;

	public override void _EnterTree()
	{
		_brushSizeBackground = GetNode<TextureRect>("%BrushSizeBackground");
		_brushSizePreview = GetNode<TextureRect>("%BrushSizePreview");
		_valueLabel = GetNode<Label>("%ValueLabel");
		_overlayNameLabel = GetNode<Label>("%OverlayNameLabel");
		_exponentialSlider = GetNode<HSlider>("%ExponentialSlider");
	}

	public override void _PhysicsProcess(double delta)
	{
		UpdateSize(GetMouseDistance());
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Left && mouseButton.Pressed)
			{
				EmitSignal(SignalName.OnValueSelected, (int)_value);
			}
			else
			{
				EmitSignal(SignalName.OnCancel);
			}
		}
		if (@event is InputEventKey keyEvent)
		{
			if (keyEvent.Keycode == Key.Escape && keyEvent.Pressed)
			{
				EmitSignal(SignalName.OnCancel);
			}
		}
	}

	public void SetBrushPreviewColor(Color brushColor)
	{
		_brushPreviewColor = brushColor;
		UpdateBrushPreviewColor();
	}

	private void UpdateBrushPreviewColor()
	{
		_brushSizePreview.Modulate = _brushPreviewColor;
	}

	public void SetOverlayName(string overlayLabelName)
	{
		_overlayNameLabel.Text = overlayLabelName;
	}

	private void UpdateSize(float value)
	{
		var dist = (float)Mathf.Clamp((int)(value * BrushSizeFactor), (int)(MIN_UI_CIRCLE_SIZE * _dpiScale), (int)(MAX_UI_CIRCLE_SIZE * _dpiScale));
		var uiSize = (float)Mathf.Clamp((int)dist, (int)(MIN_UI_CIRCLE_SIZE * _dpiScale), (int)(MAX_UI_CIRCLE_SIZE * _dpiScale));
		_brushSizeBackground.Size = new Vector2(uiSize + _backgroundMargin, uiSize + _backgroundMargin);
		_brushSizeBackground.Position = new Vector2(-((uiSize / 2) + (_backgroundMargin / 2)), -((uiSize / 2) + (_backgroundMargin / 2)));
		_brushSizePreview.Size = new Vector2(uiSize, uiSize);
		_brushSizePreview.Position = new Vector2(-(uiSize / 2), -(uiSize / 2));

		_exponentialSlider.MinValue = MIN_UI_CIRCLE_SIZE * _dpiScale;
		_exponentialSlider.MaxValue = MAX_UI_CIRCLE_SIZE * _dpiScale;
		_exponentialSlider.Value = (_exponentialSlider.MinValue + _exponentialSlider.MaxValue) - uiSize;

		var reValue = Mathf.Abs(1.0f - _exponentialSlider.GetAsRatio()) * (MaxValue - MinValue);
		reValue += MinValue;

		_value = (float)Mathf.Round(reValue);
		_valueLabel.Text = _value.ToString();
	}

	public void ApplyDpiScale(float dpiScale)
	{
		_dpiScale = dpiScale;
	}

	public void SetupStartPosition(Vector2 startPos, float initialValue)
	{
		Position = startPos;

		_exponentialSlider.MinValue = MIN_UI_CIRCLE_SIZE * _dpiScale;
		_exponentialSlider.MaxValue = MAX_UI_CIRCLE_SIZE * _dpiScale;

		var reverse = (initialValue - MinValue) / (MaxValue - MinValue);
		reverse = Mathf.Abs(1 - reverse);
		_exponentialSlider.SetAsRatio(reverse);

		var uiSize = (_exponentialSlider.MinValue + _exponentialSlider.MaxValue) - _exponentialSlider.Value;

		Position = new Vector2( (float)(Position.X - (uiSize / BrushSizeFactor)), Position.Y);
	}

	private float GetMouseDistance()
	{
		var globalMousePos = GetGlobalMousePosition();

		var distance = Position.DistanceTo(globalMousePos);
		if (Position.X > globalMousePos.X)
		{
			distance = 0;
		}

		return distance;
	}
}