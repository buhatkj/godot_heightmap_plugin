using Godot;
using System;
using System.Collections.Generic;
using Godot.Collections;


[Tool]
public partial class HTTextureSetImportEditor : AcceptDialog
{
    private const bool WriteImportFiles = true;
    private const int CompressRaw = 0;
    private const int CompressLossless = 1;
    private const int CompressLossy = 2;
    private const int CompressVram = 3;
    private const int CompressCount = 4;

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

    private class PackedImageInfo
    {
        public string Path { get; set; }
        public int SlotIndex { get; set; }
        public int Type { get; set; }
        public Godot.Collections.Dictionary ImportFileData { get; set; }
        public Image Image { get; set; }
        public bool IsDefault { get; set; }
        public ImageTexture Texture { get; set; }
        public TextureLayered TextureArray { get; set; }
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
    private Godot.Collections.Dictionary _importSettings = new()
    {
        { "mipmaps", true },
        { "compression", CompressVram },
        { "resolution", 512 }
    };
    private int _importMode = HTerrainTextureSet.ModeTextures;

    private FileDialog _loadTextureDialog;
    private int _loadTextureType = -1;
    private AcceptDialog _errorPopup;
    private AcceptDialog _infoPopup;
    private ConfirmationDialog _deleteConfirmationPopup;
    private FileDialog _openDirDialog;
    private EditorFileSystem _editorFileSystem;
    private ShaderMaterial _normalmapMaterial;

    private HTLoggerBase _logger;

    private static readonly string[] CompressNames = { "Raw", "Lossless", "Lossy", "VRAM" };
    private static readonly string[][] SmartPickFileKeywords = new[]
    {
        new[] { "albedo", "color", "col", "diffuse", "diff" },
        new[] { "bump", "height", "depth", "displacement", "disp" },
        new[] { "normal", "norm", "nrm", "normalgl", "nor_gl" },
        new[] { "roughness", "rough", "rgh" }
    };


    public override void _Notification(int what)
    {
        if (what == NotificationExitTree)
        {
            if (_loadTextureDialog != null)
                _loadTextureDialog.QueueFree();
            if (_errorPopup != null)
                _errorPopup.QueueFree();
            if (_deleteConfirmationPopup != null)
                _deleteConfirmationPopup.QueueFree();
            if (_openDirDialog != null)
                _openDirDialog.QueueFree();
            if (_infoPopup != null)
                _infoPopup.QueueFree();
        }
    }

    public override void _Ready()
    {
        _logger = HTLogger.GetFor(this);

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
            ed.LoadPressed += _OnTextureLoadPressed_Handler(srcType);
            ed.ClearPressed += _OnTextureClearPressed_Handler(srcType);
        }

        for (int importMode = 0; importMode < HTerrainTextureSet.ModeCount; importMode++)
        {
            string n = HTerrainTextureSet.GetImportModeName(importMode);
            _importModeSelector.AddItem(n, importMode);
        }

        for (int i = 0; i < CompressCount; i++)
        {
            _compressionSelector.AddItem(CompressNames[i], i);
        }

        _normalmapMaterial = new ShaderMaterial();
        _normalmapMaterial.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/texture_editor/display_normal.gdshader");
        _textureEditors[HTerrainTextureSet.SrcTypeNormal].SetMaterial(_normalmapMaterial);

        // Default data
        _slotsData.Clear();
        for (int i = 0; i < 4; i++)
        {
            _slotsData.Add(new TextureSetImportEditorSlot());
        }

        _slotsList.ItemSelected += _OnSlotsList_ItemSelected;
        _importModeSelector.ItemSelected += _OnImportModeSelector_ItemSelected;
        _compressionSelector.ItemSelected += _OnCompressionSelector_ItemSelected;
        _mipmapsCheckbox.Toggled += _OnMipmapsCheckbox_Toggled;
        _resolutionSpinbox.ValueChanged += _OnResolutionSpinBox_ValueChanged;
        _addSlotButton.Pressed += _OnAddSlotButton_Pressed;
        _removeSlotButton.Pressed += _OnRemoveSlotButton_Pressed;
        _normalmapFlipCheckbox.Toggled += _OnNormalMapFlipY_Toggled;
    }

