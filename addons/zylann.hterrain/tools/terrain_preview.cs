godot_heightmap_plugin\addons\zylann.hterrain\tools\terrain_preview.cs#L1-58
using Godot;
using Godot.Shader;


[Tool]
public partial class HTTerrainPreview : SubViewportContainer
{
	private const int PreviewMeshLod = 2;

	[Signal]
	public delegate void DraggedEventHandler(Vector2 relative, ulong buttonMask);

	private SubViewport _viewport;
	private MeshInstance3D _meshInstance;
	private Camera3D _camera;
	private DirectionalLight3D _light;
	private Shader _shader;
	private float _yaw = 0.0f;
	private float _pitch = -Mathf.Pi / 6.0f;
	private float _distance = 0.0f;
	private float _defaultDistance = 0.0f;
	private MeshInstance3D _seaOutline = null;
	private MeshInstance3D _seaPlane = null;
	private int _meshResolution = 0;

	public override void _Ready()
	{
		if (_seaOutline == null)
		{
			var mesh = HTUtil.CreateWireframeCubeMesh();
			var mat2 = new StandardMaterial3D();
			mat2.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
			mat2.AlbedoColor = new Color(0, 0.5f, 1);
			mesh.SurfaceMaterials.Add(mat2);
			_seaOutline = new MeshInstance3D();
			_seaOutline.Mesh = mesh;
			_seaOutline.MaterialOverride = mat2;
			_seaOutline.CastShadows = false;
			_seaOutline.ReceivesShadows = false;
			AddChild(_seaOutline);
		}
	}

	public void SetupMeshInstance(HTerrainData data)
	{
		_defaultDistance = data.GetResolution() / 2.0f;

		var mesh = HTTerrainMesher.MakeChunk(
			data.GetWidth(),
			data.GetHeight(),
			data.GetResolution(),
			0
		);

		var mat = new ShaderMaterial();
		mat.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/heightmap_normal.gdshader");

		_meshInstance = new MeshInstance3D();
		_meshInstance.Mesh = mesh;
		_meshInstance.MaterialOverride = mat;
		_meshInstance.CastShadows = false;
		_meshInstance.ReceivesShadows = true;
		_meshInstance.Visible = false;
		_viewport.AddChild(_meshInstance);
	}

	public void SetupCamera(float yaw, float pitch, float distance)
	{
		_yaw = yaw;
		_pitch = pitch;
		_distance = distance;

		if (_camera == null)
		{
			_camera = new Camera3D();
			_camera.Projection = Camera3D.ProjectionType.Perspective;
			_camera.FOV = 50.0f;
			_camera.Near = 0.1f;
			_camera.Far = 1000.0f;
			_camera.Current = true;
			_viewport.AddChild(_camera);
		}

		float x = _defaultDistance * Mathf.Cos(_yaw) * Mathf.Sin(_pitch);
		float y = _defaultDistance * Mathf.Sin(_yaw) * Mathf.Sin(_pitch);
		float z = _defaultDistance * Mathf.Cos(_pitch);
		_camera.Current = new Vector3(x, y, z);
	}

	public void UpdateCamera()
	{
		if (_camera == null)
			return;

		float x = _defaultDistance * Mathf.Cos(_yaw) * Mathf.Sin(_pitch);
		float y = _defaultDistance * Mathf.Sin(_yaw) * Mathf.Sin(_pitch);
		float z = _defaultDistance * Mathf.Cos(_pitch);
		_camera.Current = new Vector3(x, y, z);
	}

	public void Render()
	{
		if (_viewport == null)
			return;

		_viewport.ProcessMode = SubViewport.ProcessModeEnum.Always;
	}

	public override void _Process(double delta)
	{
		_updateCamera();
	}

	private void _updateCamera()
	{
		if (_camera == null || _meshInstance == null)
			return;

		UpdateCamera();
	}

	public override void _ExitTree()
	{
		_viewport.ProcessMode = SubViewport.ProcessModeEnum.Default;
	}
}
