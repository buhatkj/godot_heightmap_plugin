using Godot;


/// <summary>
/// Implementation of MeshInstance which doesn't use the scene tree.
/// </summary>
[Tool]
public partial class HTDirectMeshInstance : GodotObject
{
	private Rid _meshInstance = default;
	// Need to keep a reference so that the mesh RID doesn't get freed
	private Mesh _mesh;

	public HTDirectMeshInstance()
	{
		var rs = RenderingServer.Singleton;
		_meshInstance = rs.InstanceCreate();
		rs.InstanceSetVisible(_meshInstance, true);
	}

	public override void _Notification(int what)
	{
		if (what == NotificationPredelete)
		{
			if (_meshInstance != default)
			{
				RenderingServer.Singleton.FreeRid(_meshInstance);
				_meshInstance = default;
			}
		}
	}

	public void EnterWorld(World3D world)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetScenario(_meshInstance, world.GetScenario());
	}

	public void ExitWorld()
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetScenario(_meshInstance, default);
	}

	public void SetWorld(World3D world)
	{
		if (world != null)
		{
			EnterWorld(world);
		}
		else
		{
			ExitWorld();
		}
	}

	public void SetTransform(Transform3D worldTransform)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetTransform(_meshInstance, worldTransform);
	}

	public void SetMesh(Mesh mesh)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetMesh(_meshInstance, mesh);
	}

	public void SetMaterial(Material material)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceGeometrySetMaterialOverride(
			_meshInstance, material != null ? material.GetRid() : default);
		// Hold reference to prevent GC
		_ = material;
	}

	public void SetVisible(bool visible)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetVisible(_meshInstance, visible);
	}

	public void SetAabb(Aabb aabb)
	{
		GDCompat.Assert(_meshInstance != default);
		RenderingServer.Singleton.InstanceSetCustomAabb(_meshInstance, aabb);
	}
}
