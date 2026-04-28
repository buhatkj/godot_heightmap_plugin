using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Child node of HTerrain that renders ground detail instances (grass, rocks, etc.)
/// using a MultiMesh scattered across the terrain's detail map.
/// </summary>
[Tool]
public partial class HTerrainDetailLayer : Node3D
{
    // ── Constants ──────────────────────────────────────────────────────────────
    public const int   ChunkSize          = 32;
    public const string DefaultShaderPath = "res://addons/zylann.hterrain/shaders/detail.gdshader";
    public const string DefaultMeshPath   = "res://addons/zylann.hterrain/models/grass_quad.obj";
    public const bool  Debug              = false;

    private static readonly System.Collections.Generic.HashSet<string> _apiShaderParams = new()
    {
        "u_terrain_heightmap", "u_terrain_detailmap", "u_terrain_normalmap",
        "u_terrain_globalmap", "u_terrain_inverse_transform", "u_terrain_normal_basis",
        "u_albedo_alpha", "u_view_distance", "u_ambient_wind"
    };

    // ── Exported properties ────────────────────────────────────────────────────
    [Export] public int LayerIndex
    {
        get => _layerIndex;
        set
        {
            if (_layerIndex == value) return;
            _layerIndex = value;
            if (IsInsideTree())
            {
                InternalUpdateMaterial();
                UpdateConfigurationWarnings();
            }
        }
    }
    private int _layerIndex = 0;

    [Export] public ImageTexture Texture
    {
        get => _texture;
        set { _texture = value; _material?.SetShaderParameter("u_albedo_alpha", value); }
    }
    private ImageTexture _texture;

    [Export(PropertyHint.Range, "1.0,500.0")] public float ViewDistance
    {
        get => _viewDistance;
        set
        {
            float v = Mathf.Max(value, 1f);
            if (_viewDistance == v) return;
            _viewDistance = v;
            if (IsInsideTree()) InternalUpdateMaterial();
        }
    }
    private float _viewDistance = 100f;

    [Export] public Shader CustomShader
    {
        get => _customShader;
        set
        {
            if (_customShader == value) return;
            if (_customShader != null && Engine.IsEditorHint())
                _customShader.Changed -= OnCustomShaderChanged;
            _customShader = value;
            if (_customShader == null)
                _material.Shader = GD.Load<Shader>(DefaultShaderPath);
            else
            {
                _material.Shader = _customShader;
                if (Engine.IsEditorHint())
                {
                    if (_customShader.Code == "")
                        _customShader.Code = _defaultShader.Code;
                    _customShader.Changed += OnCustomShaderChanged;
                    NotifyPropertyListChanged();
                }
            }
        }
    }
    private Shader _customShader;

    [Export(PropertyHint.Range, "0,10")] public float Density
    {
        get => _density;
        set
        {
            float v = Mathf.Clamp(value, 0f, 10f);
            if (v == _density) return;
            _density = v;
            _multimeshNeedRegen = true;
        }
    }
    private float _density = 4f;

    [Export] public int FixedSeed
    {
        get => _fixedSeed;
        set { if (value == _fixedSeed) return; _fixedSeed = value; _multimeshNeedRegen = true; }
    }
    private int _fixedSeed = 0;

    [Export] public bool FixedSeedEnabled
    {
        get => _fixedSeedEnabled;
        set { if (value == _fixedSeedEnabled) return; _fixedSeedEnabled = value; _multimeshNeedRegen = true; }
    }
    private bool _fixedSeedEnabled = false;

    [Export] public Mesh InstanceMesh
    {
        get => _instanceMesh;
        set
        {
            if (value == _instanceMesh) return;
            _instanceMesh = value;
            _multimesh.Mesh = GetUsedMesh();
        }
    }
    private Mesh _instanceMesh;

    [Export(PropertyHint.Layers3DRender)] public int RenderLayers
    {
        get => _renderLayers;
        set
        {
            _renderLayers = value;
            foreach (var chunk in _chunks.Values)
                chunk.Mmi.SetLayerMask(value);
        }
    }
    private int _renderLayers = 1;

