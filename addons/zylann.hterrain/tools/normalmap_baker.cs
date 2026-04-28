using Godot;
using Godot.Collections;

// Bakes normals asynchronously in the editor as the heightmap gets modified.
// It uses the heightmap texture to change the normalmap image, which is then uploaded like an edit.
// This is probably not a nice method GPU-wise, but it's way faster than GDScript.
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
		_viewport.Size = new Vector2I(ViewportSize + 2, ViewportSize + 2);
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateModeEnum.Disabled;
		_viewport.RenderTargetClearMode = SubViewport.ClearModeEnum.Always;
		// We only render 2D, but we don't want the parent world to interfere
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
		// TODO Workaround issue https://github.com/godotengine/godot/issues/24463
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
		int ntx = res / ViewportSize;
		int nty = res / ViewportSize;

		tmin.X = Mathf.Clamp(tmin.X, 0, ntx);
		tmin.Y = Mathf.Clamp(tmin.Y, 0, nty);
		tmax.X = Mathf.Clamp(tmax.X, 0, ntx);
		tmax.Y = Mathf.Clamp(tmax.Y, 0, nty);

		for (int y = (int)tmin.Y; y < (int)tmax.Y; y++)
		{
			for (int x = (int)tmin.X; x < (int)tmax.X; x++)
			{
				RequestTile(new Vector2(x, y));
			}
		}
	}

	public void RequestTile(Vector2 tpos)
	{
		if (_pendingTilesGrid.ContainsKey(tpos))
		{
			var state = (int)_pendingTilesGrid[tpos];
			if (state == StatePending)
				return;
		}
		_pendingTilesGrid[tpos] = StatePending;
		// push_front equivalent: insert at beginning
		_pendingTilesQueue.Insert(0, tpos);
		SetProcess(true);
	}

	public override void _Process(double unusedDelta)
	{
		// TODO because of https://github.com/godotengine/godot/issues/7894
		if (!IsProcessing())
			return;

		if (_processingTile.HasValue && _terrainData != null)
		{
			var src = _viewport.GetTexture().GetImage();
			var dst = _terrainData.GetImage(HTerrainData.ChannelNormal);

			src.Convert(dst.GetFormat());
			var pos = _processingTile.Value * ViewportSize;
			int w = src.GetWidth() - 1;
			int h = src.GetHeight() - 1;
			dst.BlitRect(src, new Rect2I(1, 1, w, h), new Vector2I((int)pos.X, (int)pos.Y));
			_terrainData.NotifyRegionChange(new Rect2(pos.X, pos.Y, w, h), HTerrainData.ChannelNormal);

			if (_pendingTilesGrid.ContainsKey(_processingTile.Value) &&
				(int)_pendingTilesGrid[_processingTile.Value] == StateProcessing)
			{
				_pendingTilesGrid.Remove(_processingTile.Value);
			}
			_processingTile = null;
		}

		if (_pendingTilesQueue.Count > 0)
		{
			// pop_back: get last element
			var lastIndex = _pendingTilesQueue.Count - 1;
			var tpos = (Vector2)_pendingTilesQueue[lastIndex];
			_pendingTilesQueue.RemoveAt(lastIndex);
			// The sprite will be much larger than the viewport due to the size of the heightmap.
			// We move it around so the part inside the viewport will correspond to the tile.
			_ci.Position = -ViewportSize * tpos + Vector2.One;
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateModeEnum.Once;
			_processingTile = tpos;
			_pendingTilesGrid[tpos] = StateProcessing;
		}
		else
		{
			SetProcess(false);
		}
	}

	public override void _ExitTree()
	{
		Cleanup();
	}

	private void Cleanup()
	{
		if (_ci != null)
		{
			_ci.QueueFree();
			_ci = null;
		}
		if (_viewport != null)
		{
			_viewport.QueueFree();
			_viewport = null;
		}
	}
}
