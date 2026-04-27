using Godot;

[Tool]
public partial class HTPanel : Control
{
	[Signal]
	public delegate void TextureSelectedEventHandler(int index);

	[Signal]
	public delegate void EditTexturePressedEventHandler(int index);

	[Signal]
	public delegate void ImportTexturesPressedEventHandler();

	[Signal]
	public delegate void DetailSelectedEventHandler(int index);

	[Signal]
	public delegate void DetailListChangedEventHandler();

	private Control _minimap;
	private Control _brushEditor;
	private Control _textureEditor;
	private HTDetailEditor _detailEditor;

	public override void _Ready()
	{
		_minimap = GetNode<Control>("HSplitContainer/HSplitContainer/MinimapContainer/Minimap");
		_brushEditor = GetNode<Control>("HSplitContainer/BrushEditor");
		_textureEditor = GetNode<Control>("HSplitContainer/HSplitContainer/HSplitContainer/TextureEditor");
		_detailEditor = GetNode<HTDetailEditor>("HSplitContainer/HSplitContainer/HSplitContainer/DetailEditor");
	}

	public void SetupDialogs(Control baseControl)
	{
		// _brushEditor.SetupDialogs(baseControl);
	}

	public void SetTerrain(object terrain)
	{
		// _minimap.SetTerrain(terrain);
		// _textureEditor.SetTerrain(terrain);
		// _detailEditor.SetTerrain(terrain);
	}

	public void SetUndoRedo(EditorUndoRedoManager undoManager)
	{
		// _detailEditor.SetUndoRedo(undoManager);
	}

	public void SetImageCache(object imageCache)
	{
		// _detailEditor.SetImageCache(imageCache);
	}

	public void SetCameraTransform(Transform3D camTransform)
	{
		// _minimap.SetCameraTransform(camTransform);
	}

	public void SetTerrainPainter(object terrainPainter)
	{
		// _brushEditor.SetTerrainPainter(terrainPainter);
	}

	private void OnTextureEditorTextureSelected(int index)
	{
		EmitSignal(SignalName.TextureSelected, index);
	}

	private void OnDetailEditorDetailSelected(int index)
	{
		EmitSignal(SignalName.DetailSelected, index);
	}

	public void SetBrushEditorDisplayMode(int mode)
	{
		// _brushEditor.SetDisplayMode(mode);
	}

	public void SetDetailLayerIndex(int index)
	{
		_detailEditor.SetLayerIndex(index);
	}

	private void OnDetailEditorDetailListChanged()
	{
		EmitSignal(SignalName.DetailListChanged);
	}

	private void OnTextureEditorImportPressed()
	{
		EmitSignal(SignalName.ImportTexturesPressed);
	}

	private void OnTextureEditorEditPressed(int index)
	{
		EmitSignal(SignalName.EditTexturePressed, index);
	}
}