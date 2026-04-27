using Godot;
using System;
using System.Collections.Generic;


[Tool]
public partial class HTTextureSetEditor : AcceptDialog
{
	private const string EmptyTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	[Signal]
	public delegate void ImportSelectedEventHandler();

	private ItemList _slotsList;
	private TextureRect _albedoPreview;
	private TextureRect _bumpPreview;
	private TextureRect _normalPreview;
	private TextureRect _roughnessPreview;
	private Button _loadAlbedoButton;
	private Button _loadNormalButton;
	private Button _clearAlbedoButton;
	private Button _clearNormalButton;
	private OptionButton _modeSelector;
	private Button _addSlotButton;
	private Button _removeSlotButton;

	private HTerrainTextureSet _textureSet;
	private EditorUndoRedoManager _undoRedoManager;
	private ConfirmationDialog _modeConfirmationDialog;
	private ConfirmationDialog _deleteSlotConfirmationDialog;
	private ConfirmationDialog _loadTextureDialog;
	private ConfirmationDialog _loadTextureArrayDialog;
	private int _loadTextureType = -1;

	public override void _Notification(int what)
	{
		if (what == NotificationExitTree)
		{
			if (_loadTextureDialog != null)
				_loadTextureDialog.QueueFree();
			if (_loadTextureArrayDialog != null)
				_loadTextureArrayDialog.QueueFree();
		}

		if (what == NotificationVisibilityChanged)
		{
			if (!Visible)
			{
				SetTextureSet(null);
			}
		}
	}

	public override void _Ready()
	{
		_slotsList = GetNode<ItemList>("VB/HS/VB/SlotsList");
		_albedoPreview = GetNode<TextureRect>("VB/HS/VB2/GC/AlbedoPreview");
		_bumpPreview = GetNode<TextureRect>("VB/HS/VB2/GC/BumpPreview");
		_normalPreview = GetNode<TextureRect>("VB/HS/VB2/GC/NormalPreview");
		_roughnessPreview = GetNode<TextureRect>("VB/HS/VB2/GC/RoughnessPreview");
		_loadAlbedoButton = GetNode<Button>("VB/HS/VB2/GC/LoadAlbedo");
		_loadNormalButton = GetNode<Button>("VB/HS/VB2/GC/LoadNormal");
		_clearAlbedoButton = GetNode<Button>("VB/HS/VB2/GC/ClearAlbedo");
		_clearNormalButton = GetNode<Button>("VB/HS/VB2/GC/ClearNormal");
		_modeSelector = GetNode<OptionButton>("VB/HS/VB2/GC2/ModeSelector");
		_addSlotButton = GetNode<Button>("VB/HS/VB/HB/AddSlot");
		_removeSlotButton = GetNode<Button>("VB/HS/VB/HB/RemoveSlot");

		GetOkButton().Hide();

		for (int id = 0; id < HTerrainTextureSet.ModeCount; id++)
		{
			string modeName = HTerrainTextureSet.GetImportModeName(id);
			_modeSelector.AddItem(modeName, id);
		}
	}

	public void SetupDialogs(Node parent)
	{
		// File dialogs would be created here
		// For now, basic stubs
		_modeConfirmationDialog = new ConfirmationDialog();
		AddChild(_modeConfirmationDialog);
	}

	public void SetUndoRedo(EditorUndoRedoManager ur)
	{
		_undoRedoManager = ur;
	}

	public void SetTextureSet(HTerrainTextureSet textureSet)
	{
		if (_textureSet == textureSet)
		{
			return;
		}

		if (_textureSet != null)
		{
			_textureSet.Changed -= _OnTextureSetChanged;
		}

		_textureSet = textureSet;

		if (_textureSet != null)
		{
			_textureSet.Changed += _OnTextureSetChanged;
			_UpdateUiFromData();
		}
	}

	private void _OnTextureSetChanged()
	{
		_UpdateUiFromData();
	}

	private void _UpdateUiFromData()
	{
		var prevSelectedItems = _slotsList.GetSelectedItems();

		_slotsList.Clear();

		int slotsCount = _textureSet.GetSlotsCount();
		for (int slotIndex = 0; slotIndex < slotsCount; slotIndex++)
		{
			_slotsList.AddItem($"Texture {slotIndex}");
		}

		_SetSelectedId(_modeSelector, _textureSet.GetMode());

		if (_slotsList.GetItemCount() > 0)
		{
			if (prevSelectedItems.Count > 0)
			{
				int i = prevSelectedItems[0];
				if (i >= _slotsList.GetItemCount())
				{
					i = _slotsList.GetItemCount() - 1;
				}
				_SelectSlot(i);
			}
			else
			{
				_SelectSlot(0);
			}
		}
		else
		{