    [Export(PropertyHint.Enum, "Off,On,DoubleSided,ShadowsOnly")] public int CastShadow
    {
        get => _castShadow;
        set
        {
            if (value == _castShadow) return;
            _castShadow = value;
            foreach (var chunk in _chunks.Values)
                chunk.Mmi.SetCastShadow((GeometryInstance3D.ShadowCastingSetting)value);
        }
    }
    private int _castShadow = (int)GeometryInstance3D.ShadowCastingSetting.On;

    // ── Inner type ─────────────────────────────────────────────────────────────
    private class HtDetailChunk
    {
        public DirectMultiMeshInstance Mmi;
        public bool PendingUpdate     = false;
        public bool PendingAabbUpdate = false;
    }

    // Very thin wrapper around a MultiMeshInstance using raw RIDs
    private class DirectMultiMeshInstance
    {
        private Rid _instance;
        private Rid _mmRid;

        public DirectMultiMeshInstance()
        {
            _instance = RenderingServer.Singleton.InstanceCreate();
        }

        public void SetWorld(World3D world)
        {
            RenderingServer.Singleton.InstanceSetScenario(
                _instance, world != null ? world.GetScenario() : new Rid());
        }

        public void SetMultimesh(MultiMesh mm)
        {
            _mmRid = mm.GetRid();
            RenderingServer.Singleton.InstanceSetBase(_instance, _mmRid);
        }

        public void SetMaterialOverride(Material mat)
        {
            RenderingServer.Singleton.InstanceGeometrySetMaterialOverride(
                _instance, mat != null ? mat.GetRid() : new Rid());
        }

        public void SetTransform(Transform3D t)
            => RenderingServer.Singleton.InstanceSetTransform(_instance, t);

        public void SetAabb(Aabb aabb)
            => RenderingServer.Singleton.InstanceSetCustomAabb(_instance, aabb);

        public void SetLayerMask(int mask)
            => RenderingServer.Singleton.InstanceSetLayerMask(_instance, (uint)mask);

        public void SetCastShadow(GeometryInstance3D.ShadowCastingSetting s)
            => RenderingServer.Singleton.InstanceGeometrySetCastShadowsSetting(
                _instance, (RenderingServer.ShadowCastingSetting)s);

        public void SetVisible(bool v)
            => RenderingServer.Singleton.InstanceSetVisible(_instance, v);

        public void Free()
        {
            if (_instance.IsValid) RenderingServer.Singleton.FreeRid(_instance);
            _instance = default;
        }
    }

    // ── State ──────────────────────────────────────────────────────────────────
    private ShaderMaterial _material;
    private Shader _defaultShader;

    private Dictionary<Vector2I, HtDetailChunk> _chunks = new();
    private List<DirectMultiMeshInstance>        _pool   = new();

    private MultiMesh _multimesh;
    private bool      _multimeshNeedRegen = true;
    private float     _ambientWindTime    = 0f;

    private Vector3I  _prevFrameCmin = Vector3I.Zero;
    private Vector3I  _prevFrameCmax = Vector3I.Zero;
    private List<Vector2I> _pendingChunkUpdates = new();
    private bool      _forceChunkUpdatesNextFrame = false;

    // ── Lifecycle ──────────────────────────────────────────────────────────────
    public override void _Ready()
    {
        _defaultShader = GD.Load<Shader>(DefaultShaderPath);
        _material      = new ShaderMaterial();
        _material.Shader = _defaultShader;

        _multimesh = new MultiMesh();
        _multimesh.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        _multimesh.UseColors       = true;
    }

    public override void _EnterTree()
    {
        var terrain = GetTerrain();
        if (terrain != null)
        {
            terrain.Connect("transform_changed", Callable.From<Transform3D>(OnTerrainTransformChanged));
            terrain.InternalAddDetailLayer(this);
        }
        InternalUpdateMaterial();
    }

    public override void _ExitTree()
    {
        var terrain = GetTerrain();
        if (terrain != null)
        {
            terrain.Disconnect("transform_changed", Callable.From<Transform3D>(OnTerrainTransformChanged));
            terrain.InternalRemoveDetailLayer(this);
        }
        InternalUpdateMaterial();
        foreach (var k in new List<Vector2I>(_chunks.Keys))
            RecycleChunk(k);
        _chunks.Clear();
    }

