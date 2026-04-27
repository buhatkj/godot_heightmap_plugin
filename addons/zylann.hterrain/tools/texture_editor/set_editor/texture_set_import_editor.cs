using Godot;
using System;
using System.Collections.Generic;


[Tool]
public partial class HTTextureSetImportEditor : AcceptDialog
{
	private const bool WriteImportFiles = true;

	[Signal]
	public delegate void ImportFinishedEventHandler();

	private class TextureSetImportEditorSlot
	{
		public string[] TexturePaths { get; set; }
		public bool FlipNormalmapY { get; set; }

		public TextureSetImportEditorSlot()
		{
			TexturePaths = new string[HTerrainTextureSet.SrcTypeCount];
			for (int i = 0; i < TexturePaths.Length; i++)
			{
				TexturePaths[i] = "";
			}
		}
	}

	private ItemList _slotsList;
	private OptionButton _importModeSelector;
	private OptionButton _compressionSelector;
	private SpinBox _resolutionSpinbox;
	private CheckBox _mipmapsCheckbox;
	private Button _addSlotButton;
	private Button _removeSlotButton;
	private LineEdit _importDirectoryLineEdit;
	private CheckBox _normalmapFlipCheckbox;

	private HTSourceFileItemEditor[] _textureEditors;
	private HTerrainTextureSet _textureSet;
	private EditorUndoRedoManager _undoRedoManager;
	private List<TextureSetImportEditorSlot> _slotsData = new();
	private Dictionary<string, Variant> _importSettings = new()
	{
		{ "mipmaps", true },
		{ "compression", 2 }, // COMPRESS_VRAM
		{ "resolution", 512 }
	};
	private int _importMode = HTerrainTextureSet.ModeTextures;

	public override void _Notification(int what)
	{
		if (what == NotificationExitTree)
		{
			// Cleanup
		}
	}

	public override void _Ready()
	{
		GetOkButton().Hide();

		_slotsList = GetNode<ItemList>("Import/HS/VB/SlotsList");
		_importModeSelector = GetNode<OptionButton>("Import/GC/ImportModeSelector");
		_compressionSelector = GetNode<OptionButton>("Import/GC/CompressionSelector");
		_resolutionSpinbox = GetNode<SpinBox>("Import/GC/ResolutionSpinBox");
		_mipmapsCheckbox = GetNode<CheckBox>("Import/GC/MipmapsCheckbox");
		_addSlotButton = GetNode<Button>("Import/HS/VB/HB/AddSlotButton");
		_removeSlotButton = GetNode<Button>("Import/HS/VB/HB/RemoveSlotButton");
		_importDirectoryLineEdit = GetNode<LineEdit>("Import/HB2/ImportDirectoryLineEdit");
		_normalmapFlipCheckbox = GetNode<CheckBox>("Import/HS/VB2/HB/Normal/NormalMapFlipY");

		// Initialize texture editors array
		_textureEditors = new[]
		{
			GetNode<HTSourceFileItemEditor>("Import/HS/VB2/HB/Albedo"),
			GetNode<HTSourceFileItemEditor>("Import/HS/VB2/HB/Bump"),
			GetNode<HTSourceFileItemEditor>("Import/HS/VB2/HB/Normal"),
			GetNode<HTSourceFileItemEditor>("Import/HS/VB2/HB/Roughness")
		};

		for (int srcType = 0; srcType < _textureEditors.Length; srcType++)
		{
			var ed = _textureEditors[srcType];
			string typename = HTerrainTextureSet.GetSourceTextureTypeName(srcType);
			ed.SetLabel(typename.Capitalize());
		}

		for (int importMode = 0; importMode < HTerrainTextureSet.ModeCount; importMode++)
		{
			string n = HTerrainTextureSet.GetImportModeName(importMode);
			_importModeSelector.AddItem(n, importMode);
		}

		// Default data
		_slotsData.Clear();
		for (int i = 0; i < 4; i++)
		{
			_slotsData.Add(new TextureSetImportEditorSlot());
		}
	}

	public void SetupDialogs(Node parent)
	{
		// File dialogs would be initialized here
	}

	public void SetUndoRedo(EditorUndoRedoManager ur)
	{
		_undoRedoManager = ur;
	}

	public void SetEditorFileSystem(EditorFileSystem efs)
	{
		// Store for later use in import process
	}

	public void SetTextureSet(HTerrainTextureSet textureSet)
	{
		if (_textureSet == textureSet)
		{
			return;
		}
		_textureSet = textureSet;

		_slotsData.Clear();

		// Initialize slots from texture set
		if (_textureSet != null && _textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
		{
			int slotsCount = _textureSet.GetSlotsCount();
			for (int slotIndex = 0; slotIndex < slotsCount; slotIndex++)
			{
				var slot = new TextureSetImportEditorSlot();
				_slotsData.Add(slot);
			}
		}

		if (_textureSet != null && _textureSet.ResourcePath != "")
		{
			string dir = _textureSet.ResourcePath.GetBaseDir();
			_importDirectoryLineEdit.Text = dir;
		}

		_UpdateUiFromData();
	}

	private void _UpdateUiFromData()
	{
		var prevSelectedItems = _slotsList.GetSelectedItems();

		_slotsList.Clear();

		for (int slotIndex = 0; slotIndex < _slotsData.Count; slotIndex++)
		{
			_slotsList.AddItem($"Texture {slotIndex}");
		}

		_resolutionSpinbox.Value = _importSettings.TryGetValue("resolution", out var res) ? (int)res : 512;
		_mipmapsCheckbox.ButtonPressed = _importSettings.TryGetValue("mipmaps", out var mm) && (bool)mm;

		bool hasSlots = _slotsList.GetItemCount() > 0;

		foreach (var ed in _textureEditors)
		{
			ed.SetEnabled(hasSlots);
		}
		_normalmapFlipCheckbox.Disabled = !hasSlots;

		if (hasSlots)
		{
			if (prevSelectedItems.Count > 0)
			{
				int i = prevSelectedItems[0];
				if (i >= _slotsList.GetItemCount())
				{
					i = _slotsList.Get