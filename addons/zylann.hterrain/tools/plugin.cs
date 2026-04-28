using Godot;
using System;
using System.Collections.Generic;
using GodotArray = Godot.Collections.Array;

/// <summary>
/// Editor plugin for HTerrain terrain editing.
/// Handles brush painting, terrain operations, and UI management.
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

	// Terrain and node references
	private HTerrain _node = null;

	// GUI elements
	private HTPanel _panel = null;
	private HBoxContainer _toolbar = null;
	private Dictionary<int, Button> _toolbarBrushButtons = new();
	private MenuButton _menuButton;
	private PopupMenu _lookdevMenu;

	// Dialogs
	private HTGeneratorDialog _generatorDialog = null;
	private HTImporterDialog _importDialog = null;
	private HTExportImageDialog _exportImageDialog = null;
	private HTProgressWindow _progressWindow = null;
	private HTGenerateMeshDialog _generateMeshDialog = null;
	private HTResizeDialog _resizeDialog = null;
	private HTAboutDialog _aboutDialog = null;
	private HTTextureSetEditor _textureSetEditor = null;
	private HTTextureSetImportEditor _textureSetImportEditor = null;

	// Baking and painting
	private HTGlobalmapBaker _globalmapBaker = null;
	private bool _terrainHadDataPreviousFrame = false;
	private HTImageFileCache _imageCache;
	private HTTerrainPainter _terrainPainter = null;
	private HTDecal _brushDecal = null;
	private bool _mousePressed = false;
	private bool _pendingPaintCommit = false;

	// Overlay and viewport
	private HTBrushEditorOverlay _overlaySelector = null;
	private SubViewportContainer _editorViewport;

	// Preview and logging
	private HTPreviewGenerator _previewGenerator = null;
	private HTLoggerBase _logger;

	public HTPlugin()
	{
		_logger = HTLogger.GetFor(this);
	}

	/// <summary>
	/// Called when the plugin enters the scene tree.
	/// Sets up all UI, dialogs, and painting systems.
	/// </summary>
	public override void _EnterTree()
	{
		_logger.Debug("HTerrain plugin Enter tree");

		var dpiScale = GDCompat.GetEditorInterface().GetEditorScale();
		_logger.Debug($"DPI scale: {dpiScale}");

		// Register custom types
		AddCustomType("HTerrain", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain.gd"), LoadIcon("heightmap_node"));
		AddCustomType("HTerrainDetailLayer", "Node3D", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_detail_layer.gd"), LoadIcon("detail_layer_node"));
		AddCustomType("HTerrainData", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_data.gd"), LoadIcon("heightmap_data"));
		AddCustomType("HTerrainTextureSet", "Resource", GD.Load<Script>("res://addons/zylann.hterrain/hterrain_texture_set.gd"), null);

		// Preview generator
		_previewGenerator = new HTPreviewGenerator();
		GDCompat.GetEditorInterface().GetResourcePreviewer().AddPreviewGenerator(_previewGenerator);

		// Terrain painter
		_terrainPainter = new HTTerrainPainter();
		_terrainPainter.SetBrushSize(5);
		_terrainPainter.GetBrush().SizeChanged += OnBrushSizeChanged;
		AddChild(_terrainPainter);

		// Brush decal
		_brushDecal = new HTDecal();
		_brushDecal.SetSize(_terrainPainter.GetBrushSize());

		// Image cache
		_imageCache = new HTImageFileCache("user://temp_hterrain_image_cache");

		var baseControl = GDCompat.GetEditorInterface().GetBaseControl();

		// Panel
		_panel = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/panel.tscn").Instantiate<HTPanel>();
		HTUtil.ApplyDpiScale(_panel, dpiScale);
		_panel.Hide();
		AddControlToContainer(EditorPlugin.EditorControls.Bottom, _panel);
		_panel.CallDeferred(HTPanel.MethodName.SetTerrainPainter, _terrainPainter);
		_panel.CallDeferred(HTPanel.MethodName.SetupDialogs, baseControl);
		_panel.SetUndoRedo(GetUndoRedo());
		_panel.SetImageCache(_imageCache);
		_panel.DetailSelected += OnDetailSelected;
		_panel.TextureSelected += OnTextureSelected;
		_panel.DetailListChanged += UpdateBrushButtonsAvailability;
		_panel.EditTexturePressed += OnPanelEditTexturePressed;
		_panel.ImportTexturesPressed += OnPanelImportTexturesPressed;

		// Toolbar
		_toolbar = new HBoxContainer();
		AddControlToContainer(EditorPlugin.EditorControls.Top, _toolbar);
		_toolbar.Hide(); 

        // Menu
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
		menu.GetPopupMenu().AddItem("About HTerrain...", MenuAbout);
		_toolbar.AddChild(menu);
		_menuButton = menu;

		// Brush mode icons and tooltips
		var modeIcons = new Dictionary<int, ImageTexture>
		{
			{ HTTerrainPainter.ModeRaise, LoadIcon("heightmap_raise") },
			{ HTTerrainPainter.ModeLower, LoadIcon("heightmap_lower") },
			{ HTTerrainPainter.ModeSmooth, LoadIcon("heightmap_smooth") },
			{ HTTerrainPainter.ModeFlatten, LoadIcon("heightmap_flatten") },
			{ HTTerrainPainter.ModeSplat, LoadIcon("heightmap_paint") },
			{ HTTerrainPainter.ModeColor, LoadIcon("heightmap_color") },
			{ HTTerrainPainter.ModeDetail, LoadIcon("grass") },
			{ HTTerrainPainter.ModeMask, LoadIcon("heightmap_mask") },
			{ HTTerrainPainter.ModeLevel, LoadIcon("heightmap_level") },
			{ HTTerrainPainter.ModeErode, LoadIcon("heightmap_erode") }
		};

		var modeTooltips = new Dictionary<int, string>
		{
			{ HTTerrainPainter.ModeRaise, "Raise height" },
			{ HTTerrainPainter.ModeLower, "Lower height" },
			{ HTTerrainPainter.ModeSmooth, "Smooth height" },
			{ HTTerrainPainter.ModeFlatten, "Flatten (flatten to a specific height)" },
			{ HTTerrainPainter.ModeSplat, "Texture paint" },
			{ HTTerrainPainter.ModeColor, "Color paint" },
			{ HTTerrainPainter.ModeDetail, "Grass paint" },
			{ HTTerrainPainter.ModeMask, "Cut holes" },
			{ HTTerrainPainter.ModeLevel, "Level (smoothly flattens to average)" },
			{ HTTerrainPainter.ModeErode, "Erode" }
		};

		_toolbar.AddChild(new VSeparator());

		var orderedBrushModes = new int[]
		{
			HTTerrainPainter.ModeRaise,
			HTTerrainPainter.ModeLower,
			HTTerrainPainter.ModeSmooth,
			HTTerrainPainter.ModeLevel,
			HTTerrainPainter.ModeFlatten,
			HTTerrainPainter.ModeErode,
			HTTerrainPainter.ModeSplat,
			HTTerrainPainter.ModeColor,
			HTTerrainPainter.ModeDetail,
			HTTerrainPainter.ModeMask
		};

		var modeGroup = new ButtonGroup();

		foreach (var mode in orderedBrushModes)
		{
			var button = new Button();
			button.Flat = true;
			button.Icon = modeIcons[mode];
			button.TooltipText = modeTooltips[mode];
			button.ToggleMode = true;
			button.ButtonGroup = modeGroup;

			if (mode == _terrainPainter.GetMode())
			{
				button.ButtonPressed = true;
			}

			button.Pressed += () => OnModeSelected(mode);
			_toolbar.AddChild(button);

			_toolbarBrushButtons[mode] = button;
		}

		// Generator dialog
		_generatorDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/generator/generator_dialog.tscn").Instantiate<HTGeneratorDialog>();
		_generatorDialog.SetImageCache(_imageCache);
		_generatorDialog.SetUndoRedo(GetUndoRedo());
		baseControl.AddChild(_generatorDialog);
		_generatorDialog.ApplyDpiScale(dpiScale);

		// Import dialog
		_importDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/importer/importer_dialog.tscn").Instantiate<HTImporterDialog>();
		_importDialog.PermanentChangePerformed += OnPermanentChangePerformed;
		HTUtil.ApplyDpiScale(_importDialog, dpiScale);
		baseControl.AddChild(_importDialog);

		// Progress window
		_progressWindow = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/progress_window.tscn").Instantiate<HTProgressWindow>();
		baseControl.AddChild(_progressWindow);

		// Generate mesh dialog
		_generateMeshDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/generate_mesh_dialog.tscn").Instantiate<HTGenerateMeshDialog>();
		_generateMeshDialog.GenerateSelected += OnGenerateMeshDialogGenerateSelected;
		HTUtil.ApplyDpiScale(_generateMeshDialog, dpiScale);
		baseControl.AddChild(_generateMeshDialog);

		// Resize dialog
		_resizeDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/resize_dialog/resize_dialog.tscn").Instantiate<HTResizeDialog>();
		_resizeDialog.PermanentChangePerformed += OnPermanentChangePerformed;
		HTUtil.ApplyDpiScale(_resizeDialog, dpiScale);
		baseControl.AddChild(_resizeDialog);

		// Global map baker
		_globalmapBaker = new HTGlobalmapBaker();
		_globalmapBaker.ProgressNotified += _progressWindow.HandleProgress;
		_globalmapBaker.PermanentChangePerformed += OnPermanentChangePerformed;
		AddChild(_globalmapBaker);

		// Export image dialog
		_exportImageDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/exporter/export_image_dialog.tscn").Instantiate<HTExportImageDialog>();
		HTUtil.ApplyDpiScale(_exportImageDialog, dpiScale);
		baseControl.AddChild(_exportImageDialog);
		_exportImageDialog.CallDeferred(HTExportImageDialog.MethodName.SetupDialogs, baseControl);

		// About dialog
		_aboutDialog = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/about/about_dialog.tscn").Instantiate<HTAboutDialog>();
		HTUtil.ApplyDpiScale(_aboutDialog, dpiScale);
		baseControl.AddChild(_aboutDialog);

		// Texture set editor
		_textureSetEditor = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/texture_editor/set_editor/texture_set_editor.tscn").Instantiate<HTTextureSetEditor>();
		_textureSetEditor.SetUndoRedo(GetUndoRedo());
		HTUtil.ApplyDpiScale(_textureSetEditor, dpiScale);
		baseControl.AddChild(_textureSetEditor);
		_textureSetEditor.CallDeferred(HTTextureSetEditor.MethodName.SetupDialogs, baseControl);

		// Texture set import editor
		_textureSetImportEditor = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/texture_editor/set_editor/texture_set_import_editor.tscn").Instantiate<HTTextureSetImportEditor>();
		_textureSetImportEditor.SetUndoRedo(GetUndoRedo());
		_textureSetImportEditor.SetEditorFileSystem(GDCompat.GetEditorInterface().GetResourceFilesystem());
		HTUtil.ApplyDpiScale(_textureSetImportEditor, dpiScale);
		baseControl.AddChild(_textureSetImportEditor);
		_textureSetImportEditor.CallDeferred(HTTextureSetImportEditor.MethodName.SetupDialogs, baseControl);

		_textureSetEditor.ImportSelected += OnTextureSetEditorImportSelected;

		_editorViewport = GetEditorViewportContainer();
	}

	/// <summary>
	/// Called when the plugin exits the scene tree.
	/// Cleans up all resources and references.
	/// </summary>
	public override void _ExitTree()
	{
		_logger.Debug("HTerrain plugin Exit tree");

		RemoveOverlaySelector();

		// Release references to edited terrain
		Edit(null);

		// Queue free dialogs and UI
		if (_panel != null) _panel.QueueFree();
		_panel = null;

		if (_toolbar != null) _toolbar.QueueFree();
		_toolbar = null;

		if (_generatorDialog != null) _generatorDialog.QueueFree();
		_generatorDialog = null;

		if (_importDialog != null) _importDialog.QueueFree();
		_importDialog = null;

		if (_progressWindow != null) _progressWindow.QueueFree();
		_progressWindow = null;

		if (_generateMeshDialog != null) _generateMeshDialog.QueueFree();
		_generateMeshDialog = null;

		if (_resizeDialog != null) _resizeDialog.QueueFree();
		_resizeDialog = null;

		if (_exportImageDialog != null) _exportImageDialog.QueueFree();
		_exportImageDialog = null;

		if (_aboutDialog != null) _aboutDialog.QueueFree();
		_aboutDialog = null;

		if (_textureSetEditor != null) _textureSetEditor.QueueFree();
		_textureSetEditor = null;

		if (_textureSetImportEditor != null) _textureSetImportEditor.QueueFree();
		_textureSetImportEditor = null;

		GDCompat.GetEditorInterface().GetResourcePreviewer().RemovePreviewGenerator(_previewGenerator);
		_previewGenerator = null;

		// Clear image cache
		_imageCache.Clear();

		// Unregister custom types
		RemoveCustomType("HTerrain");
		RemoveCustomType("HTerrainDetailLayer");
		RemoveCustomType("HTerrainData");
		RemoveCustomType("HTerrainTextureSet");
	}

	/// <summary>
	/// Determines whether this plugin handles a given object.
	/// </summary>
	public override bool _Handles(GodotObject pObject)
	{
		return GetTerrainFromObject(pObject) != null;
	}

	/// <summary>
	/// Called when the user selects a node for editing.
	/// </summary>
	public override void _Edit(GodotObject pObject)
	{
		_logger.Debug($"Edit {pObject}");

		var node = GetTerrainFromObject(pObject);

		if (_node != null)
		{
			_node.TreeExited -= OnTerrainExitedScene;
		}

		_node = node;

		if (_node != null)
		{
			_node.TreeExited += OnTerrainExitedScene;
		}

		UpdateBrushButtonsAvailability();

		_panel.SetTerrain(_node);
		_generatorDialog.SetTerrain(_node);
		_importDialog.SetTerrain(_node);
		_terrainPainter.SetTerrain(_node);
		_brushDecal.SetTerrain(_node);
		_generateMeshDialog.SetTerrain(_node);
		_resizeDialog.SetTerrain(_node);
		_exportImageDialog.SetTerrain(_node);

		if (pObject is HTerrainDetailLayer detailLayer)
		{
			if (detailLayer.IsLayerIndexValid())
			{
				_panel.SetDetailLayerIndex(detailLayer.GetLayerIndex());
			}
			OnDetailSelected(detailLayer.GetLayerIndex());
		}

		UpdateToolbarMenuAvailability();
	}

	/// <summary>
	/// Called to show or hide the editor interface.
	/// </summary>
	public override void _MakeVisible(bool pVisible)
	{
		_panel.Visible = pVisible;
		_toolbar.Visible = pVisible;
		_brushDecal.UpdateVisibility();

		if (!pVisible)
		{
			Edit(null);
		}
	}

	/// <summary>
	/// Handles 3D viewport input for brush painting.
	/// </summary>
	public override int _Forward3DGuiInput(Camera3D pCamera, InputEvent pEvent)
	{
		if (_node == null || _node.GetData() == null)
		{
			return (int)AfterGuiInput.Pass;
		}

		_node.EditUpdateViewerPosition(pCamera);
		_panel.SetCameraTransform(pCamera.GlobalTransform);

		var capturedEvent = false;

		var keyEvent = pEvent as InputEventKey;
		if (keyEvent != null)
		{
			if (keyEvent.Keycode == Key.G && !keyEvent.Echo && keyEvent.Pressed)
			{
				capturedEvent = true;
				ShowBrushEditorOverlay(
					HTBrush.MinSizeForSliders,
					HTBrush.MaxSizeForSliders,
					Colors.LightGreen,
					_terrainPainter.GetBrushSize(),
					"Brush Size",
					(value) => _terrainPainter.SetBrushSize((int)value)
				);
			}
			else if (keyEvent.Keycode == Key.H && !keyEvent.Echo && keyEvent.Pressed)
			{
				capturedEvent = true;
				ShowBrushEditorOverlay(
					HTBrush.MinOpacityForSliders,
					HTBrush.MaxOpacityForSliders,
					Colors.LightCoral,
					_terrainPainter.GetOpacity() * 100,
					"Brush Opacity",
					(value) => _terrainPainter.SetOpacity(value / 100.0f)
				);
			}
		}

		var mouseButtonEvent = pEvent as InputEventMouseButton;
		if (mouseButtonEvent != null)
		{
			var mb = mouseButtonEvent;

			if (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right)
			{
				if (!mb.Pressed)
				{
					_mousePressed = false;
				}

				if (!mb.CtrlPressed && !mb.AltPressed && mb.ButtonIndex == MouseButton.Left)
				{
					if (mb.Pressed)
					{
						_mousePressed = true;
					}

					capturedEvent = true;

					if (!_mousePressed)
					{
						_pendingPaintCommit = true;
						_terrainPainter.GetBrush().OnPaintEnd();
					}
				}

				if (_terrainPainter.GetMode() == HTTerrainPainter.ModeFlatten &&
					_terrainPainter.HasMeta("pick_height") &&
					(bool)_terrainPainter.GetMeta("pick_height"))
				{
					_terrainPainter.SetMeta("pick_height", false);
					var hitPosInCells = GetPointedCellPosition(mb.Position, pCamera);
					if (hitPosInCells != null)
					{
						var h = _node.GetData().GetHeightAt((int)hitPosInCells.Value.X, (int)hitPosInCells.Value.Y);
						_logger.Debug($"Picking height {h}");
						_terrainPainter.SetFlattenHeight(h);
					}
				}
			}
		}

		var mouseMotionEvent = pEvent as InputEventMouseMotion;
		if (mouseMotionEvent != null)
		{
			var mm = mouseMotionEvent;
			var hitPosInCells = GetPointedCellPosition(mm.Position, pCamera);
			if (hitPosInCells != null)
			{
				_brushDecal.SetPosition(new Vector3(hitPosInCells.Value.X, 0, hitPosInCells.Value.Y));

				if (_mousePressed)
				{
					if (Input.IsMouseButtonPressed(MouseButton.Left))
					{
						_terrainPainter.PaintInput(hitPosInCells.Value, mm.Pressure, mm.ShiftPressed);
						capturedEvent = true;
					}
				}
			}

			_brushDecal.UpdateVisibility();
		}

		if (capturedEvent)
		{
			return (int)AfterGuiInput.Stop;
		}
		return (int)AfterGuiInput.Pass;
	}

	/// <summary>
	/// Called every frame to handle deferred painting operations.
	/// </summary>
	public override void _Process(double pDelta)
	{
		if (_node == null)
		{
			return;
		}

		var hasData = _node.GetData() != null;

		if (_pendingPaintCommit)
		{
			if (hasData)
			{
				if (!_terrainPainter.IsOperationPending())
				{
					_pendingPaintCommit = false;
					if (_terrainPainter.HasModifiedChunks())
					{
						_logger.Debug("Paint completed");
						var changes = _terrainPainter.Commit();
						PaintCompleted(changes);
					}
				}
			}
			else
			{
				_pendingPaintCommit = false;
			}
		}

		if (hasData != _terrainHadDataPreviousFrame)
		{
			_terrainHadDataPreviousFrame = hasData;
			UpdateToolbarMenuAvailability();
		}
	}

	private ImageTexture LoadIcon(string iconName)
	{
		return HTEditorUtil.LoadTexture($"res://addons/zylann.hterrain/tools/icons/icon_{iconName}.svg", _logger);
	}

	private Vector2? GetPointedCellPosition(Vector2 mousePosition, Camera3D camera)
	{
		var viewport = camera.GetViewport();
		var viewportContainer = (Control)viewport.GetParent();
		var screenPos = mousePosition * viewport.GetVisibleRect().Size / viewportContainer.Size;

		var origin = camera.ProjectRayOrigin(screenPos);
		var dir = camera.ProjectRayNormal(screenPos);

		var rayDistance = camera.Far * 1.2f;
		return _node.CellRaycast(origin, dir, rayDistance);
	}

	private static HTerrain GetTerrainFromObject(GodotObject pObject)
	{
		if (pObject != null && pObject is Node3D node3d)
		{
			if (!node3d.IsInsideTree())
			{
				return null;
			}
			if (node3d is HTerrain terrain)
			{
				return terrain;
			}
			if (node3d is HTerrainDetailLayer detailLayer && detailLayer.GetParent() is HTerrain parentTerrain)
			{
				return parentTerrain;
			}
		}
		return null;
	}

	private void UpdateBrushButtonsAvailability()
	{
		if (_node == null)
		{
			return;
		}
		if (_node.GetData() != null)
		{
			var data = _node.GetData();
			var hasDetails = data.GetMapCount(HTerrainData.ChannelDetail) > 0;

			var button = _toolbarBrushButtons[HTTerrainPainter.ModeDetail];
			if (hasDetails)
			{
				button.Disabled = false;
			}
			else
			{
				if (button.ButtonPressed)
				{
					SelectBrushMode(HTTerrainPainter.ModeRaise);
				}
				button.Disabled = true;
			}
		}
	}

	private void UpdateToolbarMenuAvailability()
	{
		var dataAvailable = _node != null && _node.GetData() != null;
		var popup = _menuButton.GetPopupMenu();
		for (int i = 0; i < popup.GetItemCount(); i++)
		{
			if (dataAvailable)
			{
				popup.SetItemDisabled(i, false);
				popup.SetItemTooltip(i, "");
			}
			else
			{
				popup.SetItemDisabled(i, true);
				popup.SetItemTooltip(i, "Terrain has no data");
			}
		}
	}

	private void PaintCompleted(Godot.Collections.Dictionary changes)
	{
		var timeBefore = Time.GetTicksMsec();

		var heightmapData = _node.GetData();
		if (heightmapData == null)
		{
			return;
		}

		var chunkPositions = (GodotArray)changes["chunk_positions"];
		if (chunkPositions.Count == 0)
		{
			return;
		}

		var changedMaps = (GodotArray)changes["maps"];

		var actionName = "Modify HTerrainData ";
		for (int i = 0; i < changedMaps.Count; i++)
		{
			var mm = (Godot.Collections.Dictionary)changedMaps[i];
			var mapDebugName = HTerrainData.GetMapDebugName((int)mm["map_type"], (int)mm["map_index"]);
			if (i > 0)
			{
				actionName += " and ";
			}
			actionName += mapDebugName;
		}

		var redoMaps = new GodotArray();
		var undoMaps = new GodotArray();
		var chunkSize = _terrainPainter.GetUndoChunkSize();

		foreach (Godot.Collections.Dictionary map in changedMaps)
		{
			foreach (var chunks in new GodotArray[] { (GodotArray)map["chunk_initial_datas"], (GodotArray)map["chunk_final_datas"] })
			{
				for (int i = 0; i < chunks.Count; i++)
				{
					var im = (Image)chunks[i];
					chunks[i] = _imageCache.SaveImage(im);
				}
			}

			var redoMap = new Godot.Collections.Dictionary
			{
				{ "map_type", map["map_type"] },
				{ "map_index", map["map_index"] },
				{ "chunks", map["chunk_final_datas"] }
			};
			redoMaps.Add(redoMap);

			var undoMap = new Godot.Collections.Dictionary
			{
				{ "map_type", map["map_type"] },
				{ "map_index", map["map_index"] },
				{ "chunks", map["chunk_initial_datas"] }
			};
			undoMaps.Add(undoMap);
		}

		var undoData = new Godot.Collections.Dictionary
		{
			{ "chunk_positions", chunkPositions },
			{ "chunk_size", chunkSize },
			{ "maps", undoMaps }
		};
		var redoData = new Godot.Collections.Dictionary
		{
			{ "chunk_positions", chunkPositions },
			{ "chunk_size", chunkSize },
			{ "maps", redoMaps }
		};

		var ur = GetUndoRedo();
		ur.CreateAction(actionName);
		ur.AddDoMethod(heightmapData, HTerrainData.MethodName.EditApplyUndo, redoData, _imageCache);
		ur.AddUndoMethod(heightmapData, HTerrainData.MethodName.EditApplyUndo, undoData, _imageCache);

		heightmapData.EditSetDisableApplyUndo(true);
		ur.CommitAction();
		heightmapData.EditSetDisableApplyUndo(false);

		var timeSpent = Time.GetTicksMsec() - timeBefore;
		_logger.Debug($"{actionName} | {chunkPositions.Count} chunks | {timeSpent} ms");
	}

	private void OnTerrainExitedScene()
	{
		_logger.Debug("HTerrain exited the scene");
		Edit(null);
	}

	private void OnMenuItemSelected(long pItemId)
	{
		_logger.Debug($"Menu item selected {pItemId}");

		switch ((int)pItemId)
		{
			case MenuImportMaps:
				_importDialog.PopupCentered();
				break;

			case MenuGenerate:
				_generatorDialog.PopupCentered();
				break;

			case MenuBakeGlobalmap:
				if (_node != null && _node.GetData() != null)
				{
					_globalmapBaker.Bake(_node);
				}
				break;

			case MenuResize:
				_resizeDialog.PopupCentered();
				break;

			case MenuUpdateEditorCollider:
				_node.UpdateCollider();
				break;

			case MenuGenerateMesh:
				if (_node != null && _node.GetData() != null)
				{
					_generateMeshDialog.PopupCentered();
				}
				break;

			case MenuExportHeightmap:
				if (_node != null && _node.GetData() != null)
				{
					_exportImageDialog.PopupCentered();
				}
				break;

			case MenuLookdev:
				// Submenu, no action
				break;

			case MenuDocumentation:
				OS.ShellOpen(DocumentationUrl);
				break;

			case MenuAbout:
				_aboutDialog.PopupCentered();
				break;
		}
	}

	private void OnLookdevMenuAboutToShow()
	{
		_lookdevMenu.Clear();
		_lookdevMenu.AddCheckItem("Disabled");
		_lookdevMenu.SetItemChecked(0, !_node.IsLookdevEnabled());
		_lookdevMenu.AddSeparator();

		var terrainData = _node.GetData();
		if (terrainData == null)
		{
			_lookdevMenu.AddItem("No terrain data");
			_lookdevMenu.SetItemDisabled(0, true);
		}
		else
		{
			for (int mapType = 0; mapType < HTerrainData.ChannelCount; mapType++)
			{
				var count = terrainData.GetMapCount(mapType);
				for (int mapIndex = 0; mapIndex < count; mapIndex++)
				{
					var mapName = HTerrainData.GetMapDebugName(mapType, mapIndex);
					var lookdevItemIndex = _lookdevMenu.GetItemCount();
					_lookdevMenu.AddItem(mapName, lookdevItemIndex);
					_lookdevMenu.SetItemMetadata(lookdevItemIndex, new Godot.Collections.Dictionary
					{
						{ "map_type", mapType },
						{ "map_index", mapIndex }
					});
				}
			}
		}
	}

	private void OnLookdevMenuIdPressed(long pId)
	{
		var meta = _lookdevMenu.GetItemMetadata((int)pId);
		if (meta == null)
		{
			_node.SetLookdevEnabled(false);
		}
		else
		{
			_node.SetLookdevEnabled(true);
			var data = _node.GetData();
			var metaDict = (Godot.Collections.Dictionary)meta;
			var mapTexture = data.GetTexture((int)metaDict["map_type"], (int)metaDict["map_index"]);
			_node.SetLookdevShaderParam("u_map", mapTexture);
		}
		_lookdevMenu.SetItemChecked(0, !_node.IsLookdevEnabled());
	}

	private void OnModeSelected(int pMode)
	{
		_logger.Debug($"On mode selected {pMode}");
		_terrainPainter.SetMode(pMode);
		_panel.SetBrushEditorDisplayMode(pMode);
	}

	private void OnTextureSelected(int pIndex)
	{
		SelectBrushMode(HTTerrainPainter.ModeSplat);
		_terrainPainter.SetTextureIndex(pIndex);
	}

	private void OnDetailSelected(int pIndex)
	{
		SelectBrushMode(HTTerrainPainter.ModeDetail);
		_terrainPainter.SetDetailIndex(pIndex);
	}

	private void SelectBrushMode(int pMode)
	{
		_toolbarBrushButtons[pMode].ButtonPressed = true;
		OnModeSelected(pMode);
	}

	private void OnGenerateMeshDialogGenerateSelected(int pLod)
	{
		var data = _node.GetData();
		if (data == null)
		{
			_logger.Error("Terrain has no data, cannot generate mesh");
			return;
		}
		var heightmap = data.GetImage(HTerrainData.ChannelHeight);
		var scale = _node.MapScale;
		var mesh = HTerrain.MesherMakeHeightmapMesh(heightmap, pLod, scale, _logger);
		var mi = new MeshInstance3D();
		mi.Name = $"{_node.Name}_FullMesh";
		mi.Mesh = mesh;
		mi.Transform = _node.Transform;
		_node.GetParent().AddChild(mi);
		mi.SetOwner(GDCompat.GetEditorInterface().GetEditedSceneRoot());
	}

	private void OnPermanentChangePerformed(string pMessage)
	{
		var data = _node.GetData();
		if (data == null)
		{
			_logger.Error("Terrain has no data, cannot mark it as changed");
			return;
		}
		var ur = GetUndoRedo();
		ur.CreateAction(pMessage);
		ur.AddDoMethod(data, HTerrainData.MethodName.DummyFunction);
		ur.CommitAction();
	}

	private void OnBrushSizeChanged(int pSize)
	{
		_brushDecal.SetSize(pSize);
	}

	private void OnPanelEditTexturePressed(int pIndex)
	{
		var ts = _node.GetTextureSet();
		_textureSetEditor.SetTextureSet(ts);
		_textureSetEditor.SelectSlot(pIndex);
		_textureSetEditor.PopupCentered();
	}

	private void OnTextureSetEditorImportSelected()
	{
		OpenTextureSetImportEditor();
	}

	private void OnPanelImportTexturesPressed()
	{
		OpenTextureSetImportEditor();
	}

	private void OpenTextureSetImportEditor()
	{
		var ts = _node.GetTextureSet();
		_textureSetImportEditor.SetTextureSet(ts);
		_textureSetImportEditor.PopupCentered();
	}

	private void ShowBrushEditorOverlay(
		float pMinSize,
		float pMaxSize,
		Color pWidgetColor,
		float pInitialValue,
		string pActionName,
		Action<float> pOnValueSelected
	)
	{
		RemoveOverlaySelector();

		if (_editorViewport == null)
		{
			return;
		}

		var selector = GD.Load<PackedScene>("res://addons/zylann.hterrain/tools/brush/brush_editor_overlay.tscn").Instantiate<HTBrushEditorOverlay>();
		GDCompat.GetEditorInterface().GetBaseControl().AddChild(selector);

		selector.MinValue = pMinSize;
		selector.MaxValue = pMaxSize;
		selector.SetOverlayName(pActionName);
		selector.SetBrushPreviewColor(pWidgetColor);
		selector.ApplyDpiScale(GDCompat.GetEditorInterface().GetEditorScale());
		selector.SetupStartPosition(_editorViewport.GetGlobalMousePosition(), pInitialValue);

		_overlaySelector = selector;

		selector.OnValueSelected += (value) =>
		{
			pOnValueSelected(value);
			RemoveOverlaySelector();
		};

		selector.OnCancel += () =>
		{
			RemoveOverlaySelector();
		};
	}

	private void RemoveOverlaySelector()
	{
		if (_overlaySelector != null)
		{
			_overlaySelector.QueueFree();
			_overlaySelector = null;
		}
	}

	private SubViewportContainer GetEditorViewportContainer()
	{
		var viewportContainer = (Control)GDCompat.GetEditorInterface().GetEditor3DViewport().GetParent().GetParent();
		var editorViewportContainer = viewportContainer.FindChildren("*", "SubViewportContainer", false, false);

		if (editorViewportContainer.Count == 0)
		{
			return null;
		}

		return editorViewportContainer[0] as SubViewportContainer;
	}
}
