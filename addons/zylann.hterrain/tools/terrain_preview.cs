using Godot;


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
			mesh.Surface