using Godot;

[Tool]
public partial class HTTextureEditor : Control
{
	private const string EmptyIconTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	[Signal]
	public delegate void TextureSelectedEventHandler(int index);

	[Signal]
	public delegate void EditPressedEventHandler(int index);

	[Signal]
	public delegate void ImportPressedEventHandler();

	private HTTextureList _texturesList;
	private HBoxContainer _buttonsContainer;
	private HTerrain _terrain;
	private HTerrainTextureSet _textureSet;
	private bool _textureListNeedUpdate = false;
	private ImageTexture _emptyIcon;
	private HTLoggerBase _logger;

	public override void _Ready()
	{
		_logger = HTLogger.GetFor(this);
		_texturesList = GetNode<HTTextureList>("TextureList");
		_buttonsContainer = GetNode<HBoxContainer>("HBoxContainer");

		_emptyIcon = GD.Load<ImageTexture>(EmptyIconTexturePath);
		if (_emptyIcon == null)
		{
			_logger.Error($"Failed to load empty icon {EmptyIconTexturePath}");
		}

		// Default amount, will be updated when a terrain is assigned
		_texturesList.Clear();
		for (int i = 0; i < 4; i++)
		{
			_texturesList.AddItem($"{i}", _emptyIcon);
		}
	}

	public void SetTerrain(HTerrain terrain)
	{
		_terrain = terrain;
	}

	private static int _GetSlotCount(HTerrain terrain)
	{
		var textureSet = terrain.GetTextureSet();
		if (textureSet == null)
		{
			return 0;
		}
		return textureSet.GetSlotsCount();
	}

	public override void _Process(double _unusedDelta)
	{
		HTerrainTextureSet textureSet = null;
		if (_terrain != null)
		{
			textureSet = _terrain.GetTextureSet();
		}

		if (_textureSet != textureSet)
		{
			if (_textureSet != null)
			{
				_textureSet.Changed -= _OnTextureSetChanged;
			}

			_textureSet = textureSet;

			if (_textureSet != null)
			{
				_textureSet.Changed += _OnTextureSetChanged;
			}

			_UpdateTextureList();
		}

		if (_textureListNeedUpdate)
		{
			_UpdateTextureList();
			_textureListNeedUpdate = false;
		}
	}

	private void _OnTextureSetChanged()
	{
		_textureListNeedUpdate = true;
	}

	private void _UpdateTextureList()
	{
		_texturesList.Clear();

		if (_terrain == null)
		{
			_SetButtonsActive(false);
			return;
		}
		var textureSet = _terrain.GetTextureSet();
		if (textureSet == null)
		{
			_SetButtonsActive(false);
			return;
		}
		_SetButtonsActive(true);

		int slotsCount = textureSet.GetSlotsCount();

		int mode = textureSet.GetMode();
		if (mode == HTerrainTextureSet.ModeTextures)
		{
			for (int slotIndex = 0; slotIndex < slotsCount; slotIndex++)
			{
				var texture = textureSet.GetTexture(slotIndex, HTerrainTextureSet.TypeAlbedoBump);
				var hint = _GetSlotHintName(slotIndex, _terrain.GetShaderType());
				if (texture == null)
				{
					texture = _emptyIcon;
				}
				_texturesList.AddItem(hint, texture);
			}
		}
		else if (mode == HTerrainTextureSet.ModeTextureArrays)
		{
			var textureArray = textureSet.GetTextureArray(HTerrainTextureSet.TypeAlbedoBump);
			for (int slotIndex = 0; slotIndex < slotsCount; slotIndex++)
			{
				var hint = _GetSlotHintName(slotIndex, _terrain.GetShaderType());
				_texturesList.AddItem(hint, textureArray, slotIndex);
			}
		}
	}

	private void _SetButtonsActive(bool active)
	{
		for (int i = 0; i < _buttonsContainer.GetChildCount(); i++)
		{
			var child = _buttonsContainer.GetChild(i);
			if (child is Button btn)
			{
				btn.Disabled = !active;
			}
		}
	}

	private static string _GetSlotHintName(int i, string shaderType)
	{
		if (i == 3 && (shaderType == HTerrain.ShaderClassic4 || shaderType == HTerrain.ShaderClassic4Lite))
		{
			return "cliff";
		}
		return $"{i}";
	}

	private void _OnTextureListItemSelected(int index)
	{
		EmitSignal(SignalName.TextureSelected, index);
	}

	private void _OnTextureListItemActivated(int index)
	{
		EmitSignal(SignalName.EditPressed, index);
	}

	private void _OnEditButtonPressed()
	{
		int selectedSlot = _texturesList.GetSelectedItem();
		if (selectedSlot == -1)
		{
			selectedSlot = 0;
		}
		EmitSignal(SignalName.EditPressed, selectedSlot);
	}

	private void _OnImportButtonPressed()
	{
		EmitSignal(SignalName.ImportPressed);
	}
}