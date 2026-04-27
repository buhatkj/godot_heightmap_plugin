using Godot;
using Godot.Collections;


[Tool]
public partial class HTNormalmapBaker : Node
{
	private const int ViewportSize = 64;
	private const int StatePending = 0;
	private const int StateProcessing = 1;

	private SubViewport _viewport = null;
	private Sprite2D _ci = null;
	private Dictionary _pendingTilesGrid = new();
	private Array _pendingTilesQueue = new();
	private Vector2? _processingTile = null;
	private HTerrainData _terrainData = null;

	public HTNormalmapBaker()
	{
		System.Diagnostics.Debug.Assert(ViewportSize <= HTerrainData.MinResolution);
		_viewport = new SubViewport();
		_viewport.Size = new Vector2(ViewportSize + 2, ViewportSize + 2);
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateModeEnum.Disabled;
		_viewport.RenderTargetClearMode = SubViewport.ClearModeEnum.Always;
		_viewport.World3D = new World3D();
		_viewport.OwnWorld3D = true;
		AddChild(_viewport);

		var mat = new ShaderMaterial();
		mat.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/bump2normal_tex.gdshader");

		_ci = new Sprite2D();
		_ci.Centered = false;
		_ci.Material = mat;
		_viewport.AddChild(_ci);

		SetProcess(false);
	}

	public void SetTerrainData(HTerrainData data)
	{
		if (data == _terrainData)
			return;

		_pendingTilesGrid.Clear();
		_pendingTilesQueue.Clear();
		_processingTile = null;
		_ci.Texture = null;
		SetProcess(false);

		if (data == null && _terrainData != null)
		{
			_terrainData.MapChanged -= OnTerrainDataMapChanged;
			_terrainData.ResolutionChanged -= OnTerrainDataResolutionChanged;
		}

		_terrainData = data;

		if (_terrainData != null)
		{
			_terrainData.MapChanged += OnTerrainDataMapChanged;
			_terrainData.ResolutionChanged += OnTerrainDataResolutionChanged;
			_ci.Texture = data.GetTexture(HTerrainData.ChannelHeight);
		}
	}

	private void OnTerrainDataMapChanged(int maptype, int index)
	{
		if (maptype == HTerrainData.ChannelHeight)
		{
			_ci.Texture = _terrainData.GetTexture(HTerrainData.ChannelHeight);
		}
	}

	private void OnTerrainDataResolutionChanged()
	{
		_ci.QueueRedraw();
	}

	public void RequestTilesInRegion(Vector2 minPos, Vector2 size)
	{
		if (!IsInsideTree())
			return;
		if (_terrainData == null)
			return;

		var res = _terrainData.GetResolution();

		minPos -= Vector2.One;
		var maxPos = minPos + size + Vector2.One;
		var tmin = (minPos / ViewportSize).Floor();
		var tmax = (maxPos / ViewportSize).Ceil();
		var ntx = res / ViewportSize;
		var nty = res / ViewportSize;
		tmin.X = Mathf.Clamp(tmin.X, 0, ntx);
		tmin.Y = Mathf.Clamp(tmin.Y, 0, nty);
		tmax.X = Mathf.Clamp(tmax.X, 0, ntx);
		tmax.Y = Mathf.Clamp(tmax.Y, 0, nty);

		for (int y = (int)tmin.Y; y < tmax.Y; y++)
		{