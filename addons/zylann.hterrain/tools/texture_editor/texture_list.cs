using Godot;

/// <summary>
/// Custom texture list container with support for TextureArray and custom shaders
/// </summary>
[Tool]
public partial class HTTextureList : ScrollContainer
{
	[Signal]
	public delegate void ItemSelectedEventHandler(int index);

	[Signal]
	public delegate void ItemActivatedEventHandler(int index);

	private Container _container;
	private int _selectedItem = -1;

	public override void _Ready()
	{
		_container = GetNode<Container>("Container");
	}

	/// <summary>
	/// Note: the texture can be a TextureArray, which does not inherit Texture
	/// </summary>
	public void AddItem(string text, Texture texture, int textureLayer = 0)
	{
		var scene = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/texture_editor/texture_list_item.tscn");
		var item = scene.Instantiate<HTTextureListItem>();
		_container.AddChild(item);
		item.SetText(text);
		item.SetTexture(texture, textureLayer);
	}

	public int GetItemCount()
	{
		return _container.GetChildCount();
	}

	public void SetItemTexture(int index, Texture tex, int layer = 0)
	{
		var child = _container.GetChild<HTTextureListItem>(index);
		child.SetTexture(tex, layer);
	}

	public int GetSelectedItem()
	{
		return _selectedItem;
	}

	public void Clear()
	{
		for (int i = _container.GetChildCount() - 1; i >= 0; i--)
		{
			var child = _container.GetChild(i);
			if (child is Control ctrl)
			{
				ctrl.QueueFree();
			}
		}
		_selectedItem = -1;
	}

	public void _on_item_selected(HTTextureListItem item)
	{
		_selectedItem = item.GetIndex();
		for (int i = 0; i < _container.GetChildCount(); i++)
		{
			var child = _container.GetChild(i);
			if (child is HTTextureListItem listItem && child != item)
			{
				listItem.SetSelected(false, false);
			}
		}
		EmitSignal(SignalName.ItemSelected, _selectedItem);
	}

	public void _on_item_activated(HTTextureListItem item)
	{
		EmitSignal(SignalName.ItemActivated, item.GetIndex());
	}

	public override void _Draw()
	{
		DrawRect(GetRect(), new Color(0, 0, 0, 0.3f));
	}
}