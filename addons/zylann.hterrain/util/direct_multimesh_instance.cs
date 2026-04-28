using Godot;


/// <summary>
/// Implementation of MultiMeshInstance which doesn't use the scene tree.
/// </summary>
[Tool]
public partial class HTDirectMultimeshInstance : GodotObject
{
	private Rid _multimeshInstance = default;

	public HTDirectMultimeshInstance()
	{
		_multimeshInstance = RenderingServer.Singleton.InstanceCreate();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationPredelete)
		{
			RenderingServer.Singleton.FreeRid(_multimeshInstance);
		}
	}

	public void SetWorld(World3D world)
	{
		RenderingServer.Singleton.InstanceSetScenario(
			_multimeshInstance, world != null ? world.GetScenario() : default);
	}

	public void SetVisible(bool visible)
	{
		RenderingServer.Singleton.InstanceSetVisible(_multimeshInstance, visible);
	}

	public void SetTransform(Transform3D trans)
	{
		RenderingServer.Singleton.InstanceSetTransform(_multimeshInstance, trans);
	}

	public void SetMultimesh(MultiMesh mm)
	{
		RenderingServer.Singleton.InstanceSetBase(_multimeshInstance, mm != null ? mm.GetRid() : default);
	}

	public void SetMaterialOverride(Material material)
	{
		RenderingServer.Singleton.InstanceGeometrySetMaterialOverride(
			_multimeshInstance, material != null ? material.GetRid() : default);
	}

	public void SetAabb(Aabb aabb)
	{
		RenderingServer.Singleton.InstanceSetCustomAabb(_multimeshInstance, aabb);
	}

	public void SetLayerMask(int mask)
	{
		RenderingServer.Singleton.InstanceSetLayerMask(_multimeshInstance, (uint)mask);
	}

	public void SetCastShadow(RenderingServer.ShadowCastingSetting castShadow)
	{
		RenderingServer.Singleton.InstanceGeometrySetCastShadowsSetting(
			_multimeshInstance, castShadow);
	}
}
