using Godot;
using Godot.Collections;
using System.Collections.Generic;


[Tool]
public partial class HTGlobalmapBaker : Node
{
	private const int DefaultViewportSize = 512;

	[Signal]
	public delegate void ProgressNotifiedEventHandler(Dictionary info);

	[Signal]
	public delegate void PermanentChangePerformedEventHandler(string message);

	private HTerrain _terrain = null;
	private SubViewport _viewport = null;
	private int _viewportSize = DefaultViewportSize;
	private MeshInstance3D _plane = null;
	private Camera3D _camera = null;
	private List<Vector2> _sectors = new();
	private int _sectorIndex = 0;

	public override void _Ready()
	{
		SetProcess(false);
	}

	public void Bake(HTerrain terrain)
	{
		if (terrain == null)
			return;

		var data = terrain.GetData();
		if (data == null)
			return;

		_terrain = terrain;

		var terrainSize = data.GetResolution();

		if (_viewport == null)
		{
			SetupScene(terrainSize);
		}

		var cw = terrainSize / _viewportSize;
		var ch = terrainSize / _viewportSize;
		for (int y = 0; y < ch; y++)
		{
			for (int x = 0; x < cw; x++)
			{
				_sectors.Add(new Vector2(x, y));
			}
		}

		var mat = _plane.MaterialOverride as ShaderMaterial;
		_terrain.SetupGlobalmapMaterial(mat);

		_sectorIndex = 0;
		SetProcess(true);
	}

	private void SetupScene(int terrainSize)
	{
		if (_viewport != null)
			return;

		_viewportSize = DefaultViewportSize;
		while (_viewportSize > terrainSize)
		{
			_viewportSize /= 2;
		}

		_viewport = new SubViewport();
		_viewport.Size = new Vector2I(_viewportSize + 1, _viewportSize + 1);
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
		_viewport.RenderTargetClearMode = SubViewport.ClearMode.Always;
		_viewport.World3D = new World3D();
		_viewport.OwnWorld3D = true;
		_viewport.DebugDraw = Viewport.DebugDrawEnum.Unshaded;

		var mat = new ShaderMaterial();

		_plane = new MeshInstance3D();
		var planeRes = 4;
		_plane.Mesh = HTerrainMesher.MakeFlatChunk(planeRes, planeRes, _viewportSize / planeRes, 0);
		_plane.MaterialOverride = mat;
		_viewport.AddChild(_plane);

		_camera = new Camera3D();
		_camera.Projection = Camera3D.ProjectionType.Orthogonal;
		_camera.Size = _viewport.Size.X;
		_camera.Near = 0.1f;
		_camera.Far = 10.0f;
		_camera.Current = true;
		_camera.Rotation = new Vector3(Mathf.DegToRad(-90), 0, 0);
		_viewport.AddChild(_camera);

		AddChild(_viewport);
	}

	private void CleanupScene()
	{
		_viewport.QueueFree();
		_viewport = null;
		_plane    = null;
		_camera   = null;
	}

	public override void _Process(double unusedDelta)
	{
		if (!IsProcessing())
			return;

		if (_sectorIndex > 0)
			GrabImage(_sectors[_sectorIndex - 1]);

		if (_sectorIndex >= _sectors.Count)
		{
			SetProcess(false);
			Finish();
			EmitSignal(SignalName.ProgressNotified,
				new Godot.Collections.Dictionary { { "finished", true } });
		}
		else
		{
			SetupPass(_sectors[_sectorIndex]);
			ReportProgress();
			_sectorIndex++;
		}
	}

	private void ReportProgress()
	{
		var sector = _sectors[_sectorIndex];
		EmitSignal(SignalName.ProgressNotified,
			new Godot.Collections.Dictionary
			{
				{ "progress", (float)_sectorIndex / _sectors.Count },
				{ "message", $"Calculating sector ({sector.X}, {sector.Y})" }
			});
	}

	private void SetupPass(Vector2 sector)
	{
		// Note: we implicitly take off-by-one pixels into account
		var origin = sector * _viewportSize;
		var center = origin + 0.5f * (Vector2)_viewport.Size;

		_camera.Position = new Vector3(center.X, 2.0f, center.Y);
		_plane.Position  = new Vector3(origin.X, 0.0f, origin.Y);
	}

	private void GrabImage(Vector2 sector)
	{
		var src = _viewport.GetTexture().GetImage();

		GDCompat.Assert(_terrain != null);
		var data = _terrain.GetData();
		GDCompat.Assert(data != null);

		if (data.GetMapCount(HTerrainData.ChannelGlobalAlbedo) == 0)
			data.EditAddMap(HTerrainData.ChannelGlobalAlbedo);

		var dst = data.GetImage(HTerrainData.ChannelGlobalAlbedo);

		src.Convert(dst.GetFormat());
		var origin = new Vector2I((int)(sector.X * _viewportSize), (int)(sector.Y * _viewportSize));
		dst.BlitRect(src, new Rect2I(0, 0, src.GetWidth(), src.GetHeight()), origin);
	}

	private void Finish()
	{
		GDCompat.Assert(_terrain != null);
		var data = _terrain.GetData();
		GDCompat.Assert(data != null);

		var dst = data.GetImage(HTerrainData.ChannelGlobalAlbedo);
		data.NotifyRegionChange(
			new Rect2(0, 0, dst.GetWidth(), dst.GetHeight()),
			HTerrainData.ChannelGlobalAlbedo);

		EmitSignal(SignalName.PermanentChangePerformed, "Bake globalmap");
		CleanupScene();
		_terrain = null;
	}
}
