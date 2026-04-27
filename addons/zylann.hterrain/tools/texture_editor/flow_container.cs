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
		}

		// Create
 line control
		var line = new Line2D();
		line.Points = new Godot.Collections.Array();
		line.Points.Add(pos);
		line.Points.Add(new Vector2(pos.X + rect.Size.X, pos.Y));
		line.Width = (int)rect.Size.X;
		line.Height = (int)rect.Size.Y;
		line.LineWidth = 1;
		line.Color = new Color(0.5f, 0.5f, 0.5f, 0.3f);

		// Create label control
		var label = new Label();
		label.Position = pos + new Vector2(2, lineHeight / 2);
		label.Text = (string)rect.Data["label"];
		label.AddThemeOverrideControl("normal", "background", new Texture2DRect(GetTexture(), 0, 0, 1, 1), 0, false);

		line.AddChild(label);

		// Create texture rect for background
		var texRect = new TextureRect();
		texRect.Texture = GetTexture();
		texRect.Position = pos;
		texRect.Size = rect.Size;
		texRect.Stretch = false;

		line.AddChild(texRect);

		// Create button for toggling line visibility
		var btn = new Button();
		btn.Position = pos + rect.Size;
		btn.Size = new Vector2(16, 16);
		btn.AddThemeOverrideControl("normal", "background", new Texture2DRect(GetTexture(), 0, 0, 1, 1), 0, false);

		var btnToggle = new CheckBox();
		btnToggle.Position = pos + rect.Size + new Vector2(2, 0);
		btnToggle.AddThemeOverrideControl("normal", "check", new Texture2DRect(GetTexture(), 0, 0, 1, 1), 0, false);
		btnToggle.Toggled += (bool t) => ToggleLine(line, t);

		line.AddChild(btn);
		line.AddChild(btnToggle);

		lines.Add(line);

		// Add to _textureSetEditor if it exists
		var texRect2 = new TextureRect();
		texRect2.Texture = GetTexture();
		texRect2.Position = pos;
		texRect2.Size = rect.Size;
		texRect2.Stretch = false;

		line.AddChild(texRect2);

		// Create button for toggling line visibility
		var btn2 = new Button();
		btn2.Position = pos + rect.Size;
		btn2.Size = new Vector2(16, 16);
		btn2.AddThemeOverrideControl("normal", "background", new Texture2DRect(GetTexture(), 0, 0, 1, 1), 0, false);

		var btnToggle2 = new CheckBox();
		btnToggle2.Position = pos + rect.Size + new Vector2(2, 0);
		btnToggle2.AddThemeOverrideControl("normal", "check", new Texture2DRect(GetTexture(), 0, 0, 1, 1), 0, false);
		btnToggle2.Toggled += (bool t) => ToggleLine(line, t);

		line.AddChild(btn);
		line.AddChild(btnToggle2);

		_lines?.Add(line);
	}
}