    public override void _Notification(int what)
    {
        switch ((long)what)
        {
            case NotificationEnterWorld:
                SetWorldInternal(GetWorld3D());
                break;
            case NotificationExitWorld:
                SetWorldInternal(null);
                break;
            case NotificationVisibilityChanged:
                SetVisibleInternal(IsVisibleInTree());
                break;
            case NotificationPredelete:
                _chunks.Clear();
                _pool.Clear();
                break;
        }
    }

    // ── Public API (compat) ────────────────────────────────────────────────────
    public void SetTexture(ImageTexture tex)  => Texture = tex;
    public ImageTexture GetTexture()          => Texture;
    public void SetLayerIndex(int v)       => LayerIndex = v;
    public int  GetLayerIndex()            => LayerIndex;
    public void SetViewDistance(float v)   => ViewDistance = v;
    public float GetViewDistance()         => ViewDistance;
    public void SetCustomShader(Shader s)  => CustomShader = s;
    public Shader GetCustomShader()        => CustomShader;
    public void SetInstanceMesh(Mesh m)    => InstanceMesh = m;
    public Mesh  GetInstanceMesh()         => InstanceMesh;
    public void SetRenderLayerMask(int m)  => RenderLayers = m;
    public int  GetRenderLayerMask()       => RenderLayers;
    public void SetDensity(float v)        => Density = v;
    public float GetDensity()              => Density;
    public void SetCastShadowOption(int o) => CastShadow = o;
    public int  GetCastShadowOption()      => CastShadow;

    public Variant GetShaderParam(string paramName)
        => _material.GetShaderParameter(paramName);

    public void SetShaderParam(string paramName, Variant v)
        => _material.SetShaderParameter(paramName, v);

    public void UpdateMaterial() => InternalUpdateMaterial();

    public bool IsLayerIndexValid()
    {
        var terrain = GetTerrain();
        if (terrain == null) return false;
        var data = terrain.GetData();
        if (data == null) return false;
        return _layerIndex >= 0 && _layerIndex < data.GetMapCount(HTerrainData.ChannelDetail);
    }

    public override string[] _GetConfigurationWarnings()
    {
        var warnings = new List<string>();
        var terrain  = GetTerrain();
        if (terrain == null)
        {
            warnings.Add("This node must be a child of an HTerrain node");
            return warnings.ToArray();
        }
        var data = terrain.GetData();
        if (data == null)           { warnings.Add("The terrain has no data"); return warnings.ToArray(); }
        if (data.GetMapCount(HTerrainData.ChannelDetail) == 0)
            warnings.Add("The terrain does not have any detail map");
        else if (_layerIndex < 0 || _layerIndex >= data.GetMapCount(HTerrainData.ChannelDetail))
            warnings.Add("Layer index is out of bounds");
        return warnings.ToArray();
    }

