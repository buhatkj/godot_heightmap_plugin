using Godot;
using System;
using System.Collections.Generic;


/// <summary>
/// Slider with two handles representing an interval.
/// </summary>
[Tool]
public partial class HTIntervalSlider : Control
{
	private const int ValueLow = 0;
	private const int ValueHigh = 1;
	private const int ValueCount = 2;
	private const int FgMargin = 1;

	[Signal]
	public delegate void ChangedEventHandler();

	private float _minValue = 0.0f;
	private float _maxValue = 1.0f;
	private float[] _values = [0.2f, 0.6f];
	private bool _grabbing = false;

	public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetPropertyList()
	{
		var list = new Godot.Collections.Array<Godot.Collections.Dictionary>
		{
			new Godot.Collections.Dictionary
			{
				{ "name", "min_value" },
				{ "type", (int)Variant.Type.Float },
				{ "usage", (int)PropertyUsageFlags.Editor }
			},
			new Godot.Collections.Dictionary
			{
				{ "name", "max_value" },
				{ "type", (int)Variant.Type.Float },
				{ "usage", (int)PropertyUsageFlags.Editor }
			},
			new Godot.Collections.Dictionary
			{
				{ "name", "range" },
				{ "type", (int)Variant.Type.Vector2 },
				{ "usage", (int)PropertyUsageFlags.Storage }
			}
		};
		return list;
	}

	public override Variant _Get(StringName property)
	{
		return property.ToString() switch
		{
			"min_value" => _minValue,
			"max_value" => _maxValue,
			"range" => new Vector2(_minValue, _maxValue),
			_ => null
		};
	}

	public override bool _Set(StringName property, Variant value)
	{
		switch (property.ToString())
		{
			case "min_value":
				_minValue = Mathf.Min((float)value, _maxValue);
				QueueRedraw();
				return true;
			case "max_value":
				_maxValue = Mathf.Max((float)value, _minValue);
				QueueRedraw();
				return true;
			case "range":
				var rangeVec = (Vector2)value;
				_minValue = rangeVec.X;
				_maxValue = rangeVec.Y;
				return true;
		}
		return false;
	}

	public void SetValues(float low, float high)
	{
		if (low > high)
			low = high;
		if (high < low)
			high = low;
		_values[ValueLow] = low;
		_values[ValueHigh] = high;
		QueueRedraw();
	}

	public void SetValue(int i, float v, bool notifyChange)
	{
		float minValue = _minValue;
		float maxValue = _maxValue;

		switch (i)
		{
			case ValueLow:
				maxValue = _values[ValueHigh];
				break;
			case ValueHigh:
				minValue = _values[ValueLow];
				break;
			default:
				GDCompat.AssertMsg(false, "Invalid interval slider index");
				return;
		}

		v = Mathf.Clamp(v, minValue, maxValue);
		if (v != _values[i])
		{
			_values[i] = v;
			QueueRedraw();
			if (notifyChange)
				EmitSignal(SignalName.Changed);
		}
	}

	public float GetValue(int i)
	{
		return _values[i];
	}

	public float GetLowValue()
	{
		return _values[ValueLow];
	}

	public float GetHighValue()
	{
		return _values[ValueHigh];
	}

	public float GetRatio(int i)
	{
		return _ValueToRatio(_values[i]);
	}

	public float GetLowRatio()
	{
		return GetRatio(ValueLow);
	}

	public float GetHighRatio()
	{
		return GetRatio(ValueHigh);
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

	private int GetClosestIndex(float ratio)
	{
		float distanceLow  = Mathf.Abs(ratio - GetLowRatio());
		float distanceHigh = Mathf.Abs(ratio - GetHighRatio());
		return distanceLow < distanceHigh ? ValueLow : ValueHigh;
	}

	private void SetFromPixel(float px)
	{
		float r = (px - FgMargin) / (Size.X - FgMargin * 2.0f);
		int   i = GetClosestIndex(r);
		float v = _RatioToValue(r);
		SetValue(i, v, true);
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
					_grabbing = true;
					SetFromPixel(mb.Position.X);
				}
			}
			else
			{
				if (mb.ButtonIndex == MouseButton.Left)
					_grabbing = false;
			}
			return;
		}

		var mm = @event as InputEventMouseMotion;
		if (mm != null)
		{
			if (_grabbing)
				SetFromPixel(mm.Position.X);
			return;
		}
	}

	public override void _Draw()
	{
		const int GrabberWidth       = 3;
		const int BackgroundVMargin  = 0;
		const int ForegroundMargin   = FgMargin;
		var grabberColor    = new Color(0.8f, 0.8f, 0.8f);
		var intervalColor   = new Color(0.4f, 0.4f, 0.4f);
		var backgroundColor = new Color(0.1f, 0.1f, 0.1f);

		var controlRect = new Rect2(Vector2.Zero, Size);

		var bgRect = new Rect2(
			controlRect.Position.X,
			controlRect.Position.Y + BackgroundVMargin,
			controlRect.Size.X,
			controlRect.Size.Y - 2 * BackgroundVMargin);
		DrawRect(bgRect, backgroundColor);

		var fgRect   = controlRect.Grow(-ForegroundMargin);
		float lowRatio  = GetLowRatio();
		float highRatio = GetHighRatio();

		float lowX  = fgRect.Position.X + lowRatio  * fgRect.Size.X;
		float highX = fgRect.Position.X + highRatio * fgRect.Size.X;
		DrawRect(new Rect2(lowX, fgRect.Position.Y, highX - lowX, fgRect.Size.Y), intervalColor);

		lowX  = fgRect.Position.X + lowRatio  * (fgRect.Size.X - GrabberWidth);
		highX = fgRect.Position.X + highRatio * (fgRect.Size.X - GrabberWidth);
		foreach (float x in new float[] { lowX, highX })
			DrawRect(new Rect2(x, fgRect.Position.Y, GrabberWidth, fgRect.Size.Y), grabberColor);
	}
}
