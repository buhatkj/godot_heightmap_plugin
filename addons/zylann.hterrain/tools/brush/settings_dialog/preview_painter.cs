using Godot;
using System;

[Tool]
public partial class HTPreviewPainter : Node
{
	private HTPainter _painter;
	private HTBrush _brush;

	public override void _EnterTree()
	{
		var p = new HTPainter();
		// The name is just for debugging
		p.Name = "Painter";
		AddChild(p);
		_painter = p;

		_brush = new HTBrush();
	}

	public void SetImageTexture(Image image, ImageTexture texture)
	{
		_painter.SetImage(image, texture);
	}

	public HTBrush GetBrush()
	{
		return _brush;
	}

	// This may be called from an `_input` callback
	public void PaintInput(Vector2 position, float pressure)
	{
		var p = _painter;

		if (!_brush.ConfigurePaintInput(new HTPainter[] { p }, position, pressure))
		{
			return;
		}

		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/color.gdshader"));
		p.SetBrushShaderParam("u_color", new Color(0, 0, 0, 1));
		p.PaintInput(position);
	}
}