    public void SetupDialogs(Node parent)
    {
        _loadTextureDialog = HTEditorUtil.CreateOpenImageDialog();
        if (_loadTextureDialog is FileDialog fd1)
        {
            fd1.FileSelected += _OnLoadTextureDialog_FileSelected;
        }
        AddChild(_loadTextureDialog);

        _errorPopup = new AcceptDialog();
        _errorPopup.Title = "Import error";
        AddChild(_errorPopup);

        _infoPopup = new AcceptDialog();
        _infoPopup.Title = "Info";
        AddChild(_infoPopup);

        _deleteConfirmationPopup = new ConfirmationDialog();
        _deleteConfirmationPopup.Confirmed += _OnDeleteConfirmationPopup_Confirmed;
        AddChild(_deleteConfirmationPopup);

        _openDirDialog = HTEditorUtil.CreateOpenDirDialog();
        _openDirDialog.Title = "Choose import directory";
        if (_openDirDialog is FileDialog fd2)
        {
            fd2.DirSelected += _OnOpenDirDialog_DirSelected;
        }
        AddChild(_openDirDialog);

        _UpdateUiFromData();
    }

    public void SetUndoRedo(EditorUndoRedoManager ur)
    {
        _undoRedoManager = ur;
    }

    public void SetEditorFileSystem(EditorFileSystem efs)
    {
        _editorFileSystem = efs;
    }

