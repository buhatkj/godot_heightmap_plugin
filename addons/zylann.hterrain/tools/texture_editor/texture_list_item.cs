using Godot;

[Tool]
public partial class HTTextureListItem : PanelContainer
{
	private const string DummyTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	private TextureRect _textureRect;
	private Label _label;
	private bool _selected = false;

	public override void _Ready()
	{
		_textureRect = GetNode<TextureRect>("VB/TextureRect");
		_label = GetNode<Label>("VB/Label");
	}

	public void SetText(string text)
	{
		_label.Text = text;
	}

	public void SetTexture(Texture texture, int textureLayer)
	{
		if (texture is TextureLayered)
		{
			var mat = _textureRect.Material;
			if (mat == null || !(mat is ShaderMaterial))
			{
				mat = new ShaderMaterial();
				_textureRect.Material = mat;
			}
			var shaderMat = (ShaderMaterial)mat;
			shaderMat.SetShaderParameter("u_texture_array", texture);
			shaderMat.SetShaderParameter("u_index", textureLayer);
			_textureRect.Texture = GD.Load<ImageTexture>(DummyTexturePath);
		}
		else
		{
			_textureRect.Texture = texture as ImageTexture;
			_textureRect.Material = null;
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		var mb = @event as InputEventMouseButton;
		if (mb != null && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			GrabFocus();
			SetSelected(true, true);
			if (mb.DoubleClick)
			{
				GetParent<Container>().GetParent<Container>().Call(MethodName._on_item_activated, this);
			}
		}
	}

	public void SetSelected(bool selected, bool notify)
	{
		if (selected == _selected)
		{
			return;
		}
		_selected = selected;
		QueueRedraw();
		_label.Modulate = _selected ? Colors.Black : Colors.White;
		if (notify)
		{
			GetParent<Container>().GetParent<Container>().Call(MethodName._on_item_selected, this);
		}
	}

	public override void _Draw()
	{
		Color color;
		if (_selected)
		{
			color = GetThemeColor("accent_color", "Editor");
		}
		else
		{
			color = new Color(0.0f, 0.0f, 0.0f, 0.5f);
		}
		DrawRect(new Rect2(Vector2.Zero, Size), color);
	}
}