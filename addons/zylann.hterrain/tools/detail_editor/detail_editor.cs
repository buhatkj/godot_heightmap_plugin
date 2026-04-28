using Godot;
using System.Collections.Generic;


[Tool]
public partial class HTDetailEditor : Control
{
	private const string PlaceholderIconTexture = "res://addons/zylann.hterrain/tools/icons/icon_grass.svg";
	private const string DetailLayerIconTexture = "res://addons/zylann.hterrain/tools/icons/icon_detail_layer_node.svg";

	[Signal]
	public delegate void DetailSelectedEventHandler(int index);

	[Signal]
	public delegate void DetailListChangedEventHandler();

	private ItemList _itemList;
	private ConfirmationDialog _confirmationDialog;
	private HTerrain _terrain = null;
	private int _dialogTarget = -1;
	private EditorUndoRedoManager _undoRedoManager;
	private HTImageFileCache _imageCache;
	private HTLoggerBase _logger;

	public HTDetailEditor()
	{
		_logger = HTLogger.GetFor(this);
	}

	public override void _Ready()
	{
		_itemList = GetNode<ItemList>("ItemList");
		_confirmationDialog = GetNode<ConfirmationDialog>("ConfirmationDialog");
		_confirmationDialog.Confirmed += OnConfirmationDialogConfirmed;

		var addButton = GetNode<Button>("VBoxContainer/HBoxContainer/AddButton");
		var removeButton = GetNode<Button>("VBoxContainer/HBoxContainer/RemoveButton");

		addButton.Pressed += OnAddPressed;
		removeButton.Pressed += OnRemovePressed;
		_itemList.ItemSelected += OnItemListItemSelected;
	}

	public void SetTerrain(HTerrain terrain)
	{
		if (_terrain == terrain)
			return;
		_terrain = terrain;
		UpdateList();
	}

	public void SetUndoRedo(EditorUndoRedoManager ur)
	{
		_undoRedoManager = ur;
	}

	public void SetImageCache(HTImageFileCache imageCache)
	{
		_imageCache = imageCache;
	}

	public void SetLayerIndex(int i)
	{
		_itemList.Select(i, true);
	}

	private void UpdateList()
	{
		_itemList.Clear();

		if (_terrain == null)
			return;

		var layerNodes = _terrain.GetDetailLayers();
		var layerNodesByIndex = new Dictionary<int, List<string>>();
		foreach (var layer in layerNodes)
		{
			if (!layerNodesByIndex.ContainsKey(layer.LayerIndex))
				layerNodesByIndex[layer.LayerIndex] = new List<string>();
			layerNodesByIndex[layer.LayerIndex].Add(layer.Name);
		}

		var data = _terrain.GetData();
		if (data != null)
		{
			var layerCount = data.GetMapCount(HTerrainData.ChannelDetail);
			var placeholderIcon = HTEditorUtil.LoadTexture(PlaceholderIconTexture, _logger);

			for (int i = 0; i < layerCount; i++)
			{
				_itemList.AddItem($"Map {i}", placeholderIcon);

				if (layerNodesByIndex.ContainsKey(i))
				{
					var names = string.Join(", ", layerNodesByIndex[i]);
					_itemList.SetItemTooltip(i, "Used by " + names);
					_itemList.SetItemCustomBgColor(i, new Color(0, 0, 0, 0));
				}
				else
				{
					_itemList.SetItemCustomBgColor(i, new Color(1.0f, 0.2f, 0.2f, 0.3f));
					_itemList.SetItemTooltip(i, "This map isn't used by any layer. Add a HTerrainDetailLayer node as child of the terrain.");
				}
			}
		}
	}

	private void OnAddPressed()
	{
		AddLayer();
	}

	private void OnRemovePressed()
	{
		var selected = _itemList.GetSelectedItems();
		if (selected.Length == 0)
			return;
		_dialogTarget = _itemList.GetSelectedItems()[0];
		_confirmationDialog.Title = $"Removing detail map {_dialogTarget}";
		_confirmationDialog.PopupCentered();
	}

	private void OnConfirmationDialogConfirmed()
	{
		RemoveLayer(_dialogTarget);
	}