    // ── Process ────────────────────────────────────────────────────────────────
    public void Process(float delta, Vector3 viewerPos)
    {
        var terrain = GetTerrain();
        if (terrain == null) return;

        if (_multimeshNeedRegen)
        {
            RegenMultimesh();
            _multimeshNeedRegen = false;
            foreach (var chunk in _chunks.Values)
                chunk.Mmi.SetMultimesh(_multimesh);
        }

        var terrainTransformNoScale = terrain.GetInternalTransformUnscaled();
        var localViewerPos = terrainTransformNoScale.AffineInverse() * viewerPos;

        var viewerCpos = new Vector3I((int)(localViewerPos.X / ChunkSize), 0, (int)(localViewerPos.Z / ChunkSize));
        int cr = (int)_viewDistance / ChunkSize + 1;
        var cmin = viewerCpos - new Vector3I(cr, cr, cr);
        var cmax = viewerCpos + new Vector3I(cr, cr, cr);

        var terrainData  = terrain.GetData();
        var mapRes       = terrainData.GetResolution();
        var mapScale     = terrain.MapScale;

        var numChunks = new Vector2I(
            (int)(mapRes * mapScale.X) / ChunkSize,
            (int)(mapRes * mapScale.Z) / ChunkSize);

        cmin.X = Mathf.Clamp(cmin.X, 0, numChunks.X);
        cmin.Z = Mathf.Clamp(cmin.Z, 0, numChunks.Y);
        cmax.X = Mathf.Clamp(cmax.X, 0, numChunks.X);
        cmax.Z = Mathf.Clamp(cmax.Z, 0, numChunks.Y);

        if (cmin != _prevFrameCmin || cmax != _prevFrameCmax || _forceChunkUpdatesNextFrame)
        {
            _forceChunkUpdatesNextFrame = false;

            for (int cz = cmin.Z; cz < cmax.Z; cz++)
            {
                for (int cx = cmin.X; cx < cmax.X; cx++)
                {
                    var cpos = new Vector2I(cx, cz);
                    if (_chunks.ContainsKey(cpos)) continue;
                    var aabb = GetChunkAabb(terrain, new Vector3(cx, 0, cz) * ChunkSize);
                    float d  = GetApproxDistanceToChunkAabb(aabb, localViewerPos);
                    if (d < _viewDistance)
                        LoadChunk(terrainTransformNoScale, cx, cz, aabb);
                }
            }

            foreach (var k in _chunks.Keys)
            {
                var chunk = _chunks[k];
                if (!chunk.PendingUpdate)
                {
                    chunk.PendingUpdate = true;
                    _pendingChunkUpdates.Add(k);
                }
            }
        }

        ProcessPendingUpdates(terrain, localViewerPos);

        float awFreq = 1f + 3f * terrain.AmbientWind;
        _ambientWindTime += delta * awFreq;
        _material.SetShaderParameter("u_ambient_wind", GetAmbientWindParams());

        _prevFrameCmin = cmin;
        _prevFrameCmax = cmax;
    }

    public void OnHeightmapRegionChanged(Rect2I rect)
    {
        _forceChunkUpdatesNextFrame = true;
        var cminV = rect.Position / ChunkSize;
        var cmaxV = new Vector2I(
            CeilDiv(rect.End.X, ChunkSize),
            CeilDiv(rect.End.Y, ChunkSize));

        for (int cz = cminV.Y; cz < cmaxV.Y; cz++)
        {
            for (int cx = cminV.X; cx < cmaxV.X; cx++)
            {
                var cpos = new Vector2I(cx, cz);
                if (_chunks.TryGetValue(cpos, out var chunk) && !chunk.PendingUpdate)
                {
                    chunk.PendingUpdate     = true;
                    chunk.PendingAabbUpdate = true;
                    _pendingChunkUpdates.Add(cpos);
                }
            }
        }
    }

    public void OnHeightmapResolutionChanged() => ResetChunks();

    // ── Private helpers ────────────────────────────────────────────────────────
    private HTerrain GetTerrain()
    {
        if (!IsInsideTree()) return null;
        return GetParent() as HTerrain;
    }

    private void SetVisibleInternal(bool v)
    {
        foreach (var chunk in _chunks.Values)
            chunk.Mmi.SetVisible(v);
    }

    private void SetWorldInternal(World3D w)
    {
        foreach (var chunk in _chunks.Values)
            chunk.Mmi.SetWorld(w);
    }

    private void OnTerrainTransformChanged(Transform3D gt)
    {
        InternalUpdateMaterial();
        var terrain = GetTerrain();
        if (terrain == null) return;
        var tt = terrain.GetInternalTransformUnscaled();
        foreach (var kv in _chunks)
        {
            var k     = kv.Key;
            var chunk = kv.Value;
            var aabb  = GetChunkAabb(terrain, new Vector3(k.X * ChunkSize, 0, k.Y * ChunkSize));
            aabb.Position = new Vector3(0, aabb.Position.Y, 0);
            chunk.Mmi.SetAabb(aabb);
            chunk.Mmi.SetTransform(GetChunkTransform(tt, k.X, k.Y));
        }
    }

