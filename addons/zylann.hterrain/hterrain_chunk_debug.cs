using Godot;

/// <summary>
/// Debug version of HTerrainChunk that renders a wireframe AABB cube for visual debugging.
/// </summary>
[Tool]
public partial class HTerrainChunkDebug : HTerrainChunk
{
    // HT_DirectMeshInstance equivalent – we use a raw RID approach for simplicity.
    private Rid _debugMeshInstance;
    private Aabb _aabb = new Aabb();
    private Transform3D _parentTransform = Transform3D.Identity;

    private const string DebugWirecubeMetaKey = "debug_wirecube_mesh";

    public HTerrainChunkDebug(Node3D pParent, int pCellX, int pCellY, Material pMaterial)
        : base(pParent, pCellX, pCellY, pMaterial)
    {
        // Retrieve or create the shared wireframe cube mesh
        Mesh wirecube;
        if (!pParent.HasMeta(DebugWirecubeMetaKey))
        {
            wirecube = CreateWirecubeMesh();
            var mat = new StandardMaterial3D();
            mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            wirecube.SurfaceSetMaterial(0, mat);
            pParent.SetMeta(DebugWirecubeMetaKey, wirecube);
        }
        else
        {
            wirecube = (Mesh)pParent.GetMeta(DebugWirecubeMetaKey);
        }

        // Create a standalone mesh instance for the debug cube
        _debugMeshInstance = RenderingServer.Singleton.InstanceCreate();
        RenderingServer.Singleton.InstanceSetBase(_debugMeshInstance, wirecube.GetRid());

        var world = pParent.GetWorld3D();
        if (world != null)
        {
            RenderingServer.Singleton.InstanceSetScenario(_debugMeshInstance, world.GetScenario());
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (_debugMeshInstance.IsValid)
        {
            RenderingServer.Singleton.FreeRid(_debugMeshInstance);
            _debugMeshInstance = default;
        }
        base.Dispose(disposing);
    }

    public override void EnterWorld(World3D world)
    {
        base.EnterWorld(world);
        RenderingServer.Singleton.InstanceSetScenario(_debugMeshInstance, world.GetScenario());
    }

    public override void ExitWorld()
    {
        base.ExitWorld();
        RenderingServer.Singleton.InstanceSetScenario(_debugMeshInstance, new Rid());
    }

    public override void ParentTransformChanged(Transform3D parentTransform)
    {
        base.ParentTransformChanged(parentTransform);
        _parentTransform = parentTransform;
        RenderingServer.Singleton.InstanceSetTransform(_debugMeshInstance, ComputeAabbTransform());
    }

    public override void SetVisible(bool visible)
    {
        base.SetVisible(visible);
        RenderingServer.Singleton.InstanceSetVisible(_debugMeshInstance, visible);
    }

    public override void SetAabb(Aabb aabb)
    {
        base.SetAabb(aabb);
        _aabb = aabb;
        RenderingServer.Singleton.InstanceSetTransform(_debugMeshInstance, ComputeAabbTransform());
    }

    private Transform3D ComputeAabbTransform()
    {
        var pos = new Vector3(CellOriginX, 0, CellOriginY);
        return _parentTransform * new Transform3D(new Basis(Quaternion.Identity).Scaled(_aabb.Size), pos + _aabb.Position);
    }

    // Creates a simple wireframe unit cube using an ArrayMesh with line primitives
    private static ArrayMesh CreateWirecubeMesh()
    {
        var verts = new Vector3[]
        {
            new(0,0,0), new(1,0,0), new(1,0,1), new(0,0,1),
            new(0,1,0), new(1,1,0), new(1,1,1), new(0,1,1)
        };

        var indices = new int[]
        {
            0,1, 1,2, 2,3, 3,0,  // bottom
            4,5, 5,6, 6,7, 7,4,  // top
            0,4, 1,5, 2,6, 3,7   // sides
        };

        var posArr = new Godot.Collections.Array();
        posArr.Resize((int)Mesh.ArrayType.Max);

        var positions = new Vector3[indices.Length];
        for (int i = 0; i < indices.Length; i++)
            positions[i] = verts[indices[i]];

        posArr[(int)Mesh.ArrayType.Vertex] = positions;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, posArr);
        return mesh;
    }
}