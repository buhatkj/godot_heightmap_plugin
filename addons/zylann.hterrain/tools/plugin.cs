using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Editor plugin for HTerrain.
/// </summary>
[Tool]
public partial class HTPlugin : EditorPlugin
{
    private const string DocumentationUrl = "https://hterrain-plugin.readthedocs.io/en/latest";

    private const int MenuImportMaps = 0;
    private const int MenuGenerate = 1;
    private const int MenuBakeGlobalmap = 2;
    private const int MenuResize = 3;
    private const int MenuUpdateEditorCollider = 4;
    private const int MenuGenerateMesh = 5;
    private const int MenuExportHeightmap = 6;
    private const int MenuLookdev = 7;
    private const int MenuDocumentation = 8;
    private const int MenuAbout = 9;

    private HTerrain _node = null;
    private HTPanel _panel = null;
    private HBoxContainer _toolbar = null;
    private Dictionary<int, Button> _toolbarBrushButtons = new();
    private MenuButton _menuButton;
    private PopupMenu _lookdevMenu;

    private HTGeneratorDialog _generatorDialog = null;
    private object _importDialog = null;
    private object _exportImageDialog = null;
    private ProgressWindow _progressWindow = null;
    private object _generateMeshDialog = null;
    private HTPreviewGenerator _previewGenerator = null;
    private object _resizeDialog = null;
    private object _aboutDialog = null;
    private object _textureSetEditor = null;
    private object _textureSetImportEditor = null;

    private HTGlobalmapBaker _globalmapBaker = null;
    private bool _terrainHadDataPreviousFrame = false;
    private HTImageFileCache _imageCache;
    private HTTerrainPainter _terrainPainter = null;
    private HTDecal _brushDecal = null;
    private bool _mousePressed = false;
    private bool _pendingPaintCommit = false;

    private HTBrushEditorOverlay _overlaySelector = null;
    private SubViewportContainer _editorViewport;

    private HTLogger _logger;

    public HTPlugin()
    {
        _logger = HTLogger.GetFor(this);
    }

