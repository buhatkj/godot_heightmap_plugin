using Godot;


[Tool]
public partial class HTFlowContainer : Container
{
	private const int Separation = 2;

	public override void _Notification(int what)
	{
		if (what == NotificationSortChildren)
			_SortChildren2();
	}

	// TODO Function with ugly name to workaround a Godot 3.1 issue
	// See https://github.com/godotengine/godot/pull/38396
	private void _SortChildren2()
	{
		float maxX = Size.X - Separation;
		var pos = new Vector2(Separation, Separation);
		int lineHeight = 0;

		for (int i = 0; i < GetChildCount(); i++)
		{
			var childNode = GetChild(i);
			if (!(childNode is Control child))
				continue;

			var rect = child.GetRect();

			if (rect.Size.Y > lineHeight)
				lineHeight = (int)rect.Size.Y;

			if (pos.X + rect.Size.X > maxX)
			{
				pos.X = Separation;
				pos.Y += lineHeight + Separation;
				lineHeight = (int)rect.Size.Y;
			}

