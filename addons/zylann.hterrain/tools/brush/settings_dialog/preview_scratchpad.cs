using Godot;
using System;

[Tool]
public partial class HTPreviewScratchpad : Control
{
	private TextureRect _textureRect;
	private HTPreviewPainter _painter;
	private HTLoggerBase _logger;

	public override void _EnterTree()
	{
		_logger = HTLogger.GetFor(this);
		_textureRect = GetNode<TextureRect>("TextureRect");
		_painter = GetNode<HTPreviewPainter>("Painter");
	}

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
		{
			// If it runs in the edited scene,
			// saving the scene would also save the ImageTexture in it...
			return;
		}
		ResetImage();
		// Default so it doesn't crash when painting and can be tested
		var defaultBrushTexture =
			HTEditorUtil.LoadTexture(HTBrush.DEFAULT_BRUSH_TEXTURE_PATH, _logger);
		_painter.GetBrush().SetShapes(new ImageTexture[] { defaultBrushTexture });
	}

	public void ResetImage()
	{
		var image = Image.CreateEmpty((int)_textureRect.Size.X, (int)_textureRect.Size.Y, false, Image.Format.Rgb8);
		image.Fill(new Color(1, 1, 1));

		var texture = ImageTexture.CreateFromImage(image);
		_textureRect.Texture = texture;
		_painter.SetImageTexture(image, texture);
	}

	public HTPreviewPainter GetPainter()
	{
		return _painter;
	}

	public override void _GuiInput(InputEvent @event)
	{
		var mm = @event as InputEventMouseMotion;
		if (mm != null)
		{
			if (Input.IsMouseButtonPressed(MouseButton.Left))
			{
				_painter.PaintInput(mm.Position, mm.Pressure);
			}
			QueueRedraw();
			return;
		}

		var mb = @event as InputEventMouseButton;
		if (mb != null)
		{
			if (mb.ButtonIndex == MouseButton.Left)
			{
				if (mb.Pressed)
				{
					// TODO `pressure` is not available on button events
					// So I have to assume zero... which means clicks do not paint anything?
					_painter.PaintInput(mb.Position, 0.0f);
				}
				else
				{
					_painter.GetBrush().OnPaintEnd();
				}
			}
			return;
		}
	}

	public override void _Draw()
	{
		var mpos = GetLocalMousePosition();
		var brush = _painter.GetBrush();
		DrawArc(mpos, 0.5f * brush.GetSize(), -Mathf.Pi, Mathf.Pi, 32, new Color(1, 0.2f, 0.2f), 2.0f, true);
	}
}