    public override void _EnterTree()
    {
        _logger.Debug("HTerrain plugin Enter tree");

        var dpiScale = GD.GetEditorInterface().GetEditorScale();
        _logger.Debug($"DPI scale: {dpiScale}");

        GD.AddCustomType("HTerrain", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain.gd"), GD.GetIcon("heightmap_node"));
        GD.AddCustomType("HTerrainDetailLayer", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_detail_layer.gd"), GD.GetIcon("detail_layer_node"));
        GD.AddCustomType("HTerrainData", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_data.gd"), GD.GetIcon("heightmap_data"));
        GD.AddCustomType("HTerrainTextureSet", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_texture_set.gd"), null);

        _previewGenerator = new HTPreviewGenerator();
        GD.GetEditorInterface().GetResourcePreviewer().AddPreviewGenerator(_previewGenerator);

        _terrainPainter = new HTTerrainPainter();
        _terrainPainter.SetBrushSize(5);
        _terrainPainter.GetBrush().SizeChanged += OnBrushSizeChanged;
        AddChild(_terrainPainter);

        _brushDecal = new HTDecal();
        _brushDecal.SetSize(_terrainPainter.GetBrushSize());

        _imageCache = new HTImageFileCache("user://temp_hterrain_image_cache");

        var baseControl = GD.GetEditorInterface().GetBaseControl();

        _panel = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/panel.tscn").Instantiate<HTPanel>();
        HTUtil.ApplyDpiScale(_panel, dpiScale);
        _panel.Hide();
        AddControlToContainer(EditorPlugin.EditorControls.Bottom, _panel);
        _panel.CallDeferred("set_terrain_painter", _terrainPainter);
        _panel.CallDeferred("setup_dialogs", baseControl);
        _panel.SetUndoRedo(GetUndoRedo());
        _panel.SetImageCache(_imageCache);
        _panel.DetailSelected += OnDetailSelected;
        _panel.TextureSelected += OnTextureSelected;
        _panel.DetailListChanged += UpdateBrushButtonsAvailability;
        _panel.EditTexturePressed += OnPanelEditTexturePressed;
        _panel.ImportTexturesPressed += OnPanelImportTexturesPressed;

        _toolbar = new HBoxContainer();
        AddControlToContainer(EditorPlugin.EditorControls.Top, _toolbar);
        _toolbar.Hide();

        var menu = new MenuButton();
        menu.Text = "Terrain";
        menu.GetPopupMenu().AddItem("Import maps...", MenuImportMaps);
        menu.GetPopupMenu().AddItem("Generate...", MenuGenerate);
        menu.GetPopupMenu().AddItem("Resize...", MenuResize);
        menu.GetPopupMenu().AddItem("Bake global map", MenuBakeGlobalmap);
        menu.GetPopupMenu().AddSeparator();
        menu.GetPopupMenu().AddItem("Update Editor Collider", MenuUpdateEditorCollider);
        menu.GetPopupMenu().AddSeparator();
        menu.GetPopupMenu().AddItem("Generate mesh (heavy)", MenuGenerateMesh);
        menu.GetPopupMenu().AddSeparator();
        menu.GetPopupMenu().AddItem("Export heightmap", MenuExportHeightmap);
        menu.GetPopupMenu().AddSeparator();
        _lookdevMenu = new PopupMenu();
        _lookdevMenu.Name = "LookdevMenu";
        _lookdevMenu.AboutToPopup += OnLookdevMenuAboutToShow;
        _lookdevMenu.IdPressed += OnLookdevMenuIdPressed;
        menu.GetPopupMenu().AddChild(_lookdevMenu);
        menu.GetPopupMenu().AddSubmenuItem("Lookdev", _lookdevMenu.Name, MenuLookdev);
        menu.GetPopupMenu().IdPressed += OnMenuItemSelected;
        menu.GetPopupMenu().AddSeparator();
        menu.GetPopupMenu().AddItem("Documentation", MenuDocumentation);
        menu.GetPopupMenu().AddItem("About...", MenuAbout);

        var pluginMenu = new MenuButton();
        pluginMenu.Text = "HTerrain";
        pluginMenu.GetPopupMenu().AddItem("Documentation", MenuDocumentation);
        pluginMenu.GetPopupMenu().AddItem("About...", MenuAbout);
        AddControlToContainer(EditorPlugin.EditorControls.Top, pluginMenu);
    }

    public override void _ExitTree()
    {
        if (_terrainPainter != null)
        {
            _terrainPainter.Dispose();
        }
        if (_panel != null)
        {
            _panel.Dispose();
        }
        GD.GetEditorInterface().GetResourcePreviewer().RemovePreviewGenerator(_previewGenerator);
        _logger.Debug("HTerrain plugin Exit tree");
    }

    public override void _Notification(int p_what)
    {
        if (p_what == EditorPluginNotification.PLUGIN_CREATED)
        {
            // Setup here if needed
        }
    }

    public void OnDetailSelected(object sender, HTPanel.DetailSelectedEventArgs e)
    {
        // Implementation needed
    }

    public void OnTextureSelected(object sender, HTPanel.TextureSelectedEventArgs e)
    {
        // Implementation needed
    }

    public void UpdateBrushButtonsAvailability()
    {
        // Implementation needed
    }

    public void OnPanelEditTexturePressed(object sender, HTPanel.EditTexturePressedEventArgs e)
    {
        // Implementation needed
    }

    public void OnPanelImportTexturesPressed(object sender, HTPanel.ImportTexturesPressedEventArgs e)
    {
        // Implementation needed
    }

    public void OnBrushSizeChanged(int size)
    {
        // Implementation needed
    }

    public void OnLookdevMenuAboutToShow()
    {
        // Implementation needed
    }

    public void OnLookdevMenuIdPressed(object sender, MenuButton.MenuButtonIdEventArgs e)
    {
        // Implementation needed
    }

    public void OnMenuItemSelected(object sender, MenuButton.MenuButtonSelectedEventArgs e)
    {
        switch (e.Item)
        {
            case MenuImportMaps:
                _importDialog = GD.Load<Control>("res://addons/zylann.hterrain/tools/import_dialog.tscn").Instantiate();
                break;
            case MenuGenerate:
                _generatorDialog = new HTGeneratorDialog();
                break;
            case MenuBakeGlobalmap:
                _globalmapBaker = new HTGlobalmapBaker();
                break;
            case MenuExportHeightmap:
                _exportImageDialog = GD.Load<Control>("res://addons/zylann.hterrain/tools/export_heightmap_dialog.tscn").Instantiate();
                break;
            case MenuGenerateMesh:
                _generateMeshDialog = GD.Load<Control>("res://addons/zylann.hterrain/tools/generate_mesh_dialog.tscn").Instantiate();
                break;
            case MenuResize:
                _resizeDialog = GD.Load<Control>("res://addons/zylann.hterrain/tools/resize_dialog.tscn").Instantiate();
                break;
            case MenuDocumentation:
                GD.SetGDEditorUrl(DocumentationUrl);
                break;
            case MenuAbout:
                GD.Print($"HTerrain Plugin v{GetVersionInfo().Version.ToString()}");
                break;
        }
    }

    public void _AddCustomMenu()
    {
        // Implementation needed
    }

    public void _GetMenu()
    {
        // Implementation needed
    }

    public int _PluginExport(int p_which_plugin)
    {
        if (p_which_plugin == PluginExport.FinalizeExport)
        {
            GD.Print("HTerrain Plugin Finalize Export");
        }
        return 0;
    }

    public void GetEditorPlugin()
    {
        // Implementation needed
    }
}
