using Godot;
using System;


[Tool]
public partial class HTSpinSlider : Control
{
	private const int FgMargin = 2;
	private const int MaxDecimalsVisual = 3;

	[Signal]
	public delegate void ValueChangedEventHandler(float value);

	private float _value = 0.0f;
	[Export]
	public float Value
	{
		get => _value;
		set => SetValueNoNotify(value);
	}

	private float _minValue = 0.0f;
	[Export]
	public float MinValue
	{
		get => _minValue;
		set => SetMinValue(value);
	}

	private float _maxValue = 100.0f;
	[Export]
	public float MaxValue
	{
		get => _maxValue;
		set => SetMaxValue(value);
	}

	private string _prefix = "";
	[Export]
	public string Prefix
	{
		get => _prefix;
		set => SetPrefix(value);
	}

	private string _suffix = "";
	[Export]
	public string Suffix
	{
		get => _suffix;
		set => SetSuffix(value);
	}

	private bool _rounded = false;
	[Export]
	public bool Rounded
	{
		get => _rounded;
		set => SetRounded(value);
	}

	private bool _centered = true;
	[Export]
	public bool Centered
	{
		get => _centered;
		set => SetCentered(value);
	}

	private bool _allowGreater = false;
	[Export]
	public bool AllowGreater
	{
		get => _allowGreater;
		set => SetAllowGreater(value);
	}

	private float _greaterMaxValue = 10000.0f;
	[Export]
	public float GreaterMaxValue
	{
		get => _greaterMaxValue;
		set => SetGreaterMaxValue(value);
	}

	private Label _label;
	private Label _label2;
	private LineEdit _lineEdit;
	private bool _ignoreLineEdit = false;
	private bool _pressing = false;
	private bool _grabbing = false;
	private Vector2 _pressPos;

	public override void _EnterTree()
	{
		CustomMinimumSize = new Vector2(32, 28);

		_label = new Label();
		_label.HorizontalAlignment = HorizontalAlignment.Center;
		_label.VerticalAlignment = VerticalAlignment.Center;
		_label.ClipText = true;
		_label.AnchorTop = 0;
		_label.AnchorLeft = 0;
		_label.AnchorRight = 1;
		_label.AnchorBottom = 1;
		_label.MouseFilter = MouseFilterEnum.Ignore;
		_label.AddThemeColorOverride("font_color_shadow", new Color(0, 0, 0, 0.5f));
		_label.AddThemeConstantOverride("shadow_offset_x", 1);
		_label.AddThemeConstantOverride("shadow_offset_y", 1);
		AddChild(_label);

		_label2 = new Label();
		_label2.HorizontalAlignment = HorizontalAlignment.Left;
		_label2.VerticalAlignment = VerticalAlignment.Center;
		_label2.ClipText = true;
		_label2.AnchorTop = 0;
		_label2.AnchorLeft = 0;
		_label2.AnchorRight = 1;
		_label2.AnchorBottom = 1;
		_label2.OffsetLeft = 8;
		_label2.MouseFilter = MouseFilterEnum.Ignore;
		_label2.AddThemeColorOverride("font_color_shadow", new Color(0, 0, 0, 0.5f));
		_label2.AddThemeConstantOverride("shadow_offset_x", 1);
		_label2.AddThemeConstantOverride("shadow_offset_y", 1);
		_label2.Hide();
		AddChild(_label2);

		_lineEdit = new LineEdit();
		_lineEdit.Alignment = HorizontalAlignment.Center;
		_lineEdit.AnchorTop = 0;
		_lineEdit.AnchorLeft = 0;
		_lineEdit.AnchorRight = 1;
		_lineEdit.AnchorBottom = 1;
		_lineEdit.GuiInput += _OnLineEditGuiInput;
		_lineEdit.FocusExited += _OnLineEditFocusExited;
		_lineEdit.TextSubmitted += _OnLineEditTextSubmitted;
		_lineEdit.Hide();
		AddChild(_lineEdit);

		MouseDefaultCursorShape = CursorShape.HSize;
	}

	public override void _Ready()
	{
		// Placeholder method to match GDScript signature
	}

	public void SetCentered(bool pCentered)
	{
		_centered = pCentered;
		if (_centered)
		{
			_label.HorizontalAlignment = HorizontalAlignment.Center;
			_label.OffsetRight = 0;
			_label2.Hide();
		}
		else
		{
			_label.HorizontalAlignment = HorizontalAlignment.Right;
			_label.OffsetRight = -8;
			_label2.Show();
		}
		QueueRedraw();
	}

	public bool IsCentered()
	{
		return _centered;
	}

	public void SetValueNoNotify(float v)
	{
		SetValue(v, false, false);
	}

	public void SetValue(float v, bool notifyChange, bool useSliderMaximum = false)
	{
		if (_allowGreater && !useSliderMaximum)
			v = Mathf.Clamp(v, _minValue, _greaterMaxValue);
		else
			v = Mathf.Clamp(v, _minValue, _maxValue);

		if (v != _value)
		{
			_value = v;
			QueueRedraw();

			if (notifyChange)
				EmitSignal(SignalName.ValueChanged, GetValue());
		}
	}

	public Variant GetValue()
	{
		if (_rounded)
			return (int)Mathf.Round(_value);
		return _value;
	}

	public void SetMinValue(float minv)
	{
		_minValue = minv;
	}

	public float GetMinValue()
	{
		return _minValue;
	}

	public void SetMaxValue(float maxv)
	{
		_maxValue = maxv;
	}

	public float GetMaxValue()
	{
		return _maxValue;
	}

