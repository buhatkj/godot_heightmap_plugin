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

    private HTLoggerBase _logger;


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

        _logger = HTLogger.GetFor(this);

        GetOkButton().Hide();

        for (int id = 0; id < HTerrainTextureSet.ModeCount; id++)
        {
            string modeName = HTerrainTextureSet.GetImportModeName(id);
            _modeSelector.AddItem(modeName, id);
        }

        _slotsList.ItemSelected += _OnSlotsList_ItemSelected;
        _loadAlbedoButton.Pressed += _OnLoadAlbedo_Pressed;
        _loadNormalButton.Pressed += _OnLoadNormal_Pressed;
        _clearAlbedoButton.Pressed += _OnClearAlbedo_Pressed;
        _clearNormalButton.Pressed += _OnClearNormal_Pressed;
        _addSlotButton.Pressed += _OnAddSlot_Pressed;
        _removeSlotButton.Pressed += _OnRemoveSlot_Pressed;
        _modeSelector.ItemSelected += _OnModeSelector_ItemSelected;
    }

    public void SetupDialogs(Node parent)
    {
        _loadTextureDialog = HTEditorUtil.CreateOpenTextureDialog();
        if (_loadTextureDialog is FileDialog fd)
        {
            fd.FileSelected += _OnLoadTextureDialog_FileSelected;
        }
        AddChild(_loadTextureDialog);

        _loadTextureArrayDialog = HTEditorUtil.CreateOpenTextureArrayDialog();
        if (_loadTextureArrayDialog is FileDialog fd2)
        {
            fd2.FileSelected += _OnLoadTextureArrayDialog_FileSelected;
        }
        AddChild(_loadTextureArrayDialog);

        _modeConfirmationDialog = new ConfirmationDialog();
        _modeConfirmationDialog.Confirmed += _OnModeConfirmationDialog_Confirmed;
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
            _ClearPreviews();
        }

        int maxSlots = HTerrainTextureSet.GetMaxSlotsForMode(_textureSet.GetMode());
        _addSlotButton.Disabled = slotsCount >= maxSlots;
        _removeSlotButton.Disabled = slotsCount == 0;

        var buttons = new[]
        {
            _loadAlbedoButton,
            _loadNormalButton,
            _clearAlbedoButton,
            _clearNormalButton
        };

        if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            _addSlotButton.Visible = true;
            _removeSlotButton.Visible = true;
            _loadAlbedoButton.Text = "Load...";
            _loadNormalButton.Text = "Load...";

            foreach (var b in buttons)
            {
                b.Disabled = slotsCount == 0;
            }
        }
        else
        {
            _addSlotButton.Visible = false;
            _removeSlotButton.Visible = false;
            _loadAlbedoButton.Text = "Load Array...";
            _loadNormalButton.Text = "Load Array...";

            foreach (var b in buttons)
            {
                b.Disabled = false;
            }
        }
    }

    private static void _SetSelectedId(OptionButton ob, int id)
    {
        for (int i = 0; i < ob.GetItemCount(); i++)
        {
            if (ob.GetItemId(i) == id)
            {
                ob.Selected = i;
                break;
            }
        }
    }

    public void SelectSlot(int slotIndex)
    {
        int count = _textureSet.GetSlotsCount();
        if (count > 0)
        {
            if (slotIndex >= count)
            {
                slotIndex = count - 1;
            }
            _SelectSlot(slotIndex);
        }
    }

    private void _ClearPreviews()
    {
        var emptyTexture = GD.Load<ImageTexture>(EmptyTexturePath);
        if (emptyTexture == null)
        {
            _logger.Error($"Failed to load empty texture {EmptyTexturePath}");
        }

        _albedoPreview.Texture = emptyTexture;
        _bumpPreview.Texture = emptyTexture;
        _normalPreview.Texture = emptyTexture;
        _roughnessPreview.Texture = emptyTexture;

        _albedoPreview.TooltipText = _GetResourcePathOrEmpty(null);
        _bumpPreview.TooltipText = _GetResourcePathOrEmpty(null);
        _normalPreview.TooltipText = _GetResourcePathOrEmpty(null);
        _roughnessPreview.TooltipText = _GetResourcePathOrEmpty(null);
    }

    private void _SelectSlot(int slotIndex)
    {
        System.Diagnostics.Debug.Assert(slotIndex >= 0);
        System.Diagnostics.Debug.Assert(slotIndex < _textureSet.GetSlotsCount());

        var emptyTexture = GD.Load<ImageTexture>(EmptyTexturePath);
        if (emptyTexture == null)
        {
            _logger.Error($"Failed to load empty texture {EmptyTexturePath}");
        }

        if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            var albedoTex = _textureSet.GetTexture(slotIndex, HTerrainTextureSet.TypeAlbedoBump);
            var normalTex = _textureSet.GetTexture(slotIndex, HTerrainTextureSet.TypeNormalRoughness);

            _albedoPreview.Texture = albedoTex != null ? albedoTex : emptyTexture;
            _bumpPreview.Texture = albedoTex != null ? albedoTex : emptyTexture;
            _normalPreview.Texture = normalTex != null ? normalTex : emptyTexture;
            _roughnessPreview.Texture = normalTex != null ? normalTex : emptyTexture;

            _albedoPreview.TooltipText = _GetResourcePathOrEmpty(albedoTex);
            _bumpPreview.TooltipText = _GetResourcePathOrEmpty(albedoTex);
            _normalPreview.TooltipText = _GetResourcePathOrEmpty(normalTex);
            _roughnessPreview.TooltipText = _GetResourcePathOrEmpty(normalTex);

            _albedoPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_color.gdshader");
            _bumpPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_alpha.gdshader");
            _normalPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_color.gdshader");
            _roughnessPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_alpha.gdshader");

            _albedoPreview.Material.SetShaderParameter("u_texture_array", null);
            _bumpPreview.Material.SetShaderParameter("u_texture_array", null);
            _normalPreview.Material.SetShaderParameter("u_texture_array", null);
            _roughnessPreview.Material.SetShaderParameter("u_texture_array", null);
        }
        else
        {
            var albedoTex = _textureSet.GetTextureArray(HTerrainTextureSet.TypeAlbedoBump);
            var normalTex = _textureSet.GetTextureArray(HTerrainTextureSet.TypeNormalRoughness);

            _albedoPreview.Texture = emptyTexture;
            _bumpPreview.Texture = emptyTexture;
            _normalPreview.Texture = emptyTexture;
            _roughnessPreview.Texture = emptyTexture;

            _albedoPreview.TooltipText = _GetResourcePathOrEmpty(albedoTex);
            _bumpPreview.TooltipText = _GetResourcePathOrEmpty(albedoTex);
            _normalPreview.TooltipText = _GetResourcePathOrEmpty(normalTex);
            _roughnessPreview.TooltipText = _GetResourcePathOrEmpty(normalTex);

            _albedoPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_color_slice.gdshader");
            _bumpPreview.Material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_alpha_slice.gdshader");
            _normalPreview.Material.Shader = normalTex != null
                ? GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_color_slice.gdshader")
                : GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_color.gdshader");
            _roughnessPreview.Material.Shader = normalTex != null
                ? GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_alpha_slice.gdshader")
                : GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_alpha.gdshader");

            _albedoPreview.Material.SetShaderParameter("u_texture_array", albedoTex);
            _bumpPreview.Material.SetShaderParameter("u_texture_array", albedoTex);
            _normalPreview.Material.SetShaderParameter("u_texture_array", normalTex);
            _roughnessPreview.Material.SetShaderParameter("u_texture_array", normalTex);
        }

        _albedoPreview.Material.SetShaderParameter("u_index", slotIndex);
        _bumpPreview.Material.SetShaderParameter("u_index", slotIndex);
        _normalPreview.Material.SetShaderParameter("u_index", slotIndex);
        _roughnessPreview.Material.SetShaderParameter("u_index", slotIndex);

        _slotsList.Select(slotIndex);
    }

    private static string _GetResourcePathOrEmpty(Resource res)
    {
        if (res != null)
        {
            return res.ResourcePath;
        }
        return "<empty>";
    }

    private void _OnAddSlot_Pressed()
    {
        System.Diagnostics.Debug.Assert(_textureSet.GetMode() == HTerrainTextureSet.ModeTextures);
        int slotIndex = _textureSet.GetSlotsCount();
        var ur = _GetUndoRedoForTextureSet();
        ur.CreateAction("HTerrainTextureSet: add slot");
        ur.AddDoMethod(Callable.From(() => _textureSet.InsertSlot(-1)));
        ur.AddUndoMethod(Callable.From(() => _textureSet.RemoveSlot(slotIndex)));
        ur.CommitAction();
    }

    private void _OnRemoveSlot_Pressed()
    {
        System.Diagnostics.Debug.Assert(_textureSet.GetMode() == HTerrainTextureSet.ModeTextures);

        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];
        var textures = new List<ImageTexture>();
        for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
        {
            textures.Add(_textureSet.GetTexture(slotIndex, type));
        }

        var ur = _GetUndoRedoForTextureSet();

        ur.CreateAction("HTerrainTextureSet: remove slot");

        ur.AddDoMethod(Callable.From(() => _textureSet.RemoveSlot(slotIndex)));

        ur.AddUndoMethod(Callable.From(() => _textureSet.InsertSlot(slotIndex)));
        for (int type = 0; type < textures.Count; type++)
        {
            var texture = textures[type];
            if (texture == null)
            {
                ur.AddUndoMethod(Callable.From(() => _textureSet.SetTextureNull(slotIndex, type)));
            }
            else
            {
                ur.AddUndoMethod(Callable.From(() => _textureSet.SetTexture(slotIndex, type, texture)));
            }
        }

        ur.CommitAction();
    }

    private void _OnSlotsList_ItemSelected(long index)
    {
        _SelectSlot((int)index);
    }

    private void _OpenLoadTextureDialog(int type)
    {
        _loadTextureType = type;
        if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            _loadTextureDialog.PopupCenteredRatio();
        }
        else
        {
            _loadTextureArrayDialog.PopupCenteredRatio();
        }
    }

    private void _OnLoadAlbedo_Pressed()
    {
        _OpenLoadTextureDialog(HTerrainTextureSet.TypeAlbedoBump);
    }

    private void _OnLoadNormal_Pressed()
    {
        _OpenLoadTextureDialog(HTerrainTextureSet.TypeNormalRoughness);
    }

    private void _SetTextureAction(int slotIndex, ImageTexture texture, int type)
    {
        var prevTexture = _textureSet.GetTexture(slotIndex, type);

        var ur = _GetUndoRedoForTextureSet();

        ur.CreateAction("HTerrainTextureSet: load texture");

        if (texture == null)
        {
            ur.AddDoMethod(Callable.From(() => _textureSet.SetTextureNull(slotIndex, type)));
        }
        else
        {
            ur.AddDoMethod(Callable.From(() => _textureSet.SetTexture(slotIndex, type, texture)));
        }
        ur.AddDoMethod(Callable.From(() => _SelectSlot(slotIndex)));

        if (prevTexture == null)
        {
            ur.AddUndoMethod(Callable.From(() => _textureSet.SetTextureNull(slotIndex, type)));
        }
        else
        {
            ur.AddUndoMethod(Callable.From(() => _textureSet.SetTexture(slotIndex, type, prevTexture)));
        }
        ur.AddUndoMethod(Callable.From(() => _SelectSlot(slotIndex)));

        ur.CommitAction();
    }

    private void _SetTextureArrayAction(int slotIndex, TextureLayered textureArray, int type)
    {
        var prevTextureArray = _textureSet.GetTextureArray(type);

        var ur = _GetUndoRedoForTextureSet();

        ur.CreateAction("HTerrainTextureSet: load texture array");

        if (textureArray == null)
        {
            ur.AddDoMethod(Callable.From(() => _textureSet.SetTextureArrayNull(type)));
        }
        else
        {
            ur.AddDoMethod(Callable.From(() => _textureSet.SetTextureArray(type, textureArray)));
            ur.AddDoMethod(Callable.From(() => _SelectSlot(slotIndex)));
        }

        if (prevTextureArray == null)
        {
            ur.AddUndoMethod(Callable.From(() => _textureSet.SetTextureArrayNull(type)));
        }
        else
        {
            ur.AddUndoMethod(Callable.From(() => _textureSet.SetTextureArray(type, prevTextureArray)));
            ur.AddUndoMethod(Callable.From(() => _SelectSlot(slotIndex)));
        }

        ur.CommitAction();
    }

    private void _OnLoadTextureDialog_FileSelected(string fpath)
    {
        System.Diagnostics.Debug.Assert(_textureSet.GetMode() == HTerrainTextureSet.ModeTextures);
        var texture = GD.Load<ImageTexture>(fpath);
        System.Diagnostics.Debug.Assert(texture != null);
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count > 0)
        {
            int slotIndex = selectedItems[0];
            _SetTextureAction(slotIndex, texture, _loadTextureType);
        }
    }

    private void _OnLoadTextureArrayDialog_FileSelected(string fpath)
    {
        System.Diagnostics.Debug.Assert(_textureSet.GetMode() == HTerrainTextureSet.ModeTextureArrays);
        var textureArray = GD.Load<TextureLayered>(fpath);
        System.Diagnostics.Debug.Assert(textureArray != null);
        int slotIndex = 0;
        _SetTextureArrayAction(slotIndex, textureArray, _loadTextureType);
    }

    private void _OnClearAlbedo_Pressed()
    {
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];
        if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            _SetTextureAction(slotIndex, null, HTerrainTextureSet.TypeAlbedoBump);
        }
        else
        {
            _SetTextureArrayAction(slotIndex, null, HTerrainTextureSet.TypeAlbedoBump);
        }
    }

    private void _OnClearNormal_Pressed()
    {
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];
        if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            _SetTextureAction(slotIndex, null, HTerrainTextureSet.TypeNormalRoughness);
        }
        else
        {
            _SetTextureArrayAction(slotIndex, null, HTerrainTextureSet.TypeNormalRoughness);
        }
    }

    private void _OnModeSelector_ItemSelected(long index)
    {
        int id = _modeSelector.GetItemId((int)index);
        if (id == _textureSet.GetMode())
        {
            return;
        }

        _SetSelectedId(_modeSelector, _textureSet.GetMode());

        if (!_textureSet.HasAnyTextures())
        {
            _SwitchModeAction();
        }
        else
        {
            if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
            {
                _modeConfirmationDialog.Title = "Switch to TextureArrays";
                _modeConfirmationDialog.DialogText =
                    "This will unload all textures currently setup. Do you want to continue?";
                _modeConfirmationDialog.PopupCentered();
            }
            else
            {
                _modeConfirmationDialog.Title = "Switch to Textures";
                _modeConfirmationDialog.DialogText =
                    "This will unload all textures currently setup. Do you want to continue?";
                _modeConfirmationDialog.PopupCentered();
            }
        }
    }

    private void _OnModeConfirmationDialog_Confirmed()
    {
        _SwitchModeAction();
    }

    private void _SwitchModeAction()
    {
        int mode = _textureSet.GetMode();
        var ur = _GetUndoRedoForTextureSet();

        if (mode == HTerrainTextureSet.ModeTextures)
        {
            ur.CreateAction("HTerrainTextureSet: switch to TextureArrays");
            ur.AddDoMethod(Callable.From(() => _textureSet.SetMode(HTerrainTextureSet.ModeTextureArrays)));
            BackupForUndo(_textureSet, ur);
        }
        else
        {
            ur.CreateAction("HTerrainTextureSet: switch to Textures");
            ur.AddDoMethod(Callable.From(() => _textureSet.SetMode(HTerrainTextureSet.ModeTextures)));
            BackupForUndo(_textureSet, ur);
        }

        ur.CommitAction();
    }

    public static void BackupForUndo(HTerrainTextureSet textureSet, UndoRedo ur)
    {
        int mode = textureSet.GetMode();

        ur.AddUndoMethod(Callable.From(() => textureSet.Clear()));
        ur.AddUndoMethod(Callable.From(() => textureSet.SetMode(mode)));

        if (mode == HTerrainTextureSet.ModeTextures)
        {
            int slotCount = textureSet.GetSlotsCount();
            var typeTextures = new List<List<ImageTexture>>();
            for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
            {
                var textures = new List<ImageTexture>();
                for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
                {
                    textures.Add(textureSet.GetTexture(slotIndex, type));
                }
                typeTextures.Add(textures);
            }

            for (int type = 0; type < typeTextures.Count; type++)
            {
                var textures = typeTextures[type];
                for (int slotIndex = 0; slotIndex < textures.Count; slotIndex++)
                {
                    ur.AddUndoMethod(Callable.From(() => textureSet.InsertSlot(slotIndex)));
                    var texture = textures[slotIndex];
                    if (texture == null)
                    {
                        ur.AddUndoMethod(Callable.From(() => textureSet.SetTextureNull(slotIndex, type)));
                    }
                    else
                    {
                        ur.AddUndoMethod(Callable.From(() => textureSet.SetTexture(slotIndex, type, texture)));
                    }
                }
            }
        }
        else
        {
            var typeTextures = new List<TextureLayered>();
            for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
            {
                typeTextures.Add(textureSet.GetTextureArray(type));
            }

            for (int type = 0; type < typeTextures.Count; type++)
            {
                var textureArray = typeTextures[type];
                if (textureArray == null)
                {
                    ur.AddUndoMethod(Callable.From(() => textureSet.SetTextureArrayNull(type)));
                }
                else
                {
                    ur.AddUndoMethod(Callable.From(() => textureSet.SetTextureArray(type, textureArray)));
                }
            }
        }
    }

    private UndoRedo _GetUndoRedoForTextureSet()
    {
        return _undoRedoManager.GetHistoryUndoRedo(
            _undoRedoManager.GetObjectHistoryId(_textureSet));
    }
}