    private void InternalUpdateMaterial()
    {
        var terrain = GetTerrain();
        var it      = Transform3D.Identity;
        var normalBasis = Basis.Identity;

        if (terrain != null)
        {
            var gt = terrain.GetInternalTransform();
            it     = gt.AffineInverse();
            normalBasis = new Basis(Vector3.One / terrain.MapScale).Inverse().Transposed();
        }

        _material.SetShaderParameter("u_terrain_inverse_transform", it);
        _material.SetShaderParameter("u_terrain_normal_basis", normalBasis);
        _material.SetShaderParameter("u_albedo_alpha",   _texture);
        _material.SetShaderParameter("u_view_distance",  _viewDistance);
        _material.SetShaderParameter("u_ambient_wind",   GetAmbientWindParams());

        ImageTexture heightTex = null, normalTex = null, detailTex = null, globalTex = null;
        var data = terrain?.GetData();
        if (data != null && !data.IsLocked())
        {
            heightTex = data.GetTexture(HTerrainData.ChannelHeight);
            normalTex = data.GetTexture(HTerrainData.ChannelNormal);
            if (_layerIndex < data.GetMapCount(HTerrainData.ChannelDetail))
                detailTex = data.GetTexture(HTerrainData.ChannelDetail, _layerIndex);
            if (data.GetMapCount(HTerrainData.ChannelGlobalAlbedo) > 0)
                globalTex = data.GetTexture(HTerrainData.ChannelGlobalAlbedo);
        }

        _material.SetShaderParameter("u_terrain_heightmap", heightTex);
        _material.SetShaderParameter("u_terrain_detailmap", detailTex);
        _material.SetShaderParameter("u_terrain_normalmap", normalTex);
        _material.SetShaderParameter("u_terrain_globalmap", globalTex);
    }

    private Vector2 GetAmbientWindParams()
    {
        float aw = GetTerrain()?.AmbientWind ?? 0f;
        return new Vector2(aw, _ambientWindTime);
    }

    private Mesh GetUsedMesh()
    {
        if (_instanceMesh != null) return _instanceMesh;
        return GD.Load<Mesh>(DefaultMeshPath);
    }

    private void RegenMultimesh()
    {
        var rng = new RandomNumberGenerator();
        if (_fixedSeedEnabled) rng.Seed = (ulong)_fixedSeed;
        else rng.Randomize();
        GenerateMultimesh(ChunkSize, _density, GetUsedMesh(), _multimesh, rng);
    }

