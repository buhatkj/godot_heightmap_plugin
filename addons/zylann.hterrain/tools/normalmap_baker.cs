D:\dev\github\godot_heightmap_plugin\addons\zylann.hterrain\tools\normalmap_baker.cs#L1-169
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

		for (int x = tmin.X; x < tmax.X; x++)
		{
			for (int y = tmin.Y; y < tmax.Y; y++)
			{
				var key = new Vector2(x, y);
				if (!_pendingTilesGrid.Has(key))
				{
					var tile = GetPendingTileData(key);
					_pendingTilesGrid[key] = tile;
					_pendingTilesQueue.Add(key);
				}
			}
		}

		if (_pendingTilesQueue.Count > 0)
		{
			var tile = _pendingTilesQueue.Pop();
			var key = (Vector2)tile;
			_processingTile = key;
			SetProcess(true);
			BakeTile(key);
		}
	}

	private Dictionary GetPendingTileData(Vector2 key)
	{
		var data = new Dictionary();
		var tile = _terrainData.GetTile(key);
		if (tile == null)
		{
			data["error"] = "Tile not available";
		}
		else
		{
			var res = _terrainData.GetResolution();
			data["tile"] = tile;
			data["resolution"] = res;
			data["x"] = key.X;
			data["y"] = key.Y;
		}
		return data;
	}

	private void BakeTile(Vector2 key)
	{
		_viewport.ProcessMode = SubViewport.ProcessModeEnum.Always;
		_ci.QueueFree();
		_ci = new Sprite2D();
		_ci.Centered = false;
		_ci.Size = new Vector2(ViewportSize + 2, ViewportSize + 2);
		_viewport.AddChild(_ci);

		var tile = GetPendingTileData(key)["tile"] as Dictionary;
		if (tile == null)
			return;

		var res = GetPendingTileData(key)["resolution"] as int;
		if (res == null)
			return;

		var x = GetPendingTileData(key)["x"] as int;
		var y = GetPendingTileData(key)["y"] as int;

		var terrainData = _terrainData;

		_viewport.World3D.Current = true;
		_viewport.World3D.GetWorld().Pause();

		var camera = new Camera3D();
		camera.Projection = Camera3D.ProjectionType.Perspective;
		camera.FOV = 50.0f;
		camera.Near = 0.1f;
		camera.Far = 1000.0f;
		camera.Current = true;
		camera.Rotation = new Vector3(Mathf.DegToRad(0), 0, 0);
		var pos = new Vector3(res / 2.0f, 0.0f, 0.0f);
		pos += new Vector3(x * res / 2.0f, y * res / 2.0f, 0.0f);
		camera.Current = pos;
		_viewport.World3D.AddChild(camera);

		var terrain = new Terrain();
		terrain.AddChannel(HTerrainData.ChannelHeight, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelBump, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelNormal, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelAlpha, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelRoughness, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelDetail, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelOcclusion, terrainData, false, false);
		terrain.AddChannel(HTerrainData.ChannelColor, terrainData, false, false);

		terrain.UpdateTransform();
		terrain.UpdateLighting(4, new Vector3(-0.6f, -0.4f, 0.1f), new Vector3(0.1f, 0.8f, 0.2f));

		var mesh = terrain.GenerateMesh();
		if (mesh == null)
		{
			_viewport.World3D.Pause();
			return;
		}

		var mat = new ShaderMaterial();
		mat.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/bump2normal_tex.gdshader");
		var normalTexture = new Texture2D(res, res, Texture2D.FlagsNormalMap, false, true);
		mat.SetTexture(0, normalTexture);

		_ci.Material = mat;
		_ci.Draw();

		_viewport.World3D.Pause();
		SetProcess(false);
		_ci.QueueFree();
		_ci = null;
	}

	public void SetProcess(bool process)
	{
		SetProcess(process);
	}

	public void ProcessFrame()
	{
		if (_processingTile == null || !_pendingTilesGrid.Has(_processingTile))
		{
			SetProcess(false);
			return;
		}

		var tile = _pendingTilesGrid[_processingTile];
		_processingTile = null;

		var x = GetPendingTileData(_processingTile)["x"] as int;
		var y = GetPendingTileData(_processingTile)["y"] as int;

		var key = new Vector2(x, y);
		_pendingTilesGrid[key]["normal"] = _ci.Texture;
	}

	public override void _Process(double delta)
	{
		if (_processingTile != null)
		{
			_process();
		}
		else
		{
			ProcessFrame();
		}
	}

	private void _process()
	{
		ProcessFrame();
	}

	private void _UpdateProcessingTile(Vector2 tile)
	{
		var key = tile;
		_processingTile = key;
	}

	private void _QueueBakeTile(Vector2 key)
	{
		var tile = GetPendingTileData(key);
		_pendingTilesGrid[key] = tile;
		_pendingTilesQueue.Add(key);

		if (_pendingTilesQueue.Count > 0)
		{
			var tileData = _pendingTilesQueue.Pop();
			_processingTile = tileData;
			BakeTile(tileData);
		}
	}

	private void _OnTerrainDataMapChanged(int maptype, int index)
	{
		if (maptype == HTerrainData.ChannelHeight)
		{
			var texture = _terrainData.GetTexture(HTerrainData.ChannelHeight);
			_ci.Texture = texture;
		}
	}

	private void _OnTerrainDataResolutionChanged()
	{
		_ci.QueueRedraw();
	}

	public override void _ExitTree()
	{
		Cleanup();
	}

	private void Cleanup()
	{
		if (_ci != null)
			_ci.QueueFree();
		_ci = null;

		if (_viewport != null)
			_viewport.QueueFree();
		_viewport = null;
	}
}
