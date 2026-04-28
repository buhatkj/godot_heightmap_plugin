using Godot;

/// <summary>
/// Simple container keeping its children under the same aspect ratio.
/// </summary>
[Tool]
public partial class HTRatioContainer : Container
{
	private float _ratio = 1.0f;

	[Export]
	public float Ratio
	{
		get => _ratio;
		set { _ratio = value; QueueSort(); }
	}

	public override void _Notification(int what)
	{
		if (what == NotificationSortChildren)
			SortChildren2();
	}

	// Ugly name to work around a historical Godot issue
	private void SortChildren2()
	{
		for (int i = 0; i < GetChildCount(); i++)
		{
			var child = GetChild(i);
			if (child is not Control ctrl)
				continue;

			float w = Size.X;
			float h = Size.X / _ratio;

			if (h > Size.Y)
			{
				h = Size.Y;
				w = h * _ratio;
			}

			var rect = new Rect2(0, 0, w, h);
			FitChildInRect(ctrl, rect);
		}
	}
}