	public void SetGreaterMaxValue(float gmax)
	{
		_greaterMaxValue = gmax;
	}

	public float GetGreaterMaxValue()
	{
		return _greaterMaxValue;
	}

	public void SetRounded(bool b)
	{
		_rounded = b;
		QueueRedraw();
	}

	public bool IsRounded()
	{
		return _rounded;
	}

	public void SetPrefix(string pPrefix)
	{
		_prefix = pPrefix;
		QueueRedraw();
	}

	public string GetPrefix()
	{
		return _prefix;
	}

	public void SetSuffix(string pSuffix)
	{
		_suffix = pSuffix;
		QueueRedraw();
	}

	public string GetSuffix()
	{
		return _suffix;
	}

	public void SetAllowGreater(bool allow)
	{
		_allowGreater = allow;
	}

	public bool IsAllowingGreater()
	{
		return _allowGreater;
	}

	private void _SetFromPixel(float px)
	{
		float r = (px - FgMargin) / (Size.X - FgMargin * 2.0f);
		float v = _RatioToValue(r);
		SetValue(v, true, true);
	}

	public float GetRatio()
	{
		return _ValueToRatio((float)GetValue());
	}

	private float _RatioToValue(float r)
	{
		return r * (_maxValue - _minValue) + _minValue;
	}

	private float _ValueToRatio(float v)
	{
		if (Mathf.Abs(_maxValue - _minValue) < 0.001f)
			return 0.0f;
		return (v - _minValue) / (_maxValue - _minValue);
	}

	private void _OnLineEditGuiInput(InputEvent @event)
	{
		var keyEvent = @event as InputEventKey;
		if (keyEvent != null)
		{
			if (keyEvent.Pressed)
			{
				if (keyEvent.Keycode == Key.Escape)
				{
					_ignoreLineEdit = true;
					_HideLineEdit();
					GrabFocus();
					_ignoreLineEdit = false;
				}
			}
		}
	}

	private void _OnLineEditFocusExited()
	{
		if (_ignoreLineEdit)
			return;
		_EnterText();
	}

	private void _OnLineEditTextSubmitted(string _unusedText)
	{
		_EnterText();
	}

	private void _EnterText()
	{
		string s = _lineEdit.Text.StripEdges();
		if (float.TryParse(s, out float v))
		{
			if (!_allowGreater)
				v = Mathf.Min(v, _maxValue);
			SetValue(v, true, false);
		}
		_HideLineEdit();
	}

	private void _HideLineEdit()
	{
		_lineEdit.Hide();
		_label.Show();
		QueueRedraw();
	}

	private void _ShowLineEdit()
	{
		_lineEdit.Show();
		_lineEdit.Text = Godot.GD.Str(GetValue());
		_lineEdit.SelectAll();
		_lineEdit.GrabFocus();
		_label.Hide();
		QueueRedraw();
	}

	public override void _GuiInput(InputEvent @event)
	{
		var mb = @event as InputEventMouseButton;
		if (mb != null)
		{
			if (mb.Pressed)
			{
				if (mb.ButtonIndex == MouseButton.Left)
				{
					_pressPos = mb.Position;
					_pressing = true;
				}
			}
			else
			{
				if (mb.ButtonIndex == MouseButton.Left)
				{
					_pressing = false;
					if (_grabbing)
					{
						_grabbing = false;
						_SetFromPixel(mb.Position.X);
					}
					else
					{
						_ShowLineEdit();
					}
				}
			}
			return;
		}

		var mm = @event as InputEventMouseMotion;
		if (mm != null)
		{
			if (_pressing && _pressPos.DistanceTo(mm.Position) > 2.0f)
			{
				_grabbing = true;
			}
			if (_grabbing)
			{
				_SetFromPixel(mm.Position.X);
			}
			return;
		}
	}

	public override void _Draw()
	{
		if (_lineEdit.Visible)
			return;

		int backgroundVMargin = 0;
		int foregroundMargin = FgMargin;
		var intervalColor = new Color(0.4f, 0.4f, 0.4f);
		var backgroundColor = new Color(0.1f, 0.1f, 0.1f);

		var controlRect = new Rect2(Vector2.Zero, Size);

		var bgRect = new Rect2(
			controlRect.Position.X,
			controlRect.Position.Y + backgroundVMargin,
			controlRect.Size.X,
			controlRect.Size.Y - 2 * backgroundVMargin);
		DrawRect(bgRect, backgroundColor);

		var fgRect = controlRect.Grow(-foregroundMargin);
		// Clamping the ratio because the value can be allowed to exceed the slider's boundaries
		float ratio = Mathf.Clamp(GetRatio(), 0.0f, 1.0f);
		fgRect = new Rect2(fgRect.Position, new Vector2(fgRect.Size.X * ratio, fgRect.Size.Y));
		DrawRect(fgRect, intervalColor);

		string valueText = GetValue().ToString();

		int dotPos = valueText.IndexOf('.');
		if (dotPos != -1)
		{
			int decimalCount = valueText.Length - dotPos;
			if (decimalCount > MaxDecimalsVisual)
			{
				valueText = valueText.Substring(0, dotPos + MaxDecimalsVisual + 1);
			}
		}

		if (_centered)
		{
			string text = valueText;
			if (_prefix != "") text = _prefix + " " + text;
			if (_suffix != "") text = text + " " + _suffix;
			_label.Text = text;
		}
		else
		{
			_label2.Text = _prefix;
			string text = valueText;
			if (_suffix != "") text = text + " " + _suffix;
			_label.Text = text;
		}
	}
}
