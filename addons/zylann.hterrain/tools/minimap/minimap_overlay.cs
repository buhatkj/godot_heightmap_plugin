using Godot;

[Tool]
public partial class HTMinimapOverlay : Control
{
	[Export]
	public ImageTexture CursorTexture { get; set; }

	[Export]
	public ImageTexture OutOfRangeTexture { get; set; }

	private Sprite2D _sprite;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("Cursor");
	}

	public void SetCursorPositionNormalized(Vector2 posNorm, Vector2 dir)
	{
		if (new Rect2(0, 0, 1, 1).HasPoint(posNorm))
		{
			_sprite.Texture = CursorTexture;
		}
		else
		{
			posNorm.X = Mathf.Clamp(posNorm.X, 0.0f, 1.0f);
			posNorm.Y = Mathf.Clamp(posNorm.Y, 0.0f, 1.0f);
			_sprite.Texture = OutOfRangeTexture;
		}

		_sprite.Position = posNorm * Size;
		_sprite.Rotation = dir.Angle();
	}
}