    public void SetTextureSet(HTerrainTextureSet textureSet)
    {
        if (_textureSet == textureSet)
        {
            return;
        }
        _textureSet = textureSet;

        _slotsData.Clear();

        if (_textureSet != null && _textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
        {
            int slotsCount = _textureSet.GetSlotsCount();

            for (int slotIndex = 0; slotIndex < slotsCount; slotIndex++)
            {
                var slot = new TextureSetImportEditorSlot();

                for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
                {
                    var texture = _textureSet.GetTexture(slotIndex, type);

                    if (texture == null || texture.ResourcePath == "")
                        continue;
                }

                _slotsData.Add(slot);
            }
        }
        else if (_textureSet != null && _textureSet.GetMode() == HTerrainTextureSet.ModeTextureArrays)
        {
            int slotsCount = _textureSet.GetSlotsCount();

            for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
            {
                var textureArray = _textureSet.GetTextureArray(type);

                if (textureArray == null || textureArray.ResourcePath == "")
                    continue;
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
        _miitmapsCheckbox.ButtonPressed = _importSettings.TryGetValue("mipmaps", out var mm) && (bool)mm;
        _SetSelectedId(_compressionSelector, _importSettings.TryGetValue("compression", out var comp) ? (int)comp : CompressVram);
        _SetSelectedId(_importModeSelector, _importMode);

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
            for (int type = 0; type < HTerrainTextureSet.SrcTypeCount; type++)
            {
                _SetUiSlotTextureFromPath("", type);
            }
        }

        int maxSlots = HTerrainTextureSet.GetMaxSlotsForMode(_importMode);
        _addSlotButton.Disabled = _slotsData.Count >= maxSlots;
        _removeSlotButton.Disabled = _slotsData.Count == 0;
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

    private void _SelectSlot(int slotIndex)
    {
        System.Diagnostics.Debug.Assert(slotIndex >= 0);
        System.Diagnostics.Debug.Assert(slotIndex < _slotsData.Count);
        var slot = _slotsData[slotIndex];

        for (int type = 0; type < HTerrainTextureSet.SrcTypeCount; type++)
        {
            string imPath = slot.TexturePaths[type];
            _SetUiSlotTextureFromPath(imPath, type);
        }

        _slotsList.Select(slotIndex);

        _normalmapFlipCheckbox.ButtonPressed = slot.FlipNormalmapY;
        _normalmapMaterial.SetShaderParameter("u_flip_y", slot.FlipNormalmapY);
    }

    private void _SetUiSlotTextureFromPath(string imPath, int type)
    {
        var ed = _textureEditors[type];

        if (imPath == "")
        {
            ed.SetTexture(null);
            ed.SetTextureTooltip("<empty>");
            return;
        }

        Image im = null;

        if (imPath.StartsWith("#") && imPath.Find(".") == -1)
        {
            var color = new Color(imPath);
            im = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
            im.Fill(color);
        }
        else
        {
            im = new Image();
            var err = im.Load(ProjectSettings.GlobalizePath(imPath));
            if (err != Error.Ok)
            {
                _logger.Error($"Unable to load image from {imPath}");
                ed.SetTexture(null);
                ed.SetTextureTooltip("<empty>");
                return;
            }
        }

        var tex = ImageTexture.CreateFromImage(im);
        ed.SetTexture(tex);
        ed.SetTextureTooltip(imPath);
    }

    private void _SetSourceImage(string fpath, int type)
    {
        _SetUiSlotTextureFromPath(fpath, type);

        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];
        var slot = _slotsData[slotIndex];
        slot.TexturePaths[type] = fpath;
    }

    private void _SetImportProperty(string key, Variant value)
    {
        if (_importSettings.TryGetValue(key, out var prevValue) && prevValue == value)
        {
            return;
        }

        _importSettings[key] = value;
    }

    private Action _OnTextureLoadPressed_Handler(int type)
    {
        return () => _OnTextureLoadPressed(type);
    }

    private void _OnTextureLoadPressed(int type)
    {
        _loadTextureType = type;
        _loadTextureDialog.PopupCenteredRatio();
    }

    private Action _OnTextureClearPressed_Handler(int type)
    {
        return () => _OnTextureClearPressed(type);
    }

    private void _OnTextureClearPressed(int type)
    {
        _SetSourceImage("", type);
    }

    private void _OnLoadTextureDialog_FileSelected(string fpath)
    {
        _SetSourceImage(fpath, _loadTextureType);

        if (_loadTextureType == HTerrainTextureSet.SrcTypeAlbedo)
        {
            _SmartPickFiles(fpath);
        }
    }

    private void _SmartPickFiles(string albedoFpath)
    {
        var albedoWords = SmartPickFileKeywords[HTerrainTextureSet.SrcTypeAlbedo];

        string albedoFname = albedoFpath.GetFile();
        string albedoFnameLower = albedoFname.ToLower();
        string fnamePattern = "";

        foreach (string albedoWord in albedoWords)
        {
            int i = albedoFnameLower.Find(albedoWord, 0);
            if (i != -1)
            {
                fnamePattern = albedoFname.Substr(0, i) + "{0}" + albedoFname.Substr(i + albedoWord.Length);
                break;
            }
        }

        if (fnamePattern == "")
        {
            return;
        }

        string dirpath = albedoFpath.GetBaseDir();
        var fnames = _GetFilesInDirectory(dirpath);

        var types = new[]
        {
            HTerrainTextureSet.SrcTypeBump,
            HTerrainTextureSet.SrcTypeNormal,
            HTerrainTextureSet.SrcTypeRoughness
        };

        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];

        foreach (int type in types)
        {
            var slot = _slotsData[slotIndex];
            if (slot.TexturePaths[type] != "")
            {
                continue;
            }

            var keywords = SmartPickFileKeywords[type];

            foreach (string key in keywords)
            {
                string expectedFname = fnamePattern.Format(key);

                bool found = false;

                for (int i = 0; i < fnames.Count; i++)
                {
                    string fname = fnames[i];

                    if (fname.ToLower() == expectedFname.ToLower())
                    {
                        string fpath = dirpath.PathJoin(fname);
                        _SetSourceImage(fpath, type);
                        found = true;
                        break;
                    }
                }

                if (found)
                {
                    break;
                }
            }
        }
    }

    private List<string> _GetFilesInDirectory(string dirpath)
    {
        var dir = DirAccess.Open(dirpath);
        Error err = DirAccess.GetOpenError();
        if (err != Error.Ok)
        {
            _logger.Error($"Could not open directory {dirpath}");
            return new List<string>();
        }

        dir.IncludeHidden = false;
        dir.IncludeNavigational = false;

        err = dir.ListDirBegin();
        if (err != Error.Ok)
        {
            _logger.Error($"Could not probe directory {dirpath}");
            return new List<string>();
        }

        var files = new List<string>();
        string fname = dir.GetNext();
        while (fname != "")
        {
            if (!dir.CurrentIsDir())
            {
                files.Add(fname);
            }
            fname = dir.GetNext();
        }

        return files;
    }

    private void _OnSlotsList_ItemSelected(long index)
    {
        _SelectSlot((int)index);
    }

    private void _OnImportModeSelector_ItemSelected(long index)
    {
        int mode = _importModeSelector.GetItemId((int)index);
        if (mode != _importMode)
        {
            _importMode = mode;
            _UpdateUiFromData();
        }
    }

    private void _OnCompressionSelector_ItemSelected(long index)
    {
        int compression = _compressionSelector.GetItemId((int)index);
        _SetImportProperty("compression", compression);
    }

    private void _OnMiitmapsCheckbox_Toggled(bool buttonPressed)
    {
        _SetImportProperty("mipmaps", buttonPressed);
    }

    private void _OnResolutionSpinBox_ValueChanged(double value)
    {
        _SetImportProperty("resolution", (int)value);
    }

    private void _OnAddSlotButton_Pressed()
    {
        int i = _slotsData.Count;
        _slotsData.Add(new TextureSetImportEditorSlot());
        _UpdateUiFromData();
        _SelectSlot(i);
    }

    private void _OnRemoveSlotButton_Pressed()
    {
        if (_slotsList.GetItemCount() == 0)
        {
            return;
        }
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int selectedItem = selectedItems[0];
        _deleteConfirmationPopup.Title = $"Delete slot {selectedItem}";
        _deleteConfirmationPopup.DialogText = $"Delete import slot {selectedItem}?";
        _deleteConfirmationPopup.PopupCentered();
    }

    private void _OnDeleteConfirmationPopup_Confirmed()
    {
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int selectedItem = selectedItems[0];
        _slotsData.RemoveAt(selectedItem);
        _UpdateUiFromData();
    }

    private void _OnOpenDirDialog_DirSelected(string dirPath)
    {
        _importDirectoryLineEdit.Text = dirPath;
    }

    private void _ShowError(string message)
    {
        _errorPopup.DialogText = message;
        _errorPopup.PopupCentered();
    }

    private void _OnNormalMapFlipY_Toggled(bool buttonPressed)
    {
        var selectedItems = _slotsList.GetSelectedItems();
        if (selectedItems.Count == 0)
            return;

        int slotIndex = selectedItems[0];
        var slot = _slotsData[slotIndex];
        slot.FlipNormalmapY = buttonPressed;
        _normalmapMaterial.SetShaderParameter("u_flip_y", slot.FlipNormalmapY);
    }

    private UndoRedo _GetUndoRedoForTextureSet()
    {
        return _undoRedoManager.GetHistoryUndoRedo(
            _undoRedoManager.GetObjectHistoryId(_textureSet));
    }

    public void OnImportButton_Pressed()
    {
        if (_textureSet == null)
        {
            _ShowError("No HTerrainTextureSet selected.");
            return;
        }

        string importDir = _importDirectoryLineEdit.Text.StripEdges();

        string prefix = "";
        if (_textureSet.ResourcePath != "")
        {
            prefix = _textureSet.ResourcePath.GetFile().GetBaseName() + "_";
        }

        HTResult filesDataResult;
        if (_importMode == HTerrainTextureSet.ModeTextures)
        {
            filesDataResult = _GeneratePackedImages(importDir, prefix);
        }
        else
        {
            filesDataResult = _GeneratePackedTexarrayImages(importDir, prefix);
        }

        if (!filesDataResult.Success)
        {
            _ShowError(filesDataResult.GetMessage());
            return;
        }

        var filesData = filesDataResult.GetValue<List<PackedImageInfo>>();

        if (filesData.Count == 0)
        {
            _ShowError("There are no files to save. You must setup at least one slot of textures.");
            return;
        }

        foreach (var fd in filesData)
        {
            string dirPath = fd.Path.GetBaseDir();
            if (!DirAccess.DirExistsAbsolute(dirPath))
            {
                _ShowError($"The directory {dirPath} could not be found.");
                return;
            }
        }

        if (WriteImportFiles)
        {
            foreach (var fd in filesData)
            {
                string importFpath = fd.Path + ".import";
                if (!HTUtil.WriteImportFile(fd.ImportFileData, importFpath, _logger))
                {
                    _ShowError($"Failed to write file {importFpath}");
                    return;
                }
            }
        }

        if (_editorFileSystem == null)
        {
            _ShowError("EditorFileSystem is not setup, can't trigger import system.");
            return;
        }

        foreach (var fd in filesData)
        {
            _editorFileSystem.UpdateFile(fd.Path);
        }

        var filesPaths = new PackedStringArray();
        foreach (var fd in filesData)
        {
            filesPaths.Add(fd.Path);
        }
        _editorFileSystem.ReimportFiles(filesPaths);

        var failedResourcePaths = new List<string>();

        var ur = _GetUndoRedoForTextureSet();

        if (_importMode == HTerrainTextureSet.ModeTextures)
        {
            foreach (var fd in filesData)
            {
                var texture = GD.Load<ImageTexture>(fd.Path);
                if (texture == null)
                {
                    failedResourcePaths.Add(fd.Path);
                    continue;
                }
                fd.Texture = texture;
            }
        }
        else
        {
            foreach (var fd in filesData)
            {
                var textureArray = GD.Load<TextureLayered>(fd.Path);
                if (textureArray == null)
                {
                    failedResourcePaths.Add(fd.Path);
                    continue;
                }
                fd.TextureArray = textureArray;
            }
        }

        if (failedResourcePaths.Count > 0)
        {
            string failedList = string.Join(", ", failedResourcePaths);
            _ShowError($"Some resources failed to load:{failedList}");
            return;
        }

        if (_importMode == HTerrainTextureSet.ModeTextures)
        {
            ur.CreateAction("HTerrainTextureSet: import textures");

            HTTextureSetEditor.BackupForUndo(_textureSet, ur);

            ur.AddDoMethod(Callable.From(() => _textureSet.Clear()));
            ur.AddDoMethod(Callable.From(() => _textureSet.SetMode(_importMode)));

            for (int i = 0; i < _slotsData.Count; i++)
            {
                ur.AddDoMethod(Callable.From(() => _textureSet.InsertSlot(-1)));
            }
            foreach (var fd in filesData)
            {
                ur.AddDoMethod(Callable.From(() => _textureSet.SetTexture(fd.SlotIndex, fd.Type, fd.Texture)));
            }
        }
        else
        {
            ur.CreateAction("HTerrainTextureSet: import texture arrays");

            HTTextureSetEditor.BackupForUndo(_textureSet, ur);

            ur.AddDoMethod(Callable.From(() => _textureSet.Clear()));
            ur.AddDoMethod(Callable.From(() => _textureSet.SetMode(_importMode)));

            foreach (var fd in filesData)
            {
                ur.AddDoMethod(Callable.From(() => _textureSet.SetTextureArray(fd.Type, fd.TextureArray)));
            }
        }

        ur.CommitAction();

        _logger.Debug("Done importing");

        _infoPopup.DialogText = "Importing complete!";
        _infoPopup.PopupCentered();

        EmitSignal(SignalName.ImportFinished);
    }

    private HTResult _GeneratePackedImages(string importDir, string prefix)
    {
        var imagesInfosResult = _GeneratePackedImages2();
        if (!imagesInfosResult.Success)
        {
            return imagesInfosResult;
        }
        var imagesInfos = imagesInfosResult.GetValue<List<PackedImageInfo>>();

        foreach (var info in imagesInfos)
        {
            string typeName = HTerrainTextureSet.GetTextureTypeName(info.Type);
            string fpath = importDir.PathJoin($"{prefix}slot{info.SlotIndex}_{typeName}.png");

            Error err = info.Image.SavePng(fpath);
            if (err != Error.Ok)
            {
                return HTResult.Error($"Could not save image {fpath}");
            }

            info.Path = fpath;
            info.ImportFileData = new Godot.Collections.Dictionary
            {
                { "remap", new Godot.Collections.Dictionary
                    {
                        { "importer", "texture" },
                        { "type", "CompressedImageTexture" }
                    }
                },
                { "deps", new Godot.Collections.Dictionary
                    {
                        { "source_file", fpath }
                    }
                },
                { "params", new Godot.Collections.Dictionary
                    {
                        { "compress/mode", 2 }, // COMPRESS_VRAM_COMPRESSED
                        { "compress/high_quality", false },
                        { "compress/lossy_quality", 0.7 },
                        { "mipmaps/generate", true },
                        { "mipmaps/limit", -1 },
                        { "roughness/mode", 0 },
                        { "process/fix_alpha_border", false }
                    }
                }
            };
        }

        return HTResult.Ok(imagesInfos);
    }

    private HTResult _GeneratePackedImages2()
    {
        int resolution = _importSettings.TryGetValue("resolution", out var res) ? (int)res : 512;
        var imagesInfos = new List<PackedImageInfo>();

        for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
        {
            var srcTypes = HTerrainTextureSet.GetSrcTypesFromType(type);

            for (int slotIndex = 0; slotIndex < _slotsData.Count; slotIndex++)
            {
                var slot = _slotsData[slotIndex];

                string src0 = slot.TexturePaths[srcTypes[0]];
                string src1 = slot.TexturePaths[srcTypes[1]];

                if (src0 == "")
                {
                    if (srcTypes[0] == HTerrainTextureSet.SrcTypeAlbedo)
                    {
                        return HTResult.Error($"Albedo texture is missing in slot {slotIndex}");
                    }
                }

                bool isDefault = src0 == "" && src1 == "";

                if (src0 == "")
                {
                    src0 = HTerrainTextureSet.GetSourceTextureDefaultColorCode(srcTypes[0]);
                }
                if (src1 == "")
                {
                    src1 = HTerrainTextureSet.GetSourceTextureDefaultColorCode(srcTypes[1]);
                }

                var packSources = new Godot.Collections.Dictionary
                {
                    { "rgb", src0 },
                    { "a", src1 }
                };

                if (srcTypes.Contains(HTerrainTextureSet.SrcTypeNormal) && slot.FlipNormalmapY)
                {
                    packSources["normalmap_flip_y"] = true;
                }

                var packedImageResult = HTPackedTextureUtil.GenerateImage(packSources, resolution, _logger);
                if (!packedImageResult.Success)
                {
                    return packedImageResult;
                }
                var packedImage = packedImageResult.GetValue<Image>();

                var fd = new PackedImageInfo
                {
                    SlotIndex = slotIndex,
                    Type = type,
                    Image = packedImage,
                    IsDefault = isDefault
                };

                imagesInfos.Add(fd);
            }
        }

        return HTResult.Ok(imagesInfos);
    }

    private Image _AssembleTexarrayImages(Image[] images, Vector2I resolution)
    {
        var atlas = Image.CreateEmpty(resolution.X * images.Length, resolution.Y, false, Image.Format.Rgba8);
        for (int index = 0; index < images.Length; index++)
        {
            var image = images[index];
            if (image.GetSize() != resolution)
            {
                image.Resize(resolution.X, resolution.Y, Image.Interpolation.Bilinear);
            }
            atlas.BlitRect(image,
                new Rect2I(0, 0, image.GetWidth(), image.GetHeight()),
                new Vector2I(index * resolution.X, 0));
        }
        return atlas;
    }

    private HTResult _GeneratePackedTexarrayImages(string importDir, string prefix)
    {
        var imagesInfosResult = _GeneratePackedImages2();
        if (!imagesInfosResult.Success)
        {
            return imagesInfosResult;
        }
        var individualImagesInfos = imagesInfosResult.GetValue<List<PackedImageInfo>>();

        int resolution = _importSettings.TryGetValue("resolution", out var res) ? (int)res : 512;

        var texarrayImagesInfos = new List<PackedImageInfo>();
        int slotCount = _slotsData.Count;

        for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
        {
            var texarrayImages = new Image[slotCount];

            int fullyDefaultedSlots = 0;

            for (int i = 0; i < slotCount; i++)
            {
                var info = individualImagesInfos[type * slotCount + i];
                if (info.Type == type)
                {
                    texarrayImages[i] = info.Image;
                }
                if (info.IsDefault)
                {
                    fullyDefaultedSlots++;
                }
            }

            if (fullyDefaultedSlots == texarrayImages.Length)
            {
                continue;
            }

            var texarrayImage = _AssembleTexarrayImages(texarrayImages, new Vector2I(resolution, resolution));

            string typeName = HTerrainTextureSet.GetTextureTypeName(type);
            string fpath = importDir.PathJoin($"{prefix}{typeName}_array.png");

            Error err = texarrayImage.SavePng(fpath);
            if (err != Error.Ok)
            {
                return HTResult.Error($"Could not save image {fpath}");
            }

            var texarrayImageInfo = new PackedImageInfo
            {
                Type = type,
                Path = fpath,
                ImportFileData = new Godot.Collections.Dictionary
                {
                    { "remap", new Godot.Collections.Dictionary
                        {
                            { "importer", "2d_array_texture" },
                            { "type", "CompressedImageTextureArray" }
                        }
                    },
                    { "deps", new Godot.Collections.Dictionary
                        {
                            { "source_file", fpath }
                        }
                    },
                    { "params", new Godot.Collections.Dictionary
                        {
                            { "compress/mode", 2 }, // COMPRESS_VRAM_COMPRESSED
                            { "compress/high_quality", false },
                            { "compress/lossy_quality", 0.7 },
                            { "mipmaps/generate", true },
                            { "mipmaps/limit", -1 },
                            { "process/fix_alpha_border", false },
                            { "slices/horizontal", texarrayImages.Length },
                            { "slices/vertical", 1 }
                        }
                    }
                }
            };

            texarrayImagesInfos.Add(texarrayImageInfo);
        }

        return HTResult.Ok(texarrayImagesInfos);
    }
}
