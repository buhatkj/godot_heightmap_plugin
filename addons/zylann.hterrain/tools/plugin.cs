using Godot;
using System;
using System.Collections.Generic;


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
	private Container _toolbar = null;
	private Dictionary<int, Button> _toolbarBrushButtons = new();
	private MenuButton _menuButton;
	private PopupMenu _lookdevMenu;

	private HTGeneratorDialog _generatorDialog = null;
	private object _importDialog = null;
	private object _exportImageDialog = null;
	private object _progressWindow = null;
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

		var dpiScale = GetEditorInterface().GetEditorScale();
		_logger.Debug($"DPI scale: {dpiScale}");

		AddCustomType("HTerrain", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain.gd"), GetIcon("heightmap_node"));
		AddCustomType("HTerrainDetailLayer", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_detail_layer.gd"), GetIcon("detail_layer_node"));
		AddCustomType("HTerrainData", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_data.gd"), GetIcon("heightmap_data"));
		AddCustomType("HTerrainTextureSet", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_texture_set.gd"), null);

		_previewGenerator = new HTPreviewGenerator();
		GetEditorInterface().GetResourcePreviewer().AddPreviewGenerator(_previewGenerator);

		_terrainPainter = new HTTerrainPainter();
		_terrainPainter.SetBrushSize(5);
		_terrainPainter.GetBrush().SizeChanged += OnBrushSizeChanged;
		AddChild(_terrainPainter);

		_brushDecal = new HTDecal();
		_brushDecal.SetSize(_terrainPainter.GetBrushSize());

		_imageCache = new HTImageFileCache("user://temp_hterrain_image_cache");

		var editorInterface = GetEditorInterface();
		var baseControl = editorInterface.GetBaseControl();

		_panel = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/panel.tscn").Instantiate<HTPanel>();
		HTUtil.ApplyDpiScale(_panel, dpiScale);
		_panel.Hide();
		AddControlToContainer(EditorPlugin.ContainerSpatialEditorBottom, _panel);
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
		AddControlToContainer(EditorPlugin.ContainerSpatialEditorMenu, _toolbar);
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
	}
