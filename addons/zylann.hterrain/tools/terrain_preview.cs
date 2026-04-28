using Godot;
using System;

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
		_viewport = GetNode<SubViewport>("Viewport");
		_meshInstance = GetNode<MeshInstance3D>("Viewport/MeshInstance");
		_camera = GetNode<Camera3D>("Viewport/Camera");
		_light = GetNode<DirectionalLight3D>("Viewport/DirectionalLight");

		_shader = GD.Load<Shader>("res://addons/zylann.hterrain/shaders/simple4_lite.gdshader");

		if (_seaOutline == null)
		{
			var mesh = HTUtil.CreateWirecubeMesh(new Color(0, 0.5f, 1));
			var mat2 = new StandardMaterial3D();
			mat2.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
			mat2.AlbedoColor = new Color(0, 0.5f, 1);

			var arrayMesh = mesh as ArrayMesh;
			if (arrayMesh != null)
			{
				arrayMesh.SurfaceSetMaterial(0, mat2);
			}

			_seaOutline = new MeshInstance3D();
			_seaOutline.Mesh = mesh;
			_viewport.AddChild(_seaOutline);
		}

		if (_seaPlane == null)
		{
			var mesh = new PlaneMesh();
			mesh.Size = new Vector2(1, 1);
			var mat2 = new StandardMaterial3D();
			mat2.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
			mat2.AlbedoColor = new Color(0, 0.5f, 1, 0.5f);
			mat2.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
			mesh.Material = mat2;
			_seaPlane = new MeshInstance3D();
			_seaPlane.Mesh = mesh;
			_seaPlane.Hide();
			_viewport.AddChild(_seaPlane);
		}
	}

	public void Setup(ImageTexture heightsTexture, ImageTexture normalsTexture)
	{
		var terrainSize = heightsTexture.GetWidth();
		var meshResolution = terrainSize / PreviewMeshLod;

		if (_meshResolution != meshResolution || !(_meshInstance.Mesh is ArrayMesh))
		{
			_meshResolution = meshResolution;
			var mesh = HTerrainMesher.MakeFlatChunk(
				_meshResolution, _meshResolution, PreviewMeshLod, 0);
			_meshInstance.Mesh = mesh;
			_defaultDistance = _meshInstance.GetAabb().Size.X;
			_distance = _defaultDistance;
			UpdateCamera();
		}

		var mat = _meshInstance.Mesh.SurfaceGetMaterial(0) as ShaderMaterial;

		if (mat == null)
		{
			mat = new ShaderMaterial();
			mat.Shader = _shader;
			_meshInstance.Mesh.SurfaceSetMaterial(0, mat);
		}

		mat.SetShaderParameter("u_terrain_heightmap", heightsTexture);
		mat.SetShaderParameter("u_terrain_normalmap", normalsTexture);
		mat.SetShaderParameter("u_terrain_inverse_transform", Transform3D.Identity);
		mat.SetShaderParameter("u_terrain_normal_basis", Basis.Identity);

		var aabb = _meshInstance.GetAabb();
		_seaOutline.Scale = aabb.Size;

		aabb = _meshInstance.GetAabb();
		_seaPlane.Scale = new Vector3(aabb.Size.X, 1, aabb.Size.Z);
		_seaPlane.Position = new Vector3(aabb.Size.X, 0, aabb.Size.Z) / 2.0f;
	}

	public void SetSeaVisible(bool visible)
	{
		_seaPlane.Visible = visible;
	}

	public void SetShadowsEnabled(bool enabled)
	{
		_light.ShadowEnabled = enabled;
	}

	private void UpdateCamera()
	{
		var aabb = _meshInstance.GetAabb();
		var target = aabb.Position + 0.5f * aabb.Size;
		var trans = Transform3D.Identity;
		trans.Basis = new Basis(
			new Quaternion(Vector3.Up, _yaw) * new Quaternion(Vector3.Right, _pitch)
		);
		var back = trans.Basis.Z;
		trans.Origin = target + back * _distance;
		_camera.Transform = trans;
	}

	public void Cleanup()
	{
		if (_meshInstance != null)
		{
			var mat = _meshInstance.Mesh.SurfaceGetMaterial(0) as ShaderMaterial;
			if (mat != null)
			{
				mat.SetShaderParameter("u_terrain_heightmap", null);
				mat.SetShaderParameter("u_terrain_normalmap", null);
			}
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (HTUtil.IsInEditedScene(this))
		{
			return;
		}

		var mm = @event as InputEventMouseMotion;
		if (mm != null)
		{
			if ((mm.ButtonMask & MouseButtonMask.Middle) != 0)
			{
				var d = 0.01f * mm.Relative;
				_yaw -= d.X;
				_pitch -= d.Y;
				UpdateCamera();
			}
			else
			{
				var rel = 0.01f * mm.Relative;
				// Align dragging to view rotation
				rel = -rel.Rotated(-_yaw);
				EmitSignal(SignalName.Dragged, rel, (ulong)mm.ButtonMask);
			}
			return;
		}

		var mb = @event as InputEventMouseButton;
		if (mb != null)
		{
			if (mb.Pressed)
			{
				var factor = 1.2f;
				var maxFactor = 10.0f;
				var minDistance = _defaultDistance / maxFactor;
				var maxDistance = _defaultDistance;

				// Zoom in/out
				if (mb.ButtonIndex == MouseButton.WheelDown)
				{
					_distance = Mathf.Clamp(_distance * factor, minDistance, maxDistance);
					UpdateCamera();
				}
				else if (mb.ButtonIndex == MouseButton.WheelUp)
				{
					_distance = Mathf.Clamp(_distance / factor, minDistance, maxDistance);
					UpdateCamera();
				}
			}
		}
	}

	public override void _ExitTree()
	{
		Cleanup();
	}
}
