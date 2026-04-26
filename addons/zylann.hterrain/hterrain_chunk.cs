using Godot;

/// <summary>
/// Represents a single terrain chunk rendered via the RenderingServer.
/// </summary>
[Tool]
public partial class HTerrainChunk : GodotObject
{
    public int CellOriginX { get; set; } = 0;
    public int CellOriginY { get; set; } = 0;

    protected bool _visible;
    protected bool _active;
    protected bool _pendingUpdate;

    protected Rid _meshInstance;
    // Keep a reference so the mesh RID isn't freed prematurely
    protected Mesh _mesh = null;

    /// <param name="pParent">The parent terrain node (HTerrain).</param>
    /// <param name="pCellX">X cell origin for this chunk.</param>
    /// <param name="pCellY">Y cell origin for this chunk.</param>
    /// <param name="pMaterial">Material to use for rendering.</param>
    public HTerrainChunk(Node3D pParent, int pCellX, int pCellY, Material pMaterial)
    {
        CellOriginX = pCellX;
        CellOriginY = pCellY;

        var rs = RenderingServer.Singleton;

        _meshInstance = rs.InstanceCreate();

        // Godot 4.4 introduced physics interpolation which breaks terrain chunks.
        // Disable it if the method is available.
        if (rs.HasMethod("instance_set_interpolated"))
        {
            rs.Call("instance_set_interpolated", _meshInstance, false);
        }

        if (pMaterial != null)
        {
            rs.InstanceGeometrySetMaterialOverride(_meshInstance, pMaterial.GetRid());
        }

        var world = pParent.GetWorld3D();
        if (world != null)
        {
            rs.InstanceSetScenario(_meshInstance, world.GetScenario());
        }

        _visible = true;
        rs.InstanceSetVisible(_meshInstance, _visible);
        _active = true;
        _pendingUpdate = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (_meshInstance != default && _meshInstance.IsValid)
        {
            RenderingServer.Singleton.FreeRid(_meshInstance);
            _meshInstance = default;
        }
        base.Dispose(disposing);
    }

    public bool IsActive() => _active;
    public void SetActive(bool a) => _active = a;

    public bool IsPendingUpdate() => _pendingUpdate;
    public void SetPendingUpdate(bool p) => _pendingUpdate = p;

    public virtual void EnterWorld(World3D world)
    {
        RenderingServer.Singleton.InstanceSetScenario(_meshInstance, world.GetScenario());
    }

    public virtual void ExitWorld()
    {
        RenderingServer.Singleton.InstanceSetScenario(_meshInstance, new Rid());
    }

    public virtual void ParentTransformChanged(Transform3D parentTransform)
    {
        var localTransform = new Transform3D(Basis.Identity, new Vector3(CellOriginX, 0, CellOriginY));
        var worldTransform = parentTransform * localTransform;
        RenderingServer.Singleton.InstanceSetTransform(_meshInstance, worldTransform);
    }

    public void SetMesh(Mesh mesh)
    {
        if (mesh == _mesh)
            return;
        RenderingServer.Singleton.InstanceSetBase(
            _meshInstance,
            mesh != null ? mesh.GetRid() : new Rid());
        _mesh = mesh;
    }

    public virtual void SetMaterial(Material material)
    {
        RenderingServer.Singleton.InstanceGeometrySetMaterialOverride(
            _meshInstance,
            material != null ? material.GetRid() : new Rid());
    }

    public virtual void SetVisible(bool visible)
    {
        RenderingServer.Singleton.InstanceSetVisible(_meshInstance, visible);
        _visible = visible;
    }

    public bool IsVisible() => _visible;

    public virtual void SetAabb(Aabb aabb)
    {
        RenderingServer.Singleton.InstanceSetCustomAabb(_meshInstance, aabb);
    }

    public virtual void SetRenderLayerMask(int mask)
    {
        RenderingServer.Singleton.InstanceSetLayerMask(_meshInstance, (uint)mask);
    }

    public virtual void SetCastShadowSetting(int setting)
    {
        RenderingServer.Singleton.InstanceGeometrySetCastShadowsSetting(
            _meshInstance,
            (RenderingServer.ShadowCastingSetting)setting);
    }
}