    private static void GenerateMultimesh(int resolution, float density, Mesh mesh,
        MultiMesh multimesh, RandomNumberGenerator rng)
    {
        float posRand   = 0.5f;
        float scaleRand = 0f;

        int cellCount        = resolution * resolution;
        int idensity         = (int)density;
        int randomInstCount  = (int)(cellCount * (density - Mathf.Floor(density)));
        int totalInstCount   = cellCount * idensity + randomInstCount;

        multimesh.InstanceCount = totalInstCount;
        multimesh.Mesh          = mesh;

        int i = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                for (int j = 0; j < idensity; j++)
                {
                    var pos = new Vector3(x, 0, z);
                    pos.X += rng.RandfRange(-posRand, posRand);
                    pos.Z += rng.RandfRange(-posRand, posRand);
                    multimesh.SetInstanceColor(i, Colors.White);
                    multimesh.SetInstanceTransform(i,
                        new Transform3D(GetRandomInstanceBasis(scaleRand, rng), pos));
                    i++;
                }
            }
        }

        for (int j = 0; j < randomInstCount; j++)
        {
            var pos = new Vector3(rng.RandfRange(0, resolution), 0, rng.RandfRange(0, resolution));
            multimesh.SetInstanceColor(i, Colors.White);
            multimesh.SetInstanceTransform(i,
                new Transform3D(GetRandomInstanceBasis(scaleRand, rng), pos));
            i++;
        }
    }

    private static Basis GetRandomInstanceBasis(float scaleRandomness, RandomNumberGenerator rng)
    {
        float sr    = rng.RandfRange(0, scaleRandomness);
        float s     = 1f + (sr * sr * sr * sr * sr) * 50f;
        var basis   = Basis.Identity.Scaled(new Vector3(1, s, 1));
        basis       = basis.Rotated(Vector3.Up, rng.RandfRange(0, Mathf.Pi));
        return basis;
    }

    private void LoadChunk(Transform3D terrainTransform, int cx, int cz, Aabb aabb)
    {
        aabb.Position = new Vector3(0, aabb.Position.Y, 0);

        DirectMultiMeshInstance mmi;
        if (_pool.Count > 0)
        {
            mmi = _pool[^1];
            _pool.RemoveAt(_pool.Count - 1);
        }
        else
        {
            mmi = new DirectMultiMeshInstance();
            mmi.SetWorld(GetWorld3D());
            mmi.SetMultimesh(_multimesh);
        }

        var trans = GetChunkTransform(terrainTransform, cx, cz);
        mmi.SetMaterialOverride(_material);
        mmi.SetTransform(trans);
        mmi.SetAabb(aabb);
        mmi.SetLayerMask(_renderLayers);
        mmi.SetCastShadow((GeometryInstance3D.ShadowCastingSetting)_castShadow);
        mmi.SetVisible(Visible);

        var chunk = new HtDetailChunk { Mmi = mmi };
        _chunks[new Vector2I(cx, cz)] = chunk;
    }

    private void RecycleChunk(Vector2I cpos)
    {
        var chunk = _chunks[cpos];
        _chunks.Remove(cpos);
        chunk.Mmi.SetVisible(false);
        _pool.Add(chunk.Mmi);
    }

    private void ResetChunks()
    {
        foreach (var k in new List<Vector2I>(_chunks.Keys))
            RecycleChunk(k);
        _prevFrameCmin = Vector3I.Zero;
        _prevFrameCmax = Vector3I.Zero;
        _pendingChunkUpdates.Clear();
    }

    private void ProcessPendingUpdates(HTerrain terrain, Vector3 localViewerPos)
    {
        ulong budget   = 1000;
        ulong timeBef  = Time.GetTicksUsec();

        while (_pendingChunkUpdates.Count > 0)
        {
            var cpos  = _pendingChunkUpdates[^1];
            _pendingChunkUpdates.RemoveAt(_pendingChunkUpdates.Count - 1);

            if (!_chunks.TryGetValue(cpos, out var chunk)) continue;
            chunk.PendingUpdate = false;

            var aabb = GetChunkAabb(terrain, new Vector3(cpos.X, 0, cpos.Y) * ChunkSize);
            float d  = GetApproxDistanceToChunkAabb(aabb, localViewerPos);

            if (d > _viewDistance)
                RecycleChunk(cpos);
            else if (chunk.PendingAabbUpdate)
            {
                chunk.PendingAabbUpdate = false;
                chunk.Mmi.SetAabb(aabb);
            }

            if (Time.GetTicksUsec() - timeBef > budget)
                break;
        }
    }

    private Aabb GetChunkAabb(HTerrain terrain, Vector3 lpos)
    {
        var scale = terrain.MapScale;
        var data  = terrain.GetData();

        int ox = (int)(lpos.X / scale.X);
        int oz = (int)(lpos.Z / scale.Z);
        int sx = Mathf.Max(1, (int)Mathf.Ceil(ChunkSize / scale.X));
        int sz = Mathf.Max(1, (int)Mathf.Ceil(ChunkSize / scale.Z));

        var aabb = data.GetRegionAabb(ox, oz, sx, sz);
        return new Aabb(
            new Vector3(lpos.X, lpos.Y + aabb.Position.Y * scale.Y, lpos.Z),
            new Vector3(ChunkSize, aabb.Size.Y * scale.Y, ChunkSize));
    }

    private static Transform3D GetChunkTransform(Transform3D terrainTransform, int cx, int cz)
    {
        var lpos = new Vector3(cx, 0, cz) * ChunkSize;
        return new Transform3D(terrainTransform.Basis,
            terrainTransform.Origin + terrainTransform.Basis * lpos);
    }

    private static float GetApproxDistanceToChunkAabb(Aabb aabb, Vector3 pos)
    {
        if (aabb.HasPoint(pos)) return 0f;
        var delta = (pos - aabb.GetCenter()).Abs() - aabb.Size * 0.5f;
        return Mathf.Max(delta.X, Mathf.Max(delta.Y, delta.Z));
    }

    private static int CeilDiv(int x, int d)
    {
        if (x < 0) return (x - d + 1) / d;
        return x / d;
    }

    private void OnCustomShaderChanged() => NotifyPropertyListChanged();
}