	private void AddLayer()
	{
		if (_terrain == null || _terrain.GetData() == null || _undoRedoManager == null)
			return;

		var terrainData = _terrain.GetData();

		var node = new HTerrainDetailLayer();
		var detailLayerIcon = HTEditorUtil.LoadTexture(DetailLayerIconTexture, _logger);
		node.SetMeta("_editor_icon", detailLayerIcon);
		node.Name = "HTerrainDetailLayer";
		var mapIndex = terrainData.EditAddMap(HTerrainData.ChannelDetail);
		var mapImage = terrainData.GetImage(HTerrainData.ChannelDetail, mapIndex);
		var mapImageCacheId = _imageCache.SaveImage(mapImage);
		node.LayerIndex = mapIndex;

		var undoRedo = _undoRedoManager.GetHistoryUndoRedo(
			_undoRedoManager.GetObjectHistoryId(_terrain));

		undoRedo.CreateAction($"Add Detail Layer {mapIndex}");

		undoRedo.AddDoMethod(
			new Callable(terrainData, "_edit_insert_map_from_image_cache"),
			HTerrainData.ChannelDetail, mapIndex, _imageCache, mapImageCacheId);
		undoRedo.AddDoMethod(new Callable(_terrain, "add_child"), node, true);
		undoRedo.AddDoProperty(node, "owner", GetTree().EditedSceneRoot);
		undoRedo.AddDoMethod(new Callable(this, nameof(UpdateList)));
		undoRedo.AddDoReference(node);

		undoRedo.AddUndoMethod(new Callable(_terrain, "remove_child"), node);
		undoRedo.AddUndoMethod(
			new Callable(terrainData, "_edit_remove_map"),
			HTerrainData.ChannelDetail, mapIndex);
		undoRedo.AddUndoMethod(new Callable(this, nameof(UpdateList)));

		terrainData.EditSetDisableApplyUndo(true);
		undoRedo.CommitAction();
		terrainData.EditSetDisableApplyUndo(false);

		EmitSignal(SignalName.DetailListChanged);

		int index = node.LayerIndex;
		_itemList.Select(index);
		// Select() doesn't trigger the signal
		EmitSignal(SignalName.DetailSelected, index);
	}

	private void RemoveLayer(int mapIndex)
	{
		var terrainData = _terrain.GetData();

		var image = terrainData.GetImage(HTerrainData.ChannelDetail, mapIndex);
		var imageId = _imageCache.SaveImage(image);
		var nodes = _terrain.GetDetailLayers();
		var usingNodes = new System.Collections.Generic.List<HTerrainDetailLayer>();
		foreach (var node in nodes)
		{
			if (node.LayerIndex == mapIndex)
				usingNodes.Add(node);
		}

		var undoRedo = _undoRedoManager.GetHistoryUndoRedo(
			_undoRedoManager.GetObjectHistoryId(_terrain));

		undoRedo.CreateAction($"Remove Detail Layer {mapIndex}");

		undoRedo.AddDoMethod(
			new Callable(terrainData, "_edit_remove_map"),
			HTerrainData.ChannelDetail, mapIndex);
		foreach (var node in usingNodes)
		{
			undoRedo.AddDoMethod(new Callable(_terrain, "remove_child"), node);
		}
		undoRedo.AddDoMethod(new Callable(this, nameof(UpdateList)));

		undoRedo.AddUndoMethod(
			new Callable(terrainData, "_edit_insert_map_from_image_cache"),
			HTerrainData.ChannelDetail, mapIndex, _imageCache, imageId);
		foreach (var node in usingNodes)
		{
			undoRedo.AddUndoMethod(new Callable(_terrain, "add_child"), node);
			undoRedo.AddUndoProperty(node, "owner", GetTree().EditedSceneRoot);
			undoRedo.AddUndoReference(node);
		}
		undoRedo.AddUndoMethod(new Callable(this, nameof(UpdateList)));

		undoRedo.CommitAction();

		EmitSignal(SignalName.DetailListChanged);
	}

	private void OnItemListItemSelected(long index)
	{
		EmitSignal(SignalName.DetailSelected, (int)index);
	}
}
