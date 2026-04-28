using Godot;
using System;

[Tool]
public partial class HTDecal : Node3D
{
	private HTDirectMeshInstance _meshInstance;
	private PlaneMesh _mesh;
	private ShaderMaterial _material = new ShaderMaterial();
	private HTerrain _terrain = null;

	public override void _EnterTree()
	{
		// Initialize resources when entering the tree
		_material.Shader = GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/decal.gdshader");
		_meshInstance = new HTDirectMeshInstance();
		_meshInstance.SetMaterial(_material);

		_mesh = new PlaneMesh();
		_meshInstance.SetMesh(_mesh);
	}

	public void SetSize(float size)
	{
		_mesh.Size = new Vector2(size, size);

		// Must line up to terrain vertex policy, so must apply an off-by-one.
		// If I don't do that, the brush will appear to wobble above the ground
		var ss = size - 1;

		// Adding extra subdivisions, notably for small brush sizes
		ss *= 4;

		// Don't subdivide too much
		while (ss > 50)
		{
			ss /= 2;
		}
		_mesh.SubdivideWidth = (int)ss;
		_mesh.SubdivideDepth = (int)ss;

		// Move decal closer to ground at small sizes, otherwise it looks off.
		// At larger sizes it needs to be further away because of Z-fighting and LOD imprecision.
		var distance = Mathf.Clamp(size / 50.0f, 0.1f, 1.0f);
		_material.SetShaderParameter("u_distance_from_ground", distance);
	}

	private void OnTerrainTransformChanged(Transform3D terrainGlobalTrans)
	{
		var inv = terrainGlobalTrans.AffineInverse();
		_material.SetShaderParameter("u_terrain_inverse_transform", inv);

		var normalBasis = terrainGlobalTrans.Basis.Inverse().Transposed();
		_material.SetShaderParameter("u_terrain_normal_basis", normalBasis);
	}

	public void SetTerrain(HTerrain terrain)
	{
		if (_terrain == terrain)
		{
			return;
		}

		if (_terrain != null)
		{
			_terrain.TransformChanged -= OnTerrainTransformChanged;
			_meshInstance.ExitWorld();
		}

		_terrain = terrain;

		if (_terrain != null)
		{
			_terrain.TransformChanged += OnTerrainTransformChanged;
			OnTerrainTransformChanged(_terrain.GetInternalTransform());
			_meshInstance.EnterWorld(_terrain.GetWorld3D());
		}

		UpdateVisibility();
	}

	public void SetPosition(Vector3 pLocalPos)
	{
		GDCompat.AssertMsg(_terrain != null, "Terrain must be set before setting position");
		GDCompat.AssertMsg(pLocalPos is Vector3, "Position must be Vector3");

		// Set custom AABB (in local cells) because the decal is displaced by shader
		var data = _terrain.GetData();
		if (data != null)
		{
			var r = _mesh.Size / 2;
			var aabb = data.GetRegionAabb(
				(int)(pLocalPos.X - r.X),
				(int)(pLocalPos.Z - r.Y),
				(int)(2 * r.X),
				(int)(2 * r.Y));
			aabb.Position = new Vector3(-r.X, aabb.Position.Y, -r.Y);
			_mesh.CustomAabb = aabb;
		}

		var trans = new Transform3D(Basis.Identity, pLocalPos);
		var terrainGt = _terrain.GetInternalTransform();
		trans = terrainGt * trans;
		_meshInstance.SetTransform(trans);
	}

	// This is called very often so it should be cheap
	public void UpdateVisibility()
	{
		var heightmap = GetHeightmap();
		if (heightmap == null)
		{
			// I do this for refcounting because heightmaps are large resources
			_material.SetShaderParameter("u_terrain_heightmap", new Godot.Variant()); //want this to be a Nil type, but there doesnt asppear to be a way to actually do that.
			_meshInstance.SetVisible(false);
		}
		else
		{
			_material.SetShaderParameter("u_terrain_heightmap", heightmap);
			_meshInstance.SetVisible(true);
		}
	}

	private ImageTexture GetHeightmap()
	{
		var terrain = _terrain;
		if (terrain == null)
		{
			return null;
		}
		var data = terrain.GetData();
		if (data == null)
		{
			return null;
		}
		return data.GetTexture(HTerrainData.CHANNEL_HEIGHT);
	}
}
