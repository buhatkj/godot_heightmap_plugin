using Godot;

[Tool]
public partial class HTSourceFileItemEditor : Control
{
	private const string EmptyTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	[Signal]
	public delegate void LoadPressedEventHandler();

	[Signal]
	public delegate void ClearPressedEventHandler();

	private Label _label;
	private TextureRect _textureRect;
	private Button[] _buttons;
	private Material _material;
	private bool _isEmpty = true;

	public override void _Ready()
	{
		_label = GetNode<Label>("Label");
		_textureRect = GetNode<TextureRect>("TextureRect");
		_buttons = new[]
		{
			GetNode<Button>("LoadButton"),
			GetNode<Button>("ClearButton")
		};
	}

	public void SetLabel(string text)
	{
		_label.Text = text;
	}

	public void SetTexture(Texture tex)
	{
		if (tex == null)
		{
			_textureRect.Texture = GD.Load<ImageTexture>(EmptyTexturePath);
			_textureRect.Material = null;
			_isEmpty = true;
		}
		else
		{
			_textureRect.Texture = tex as ImageTexture;
			_textureRect.Material = _material;
			_isEmpty = false;
		}
	}

	public void SetTextureTooltip(string msg)
	{
		_textureRect.TooltipText = msg;
	}

	private void _OnLoadButtonPressed()
	{
		EmitSignal(SignalName.LoadPressed);
	}

	private void _OnClearButtonPressed()
	{
		EmitSignal(SignalName.ClearPressed);
	}

	public void SetMaterial(Material mat)
	{
		_material = mat;
		if (!_isEmpty)
		{
			_textureRect.Material = _material;
		}
	}

	public void SetEnabled(bool enabled)
	{
		foreach (var b in _buttons)
		{
			b.Disabled = !enabled;
		}
	}
}