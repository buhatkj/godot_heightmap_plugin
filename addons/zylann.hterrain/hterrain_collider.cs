using Godot;

/// <summary>
/// Manages the physics heightmap collider for an HTerrain node.
/// </summary>
[Tool]
public partial class HTerrainCollider : GodotObject
{
    private Rid _shapeRid;
    private Rid _bodyRid;
    private Transform3D _terrainTransform = Transform3D.Identity;
    private HTerrainData _terrainData = null;

    public HTerrainCollider(Node attachedNode, int initialLayer, int initialMask)
    {
        _shapeRid = PhysicsServer3D.Singleton.HeightmapShapeCreate();
        _bodyRid = PhysicsServer3D.Singleton.BodyCreate();
        PhysicsServer3D.Singleton.BodySetMode(_bodyRid, PhysicsServer3D.BodyMode.Static);

        PhysicsServer3D.Singleton.BodySetCollisionLayer(_bodyRid, (uint)initialLayer);
        PhysicsServer3D.Singleton.BodySetCollisionMask(_bodyRid, (uint)initialMask);

        // Workaround: disable ray picking
        PhysicsServer3D.Singleton.BodySetRayPickable(_bodyRid, false);

        // Assign dummy data so the shape is valid from the start
        var dummyData = new Godot.Collections.Dictionary
        {
            { "width",      2 },
            { "depth",      2 },
            { "heights",    new float[] { 0f, 0f, 0f, 0f } },
            { "min_height", -1f },
            { "max_height",  1f }
        };
        PhysicsServer3D.Singleton.ShapeSetData(_shapeRid, dummyData);

        PhysicsServer3D.Singleton.BodyAddShape(_bodyRid, _shapeRid);

        // Report collisions as coming from attachedNode
        PhysicsServer3D.Singleton.BodyAttachObjectInstanceId(_bodyRid, attachedNode.GetInstanceId());
    }

    protected override void Dispose(bool disposing)
    {
        if (_bodyRid.IsValid)
            PhysicsServer3D.Singleton.FreeRid(_bodyRid);
        // Shape must be freed after body to avoid a crash
        if (_shapeRid.IsValid)
            PhysicsServer3D.Singleton.FreeRid(_shapeRid);
        base.Dispose(disposing);
    }

    public void SetCollisionLayer(int layer)
    {
        PhysicsServer3D.Singleton.BodySetCollisionLayer(_bodyRid, (uint)layer);
    }

    public void SetCollisionMask(int mask)
    {
        PhysicsServer3D.Singleton.BodySetCollisionMask(_bodyRid, (uint)mask);
    }

    public void UpdatePhysicsMaterial(PhysicsMaterial physicsMaterial)
    {
        var ps = PhysicsServer3D.Singleton;
        if (physicsMaterial == null)
        {
            ps.BodySetParam(_bodyRid, PhysicsServer3D.BodyParameter.Bounce,   0f);
            ps.BodySetParam(_bodyRid, PhysicsServer3D.BodyParameter.Friction, 1f);
        }
        else
        {
            float bounce = physicsMaterial.Bounce;
            if (physicsMaterial.Absorbent)
                bounce = -bounce;
            ps.BodySetParam(_bodyRid, PhysicsServer3D.BodyParameter.Bounce, bounce);

            float friction = physicsMaterial.Friction;
            if (physicsMaterial.Rough)
                friction = -friction;
            ps.BodySetParam(_bodyRid, PhysicsServer3D.BodyParameter.Friction, friction);
        }
    }

    public void SetTransform(Transform3D transform)
    {
        _terrainTransform = transform;
        UpdateTransform();
    }

    public void SetWorld(World3D world)
    {
        var space = world != null ? world.GetSpace() : new Rid();
        PhysicsServer3D.Singleton.BodySetSpace(_bodyRid, space);
    }

    public void CreateFromTerrainData(HTerrainData terrainData)
    {
        _terrainData = terrainData;

        var aabb   = terrainData.GetAabb();
        var shapeData = new Godot.Collections.Dictionary
        {
            { "width",      terrainData.GetResolution() },
            { "depth",      terrainData.GetResolution() },
            { "heights",    terrainData.GetAllHeights() },
            { "min_height", aabb.Position.Y },
            { "max_height", aabb.End.Y }
        };

        PhysicsServer3D.Singleton.ShapeSetData(_shapeRid, shapeData);
        UpdateTransform();
    }

    private void UpdateTransform()
    {
        if (_terrainData == null)
            return;

        int width = _terrainData.GetResolution();
        int depth = _terrainData.GetResolution();

        var centerOffset = new Transform3D(Basis.Identity,
            0.5f * new Vector3(width - 1, 0, depth - 1));

        var trans = _terrainTransform * centerOffset;

        PhysicsServer3D.Singleton.BodySetState(
            _bodyRid,
            PhysicsServer3D.BodyState.Transform,
            trans);
    }
}