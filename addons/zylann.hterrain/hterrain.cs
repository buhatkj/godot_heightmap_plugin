using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Main terrain node. Manages LOD chunks, material, collision and detail layers.
/// </summary>
[Tool]
public partial class HTerrain : Node3D
{
    // ── Shader-type constants ──────────────────────────────────────────────────
    public const string ShaderClassic4         = "Classic4";
    public const string ShaderClassic4Lite     = "Classic4Lite";
    public const string ShaderLowPoly          = "LowPoly";
    public const string ShaderArray            = "Array";
    public const string ShaderMultiSplat16     = "MultiSplat16";
    public const string ShaderMultiSplat16Lite = "MultiSplat16Lite";
    public const string ShaderCustom           = "Custom";

    public const float MinMapScale  = 0.01f;
    public const int   MinChunkSize = 16;
    public const int   MaxChunkSize = 64;

    private const string LookdevShaderPath = "res://addons/zylann.hterrain/shaders/lookdev.gdshader";

    private static readonly System.Collections.Generic.Dictionary<string, (string path, string globalPath)>
        _builtinShaders = new()
        {
            [ShaderClassic4]         = ("res://addons/zylann.hterrain/shaders/simple4.gdshader",
                                        "res://addons/zylann.hterrain/shaders/simple4_global.gdshader"),
            [ShaderClassic4Lite]     = ("res://addons/zylann.hterrain/shaders/simple4_lite.gdshader",
                                        "res://addons/zylann.hterrain/shaders/simple4_global.gdshader"),
            [ShaderLowPoly]          = ("res://addons/zylann.hterrain/shaders/low_poly.gdshader", ""),
            [ShaderArray]            = ("res://addons/zylann.hterrain/shaders/array.gdshader",
                                        "res://addons/zylann.hterrain/shaders/array_global.gdshader"),
            [ShaderMultiSplat16]     = ("res://addons/zylann.hterrain/shaders/multisplat16.gdshader",
                                        "res://addons/zylann.hterrain/shaders/multisplat16_global.gdshader"),
            [ShaderMultiSplat16Lite] = ("res://addons/zylann.hterrain/shaders/multisplat16_lite.gdshader",
                                        "res://addons/zylann.hterrain/shaders/multisplat16_global.gdshader"),
        };

    private static readonly System.Collections.Generic.HashSet<string> _apiShaderParams = new()
    {
        "u_terrain_heightmap","u_terrain_normalmap","u_terrain_colormap",
        "u_terrain_splatmap","u_terrain_splatmap_1","u_terrain_splatmap_2","u_terrain_splatmap_3",
        "u_terrain_splat_index_map","u_terrain_splat_weight_map","u_terrain_globalmap",
        "u_terrain_inverse_transform","u_terrain_normal_basis",
        "u_ground_albedo_bump_0","u_ground_albedo_bump_1","u_ground_albedo_bump_2","u_ground_albedo_bump_3",
        "u_ground_normal_roughness_0","u_ground_normal_roughness_1",
        "u_ground_normal_roughness_2","u_ground_normal_roughness_3",
        "u_ground_albedo_bump_array","u_ground_normal_roughness_array"
    };

    private static readonly System.Collections.Generic.HashSet<string> _apiShaderGroundAlbedoParams = new()
    {
        "u_ground_albedo_bump_0","u_ground_albedo_bump_1",
        "u_ground_albedo_bump_2","u_ground_albedo_bump_3"
    };

    private static readonly string[] _splatmapShaderParams =
        { "u_terrain_splatmap","u_terrain_splatmap_1","u_terrain_splatmap_2","u_terrain_splatmap_3" };

    private static readonly string[] _groundTextureArrayShaderParams =
        { "u_ground_albedo_bump_array","u_ground_normal_roughness_array" };

    private static readonly string[] _groundEnumToName =
        { "albedo_bump","normal_roughness" };

    // ── Signals ────────────────────────────────────────────────────────────────
    [Signal] public delegate void TransformChangedEventHandler(Transform3D globalTransform);

    // ── Exported properties ────────────────────────────────────────────────────
    [Export(PropertyHint.Range, "0.0,1.0")] public float AmbientWind
    {
        get => _ambientWind;
        set
        {
            if (_ambientWind == value) return;
            _ambientWind = value;
            foreach (var layer in _detailLayers)
                layer.UpdateMaterial();
        }
    }
    private float _ambientWind = 0f;

    public Vector3 MapScale
    {
        get => _mapScale;
        set
        {
            if (_mapScale == value) return;
            _mapScale = new Vector3(
                Mathf.Max(value.X, MinMapScale),
                Mathf.Max(value.Y, MinMapScale),
                Mathf.Max(value.Z, MinMapScale));
            OnTransformChanged();
        }
    }
    private Vector3 _mapScale = Vector3.One;

    public bool Centered
    {
        get => _centered;
        set
        {
            if (_centered == value) return;
            _centered = value;
            OnTransformChanged();
        }
    }
    private bool _centered = false;

    // ── State ──────────────────────────────────────────────────────────────────
    private Shader          _customShader        = null;
    private Shader          _customGlobalmapShader = null;
    private string          _shaderType          = ShaderClassic4Lite;
    private bool            _shaderUsesTextureArray  = false;
    private ShaderMaterial  _material            = new();
    private bool            _materialParamsNeedUpdate = false;
    private int             _castShadowSetting   = (int)GeometryInstance3D.ShadowCastingSetting.On;
    private int             _renderLayerMask     = 1;
    private int             _groundTextureCountCache = 0;
    private int             _usedSplatmapsCountCache = 0;
    private bool            _isUsingIndexedSplatmap  = false;

    private HTerrainTextureSet _textureSet = new();
    private HTerrainData       _data       = null;

    private HTerrainMesher   _mesher = new HTerrainMesher();
    private Vector3          _viewerPosWorld = Vector3.Zero;

    // [lod][y][x] → HTerrainChunk
    private List<List<List<HTerrainChunk>>> _chunks = new();
    private int                             _chunkSize = 32;
    private List<PendingChunkUpdate>        _pendingChunkUpdates = new();

    private List<HTerrainDetailLayer> _detailLayers = new();

    private bool              _collisionEnabled  = true;
    private HTerrainCollider  _collider          = null;
    private int               _collisionLayer    = 1;
    private int               _collisionMask     = 1;
    private PhysicsMaterial   _physicsMaterial   = null;

    private bool              _lookdevEnabled    = false;
    private ShaderMaterial    _lookdevMaterial   = null;

    // s_dirs / s_rdirs (seam direction tables)
    private static readonly int[][] SDirs =
        { new[]{-1,0}, new[]{1,0}, new[]{0,-1}, new[]{0,1} };
    private static readonly int[][] SRDirs =
        { new[]{-1,0},new[]{-1,1},new[]{0,2},new[]{1,2},
          new[]{2,1}, new[]{2,0}, new[]{1,-1},new[]{0,-1} };

    // Inner helper
    private class PendingChunkUpdate { public int PosX, PosY, Lod; }

    // ── Constructor ────────────────────────────────────────────────────────────
    public override void _Ready()
    {
        SetNotifyTransform(true);

        _material.SetShaderParameter("u_ground_uv_scale", 20f);
        _material.SetShaderParameter("u_ground_uv_scale_vec4", new Color(20, 20, 20, 20));
        _material.SetShaderParameter("u_depth_blending", true);
        _material.Shader = GD.Load<Shader>(_builtinShaders[_shaderType].path);

        _textureSet.Changed += OnTextureSetChanged;

        if (_collisionEnabled)
            _collider = new HTerrainCollider(this, _collisionLayer, _collisionMask);
    }

    // ── Notifications ──────────────────────────────────────────────────────────
    public override void _Notification(int what)
    {
        switch ((long)what)
        {
            case NotificationPredelete:
                ClearAllChunks();
                break;

            case NotificationEnterWorld:
                ForAllChunks(chunk => chunk.EnterWorld(GetWorld3D()));
                if (_collider != null)
                {
                    _collider.SetWorld(GetWorld3D());
                    _collider.SetTransform(GetInternalTransform());
                }
                break;

            case NotificationExitWorld:
                ForAllChunks(chunk => chunk.ExitWorld());
                _collider?.SetWorld(null);
                break;

            case NotificationTransformChanged:
                OnTransformChanged();
                break;

            case NotificationVisibilityChanged:
                bool vis = IsVisibleInTree();
                ForAllChunks(chunk => chunk.SetVisible(vis && chunk.IsActive()));
                break;
        }
    }

    // ── Tree ───────────────────────────────────────────────────────────────────
    public override void _EnterTree()
    {
        SetProcess(true);
    }

    // ── Process ────────────────────────────────────────────────────────────────
    public override void _Process(double delta)
    {
        if (!Engine.IsEditorHint())
            UpdateViewerPosition(null);

        if (HasData())
        {
            if (_data.IsLocked()) return;
            if (_data.GetResolution() != 0)
            {
                var gt = GetInternalTransform();
                var localViewer = gt.AffineInverse() * _viewerPosWorld;
                // Lodder.Update(localViewer) -- placeholder; native lodder not included
            }

            if (_data.GetMapCount(HTerrainData.ChannelDetail) > 0)
            {
                foreach (var layer in _detailLayers)
                    layer.Process((float)delta, _viewerPosWorld);
            }
        }

        // Process seam updates
        int precount = _pendingChunkUpdates.Count;
        for (int i = 0; i < precount; i++)
        {
            var u = _pendingChunkUpdates[i];
            for (int d = 0; d < 4; d++)
            {
                int nx = u.PosX + SDirs[d][0];
                int ny = u.PosY + SDirs[d][1];
                var nchunk = GetChunkAt(nx, ny, u.Lod);
                if (nchunk != null && nchunk.IsActive())
                    AddChunkUpdate(nchunk, nx, ny, u.Lod);
            }

            if (u.Lod > 0)
            {
                int cx2 = u.PosX * 2;
                int cy2 = u.PosY * 2;
                int nlod = u.Lod - 1;
                for (int rd = 0; rd < 8; rd++)
                {
                    int ux = cx2 + SRDirs[rd][0];
                    int uy = cy2 + SRDirs[rd][1];
                    var nchunk = GetChunkAt(ux, uy, nlod);
                    if (nchunk != null && nchunk.IsActive())
                        AddChunkUpdate(nchunk, ux, uy, nlod);
                }
            }
        }

        bool lvisible = IsVisibleInTree();
        for (int i = 0; i < _pendingChunkUpdates.Count; i++)
        {
            var u     = _pendingChunkUpdates[i];
            var chunk = GetChunkAt(u.PosX, u.PosY, u.Lod);
            if (chunk == null) continue;
            UpdateChunk(chunk, u.Lod, lvisible && chunk.IsActive());
        }
        _pendingChunkUpdates.Clear();

        if (_materialParamsNeedUpdate)
        {
            UpdateMaterialParams();
            _materialParamsNeedUpdate = false;
        }
    }

    // ── Transform ──────────────────────────────────────────────────────────────
    public Transform3D GetInternalTransform()
    {
        var gt = GlobalTransform;
        var it = new Transform3D(gt.Basis.Scaled(_mapScale), gt.Origin);
        if (_centered && _data != null)
        {
            float half = 0.5f * (_data.GetResolution() - 1f);
            it.Origin += it.Basis * new Vector3(-half, 0, -half);
        }
        return it;
    }

    public Transform3D GetInternalTransformUnscaled()
    {
        var gt = GlobalTransform;
        if (_centered && _data != null)
        {
            float half = 0.5f * (_data.GetResolution() - 1f);
            gt.Origin += gt.Basis * (new Vector3(-half, 0, -half) * _mapScale);
        }
        return gt;
    }

    public Vector3 WorldToMap(Vector3 worldPos)
        => GetInternalTransform().AffineInverse() * worldPos;

    private void OnTransformChanged()
    {
        if (!IsInsideTree()) return;
        var gt = GetInternalTransform();
        ForAllChunks(chunk => chunk.ParentTransformChanged(gt));
        _materialParamsNeedUpdate = true;
        _collider?.SetTransform(gt);
        EmitSignal(SignalName.TransformChanged, gt);
    }

    // ── Data ───────────────────────────────────────────────────────────────────
    public HTerrainData GetData() => _data;
    public bool HasData()         => _data != null;

    public void SetData(HTerrainData newData)
    {
        if (_data == newData) return;

        if (HasData())
        {
            _data.ResolutionChanged -= OnDataResolutionChanged;
            _data.RegionChanged     -= OnDataRegionChanged;
            _data.MapChanged        -= OnDataMapChanged;
            _data.MapAdded          -= OnDataMapAdded;
            _data.MapRemoved        -= OnDataMapRemoved;
        }

        _data = newData;
        ClearAllChunks();

        if (HasData())
        {
            if (IsInsideTree() && Engine.IsEditorHint() && _data.GetResolution() == 0)
                _data.EditLoadDefault();

            _collider?.CreateFromTerrainData(_data);

            _data.ResolutionChanged += OnDataResolutionChanged;
            _data.RegionChanged     += OnDataRegionChanged;
            _data.MapChanged        += OnDataMapChanged;
            _data.MapAdded          += OnDataMapAdded;
            _data.MapRemoved        += OnDataMapRemoved;

            OnDataResolutionChanged();
        }

        _materialParamsNeedUpdate = true;
        UpdateConfigurationWarnings();
    }

    public void UpdateCollider()
    {
        _data.CheckImages();
        _collider?.CreateFromTerrainData(_data);
    }

    private void OnDataResolutionChanged()
    {
        ResetGroundChunks();
        foreach (var layer in _detailLayers)
            layer.OnHeightmapResolutionChanged();
    }

    private void OnDataRegionChanged(int minX, int minY, int sizeX, int sizeY, int channel)
    {
        if (channel == HTerrainData.ChannelHeight)
        {
            SetAreaDirty(minX, minY, sizeX, sizeY);
            foreach (var layer in _detailLayers)
                layer.OnHeightmapRegionChanged(new Rect2I(minX, minY, sizeX, sizeY));
        }
    }

    private void OnDataMapChanged(int type, int index)
    {
        if (type != HTerrainData.ChannelDetail)
            _materialParamsNeedUpdate = true;
        foreach (var layer in _detailLayers)
            layer.UpdateMaterial();
    }

    private void OnDataMapAdded(int type, int index)
    {
        if (type == HTerrainData.ChannelDetail)
        {
            foreach (var layer in _detailLayers)
            {
                if (layer.LayerIndex >= index) layer.LayerIndex++;
                layer.UpdateMaterial();
            }
        }
        else _materialParamsNeedUpdate = true;
    }

    private void OnDataMapRemoved(int type, int index)
    {
        if (type == HTerrainData.ChannelDetail)
        {
            foreach (var layer in _detailLayers)
            {
                if (layer.LayerIndex > index) layer.LayerIndex--;
                layer.UpdateMaterial();
            }
        }
        else _materialParamsNeedUpdate = true;
    }

    // ── Chunks ─────────────────────────────────────────────────────────────────
    private void ClearAllChunks()
    {
        foreach (var lodGrid in _chunks)
            foreach (var row in lodGrid)
                for (int i = 0; i < row.Count; i++)
                    row[i] = null;
    }

    private HTerrainChunk GetChunkAt(int posX, int posY, int lod)
    {
        if (lod >= _chunks.Count) return null;
        var grid = _chunks[lod];
        if (posY < 0 || posY >= grid.Count) return null;
        var row = grid[posY];
        if (posX < 0 || posX >= row.Count) return null;
        return row[posX];
    }

    private void ResetGroundChunks()
    {
        if (_data == null) return;

        ClearAllChunks();
        _pendingChunkUpdates.Clear();

        int res   = _data.GetResolution();
        int cres  = res / _chunkSize;

        // Build lod grid
        // In the full plugin, lod count comes from the native QuadTreeLod.
        // Here we compute it based on chunk count.
        int lodCount = 0;
        int tmp = cres;
        while (tmp >= 1) { lodCount++; tmp /= 2; }
        lodCount = Mathf.Max(1, lodCount);

        _chunks.Clear();
        int csX = cres, csY = cres;
        for (int lod = 0; lod < lodCount; lod++)
        {
            var grid = new List<List<HTerrainChunk>>();
            for (int y = 0; y < csY; y++)
            {
                var row = new List<HTerrainChunk>();
                for (int x = 0; x < csX; x++) row.Add(null);
                grid.Add(row);
            }
            _chunks.Add(grid);
            csX = Mathf.Max(1, csX / 2);
            csY = Mathf.Max(1, csY / 2);
        }

        _mesher.Configure(_chunkSize, _chunkSize, lodCount);
    }

    private void UpdateChunk(HTerrainChunk chunk, int lod, bool pVisible)
    {
        int seams   = 0;
        int cposX   = chunk.CellOriginX / (_chunkSize << lod);
        int cposY   = chunk.CellOriginY / (_chunkSize << lod);
        int lowerX  = cposX / 2;
        int lowerY  = cposY / 2;

        for (int d = 0; d < 4; d++)
        {
            int nlx = (cposX + SDirs[d][0]) / 2;
            int nly = (cposY + SDirs[d][1]) / 2;
            if (nlx != lowerX || nly != lowerY)
            {
                var nchunk = GetChunkAt(nlx, nly, lod + 1);
                if (nchunk != null && nchunk.IsActive())
                    seams |= (1 << d);
            }
        }

        var mesh = _mesher.GetChunk(lod, seams);
        chunk.SetMesh(mesh);

        int s    = _chunkSize << lod;
        var aabb = _data.GetRegionAabb(chunk.CellOriginX, chunk.CellOriginY, s, s);
        aabb.Position = new Vector3(0, aabb.Position.Y, 0);
        chunk.SetAabb(aabb);
        chunk.SetVisible(pVisible);
        chunk.SetPendingUpdate(false);
    }

    private void AddChunkUpdate(HTerrainChunk chunk, int posX, int posY, int lod)
    {
        if (chunk.IsPendingUpdate()) return;
        var u = new PendingChunkUpdate { PosX = posX, PosY = posY, Lod = lod };
        _pendingChunkUpdates.Add(u);
        chunk.SetPendingUpdate(true);
    }

    public void SetAreaDirty(int ox, int oy, int sx, int sy)
    {
        int cp0X  = ox / _chunkSize;
        int cp0Y  = oy / _chunkSize;
        int csX   = (sx - 1) / _chunkSize + 1;
        int csY   = (sy - 1) / _chunkSize + 1;

        for (int lod = 0; lod < _chunks.Count; lod++)
        {
            int s    = 1 << lod;
            int minX = cp0X / s;
            int minY = cp0Y / s;
            int maxX = (cp0X + csX - 1) / s + 1;
            int maxY = (cp0Y + csY - 1) / s + 1;

            var grid = _chunks[lod];
            for (int cy = minY; cy < maxY; cy++)
            {
                for (int cx = minX; cx < maxX; cx++)
                {
                    var chunk = GetChunkAt(cx, cy, lod);
                    if (chunk != null && chunk.IsActive())
                        AddChunkUpdate(chunk, cx, cy, lod);
                }
            }
        }
    }

    // ── Material ───────────────────────────────────────────────────────────────
    private void UpdateMaterialParams()
    {
        ShaderMaterial lookdev = _lookdevEnabled ? GetLookdevMaterial() : null;

        if (IsInsideTree())
        {
            var gt  = GetInternalTransform();
            var inv = gt.AffineInverse();
            var nb  = gt.Basis.Inverse().Transposed();
            _material.SetShaderParameter("u_terrain_inverse_transform", inv);
            _material.SetShaderParameter("u_terrain_normal_basis", nb);
            lookdev?.SetShaderParameter("u_terrain_inverse_transform", inv);
            lookdev?.SetShaderParameter("u_terrain_normal_basis", nb);
        }

        if (HasData())
        {
            for (int mapType = 0; mapType < HTerrainData.ChannelCount; mapType++)
            {
                int cnt = _data.GetMapCount(mapType);
                for (int i = 0; i < cnt; i++)
                {
                    string pname = HTerrainData.GetMapShaderParamName(mapType, i);
                    var tex = _data.GetTexture(mapType, i);
                    _material.SetShaderParameter(pname, tex);
                    lookdev?.SetShaderParameter(pname, tex);
                }
            }
        }

        if (_textureSet != null)
        {
            if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextures)
            {
                int slots = _textureSet.GetSlotsCount();
                for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
                {
                    for (int slot = 0; slot < slots; slot++)
                    {
                        var tex = _textureSet.GetTexture(slot, type);
                        string p = GetGroundTextureShaderParamName(type, slot);
                        _material.SetShaderParameter(p, tex);
                    }
                }
            }
            else if (_textureSet.GetMode() == HTerrainTextureSet.ModeTextureArrays)
            {
                for (int type = 0; type < HTerrainTextureSet.TypeCount; type++)
                {
                    var texArr = _textureSet.GetTextureArray(type);
                    _material.SetShaderParameter(_groundTextureArrayShaderParams[type], texArr);
                }
            }
        }

        _shaderUsesTextureArray  = false;
        _isUsingIndexedSplatmap  = false;
        _usedSplatmapsCountCache = 0;
        _groundTextureCountCache = 0;

        var shader = _material.Shader;
        if (shader != null)
        {
            var paramList = RenderingServer.Singleton.GetShaderParameterList(shader.GetRid());
            foreach (var p in paramList)
            {
                string pname = p["name"].AsString();
                if (_apiShaderGroundAlbedoParams.Contains(pname)) _groundTextureCountCache++;
                else if (pname == "u_ground_albedo_bump_array") _shaderUsesTextureArray = true;
                else if (pname == "u_terrain_splat_index_map")  _isUsingIndexedSplatmap = true;
                else if (System.Array.IndexOf(_splatmapShaderParams, pname) >= 0) _usedSplatmapsCountCache++;
            }
        }
    }

    private static string GetGroundTextureShaderParamName(int type, int slot)
        => $"u_ground_{_groundEnumToName[type]}_{slot}";

    private string GetGroundTextureArrayShaderParamName(int type)
        => _groundTextureArrayShaderParams[type];

    // ── Shader type ────────────────────────────────────────────────────────────
    public string GetShaderType() => _shaderType;

    public void SetShaderType(string type)
    {
        if (type == _shaderType) return;
        _shaderType = type;
        if (_shaderType == ShaderCustom)
            _material.Shader = _customShader;
        else
            _material.Shader = GD.Load<Shader>(_builtinShaders[_shaderType].path);
        _materialParamsNeedUpdate = true;
        if (Engine.IsEditorHint()) NotifyPropertyListChanged();
    }

    public Shader GetCustomShader() => _customShader;

    public void SetCustomShader(Shader shader)
    {
        if (_customShader == shader) return;
        if (_customShader != null)
            _customShader.Changed -= OnCustomShaderChanged;

        if (Engine.IsEditorHint() && shader != null && IsInsideTree() && shader.Code == "")
        {
            var src = _material.Shader ?? GD.Load<Shader>(_builtinShaders[ShaderClassic4].path);
            shader.Code = src.Code;
        }

        _customShader = shader;
        if (_shaderType == ShaderCustom) _material.Shader = _customShader;

        if (_customShader != null)
        {
            _customShader.Changed += OnCustomShaderChanged;
            if (_shaderType == ShaderCustom) _materialParamsNeedUpdate = true;
        }
        if (Engine.IsEditorHint()) NotifyPropertyListChanged();
    }

    private void OnCustomShaderChanged()
    {
        _materialParamsNeedUpdate = true;
        NotifyPropertyListChanged();
    }

    public bool IsUsingTextureArray()    => _shaderUsesTextureArray;
    public int  GetUsedSplatmapsCount()  => _usedSplatmapsCountCache;
    public bool IsUsingIndexedSplatmap() => _isUsingIndexedSplatmap;

    // ── Texture set ────────────────────────────────────────────────────────────
    public HTerrainTextureSet GetTextureSet() => _textureSet;

    public void SetTextureSet(HTerrainTextureSet newSet)
    {
        if (_textureSet == newSet) return;
        if (_textureSet != null) _textureSet.Changed -= OnTextureSetChanged;
        _textureSet = newSet;
        if (_textureSet != null) _textureSet.Changed += OnTextureSetChanged;
        _materialParamsNeedUpdate = true;
    }

    private void OnTextureSetChanged() { _materialParamsNeedUpdate = true; }

    // ── Shader params ──────────────────────────────────────────────────────────
    public Variant GetShaderParam(string paramName) => _material.GetShaderParameter(paramName);
    public void    SetShaderParam(string paramName, Variant v) => _material.SetShaderParameter(paramName, v);

    // ── Render layers & shadows ────────────────────────────────────────────────
    public int GetRenderLayerMask() => _renderLayerMask;
    public void SetRenderLayerMask(int mask)
    {
        _renderLayerMask = mask;
        ForAllChunks(c => c.SetRenderLayerMask(mask));
    }

    public int  GetCastShadow() => _castShadowSetting;
    public void SetCastShadow(int setting)
    {
        if (setting == _castShadowSetting) return;
        _castShadowSetting = setting;
        ForAllChunks(c => c.SetCastShadowSetting(setting));
    }

    // ── Chunk size ─────────────────────────────────────────────────────────────
    public int  GetChunkSize() => _chunkSize;
    public void SetChunkSize(int cs)
    {
        cs = NextPowerOfTwo(cs);
        cs = Mathf.Clamp(cs, MinChunkSize, MaxChunkSize);
        if (cs == _chunkSize) return;
        _chunkSize = cs;
        ResetGroundChunks();
    }

    // ── Collision ──────────────────────────────────────────────────────────────
    public void SetCollisionEnabled(bool enabled)
    {
        if (_collisionEnabled == enabled) return;
        _collisionEnabled = enabled;
        if (_collisionEnabled)
        {
            _collider = new HTerrainCollider(this, _collisionLayer, _collisionMask);
            _collider.UpdatePhysicsMaterial(_physicsMaterial);
        }
        else
        {
            _collider?.Dispose();
            _collider = null;
        }
    }

    public void SetPhysicsMaterial(PhysicsMaterial mat)
    {
        if (mat == _physicsMaterial) return;
        if (_physicsMaterial != null) _physicsMaterial.Changed -= OnPhysicsMaterialChanged;
        _physicsMaterial = mat;
        if (_physicsMaterial != null) _physicsMaterial.Changed += OnPhysicsMaterialChanged;
        OnPhysicsMaterialChanged();
    }

    private void OnPhysicsMaterialChanged()
    {
        _collider?.UpdatePhysicsMaterial(_physicsMaterial);
    }

    // ── Detail layers ──────────────────────────────────────────────────────────
    public void InternalAddDetailLayer(HTerrainDetailLayer layer)
    {
        if (!_detailLayers.Contains(layer)) _detailLayers.Add(layer);
    }

    public void InternalRemoveDetailLayer(HTerrainDetailLayer layer)
        => _detailLayers.Remove(layer);

    public List<HTerrainDetailLayer> GetDetailLayers()
        => new List<HTerrainDetailLayer>(_detailLayers);

    // ── LOD ────────────────────────────────────────────────────────────────────
    public float GetLodScale() => 2f; // placeholder
    public void  SetLodScale(float v) { }
    public int   GetLodCount() => _chunks.Count;

    // ── Viewer position ────────────────────────────────────────────────────────
    public void EditUpdateViewerPosition(Camera3D camera) => UpdateViewerPosition(camera);

    private void UpdateViewerPosition(Camera3D camera)
    {
        if (camera == null)
        {
            var vp = GetViewport();
            camera = vp?.GetCamera3D();
        }
        if (camera == null) return;
        _viewerPosWorld = camera.GlobalTransform.Origin;
    }

    // ── Raycast ────────────────────────────────────────────────────────────────
    public Vector2? CellRaycast(Vector3 originWorld, Vector3 dirWorld, float maxDistance)
    {
        if (!HasData()) return null;
        var toLocal = GetInternalTransform().AffineInverse();
        var origin  = toLocal * originWorld;
        var dir     = toLocal.Basis * dirWorld;
        return _data.CellRaycast(origin, dir, maxDistance);
    }

    // ── Globalmap ──────────────────────────────────────────────────────────────
    public void SetupGlobalmapMaterial(ShaderMaterial mat)
    {
        mat.Shader = GetGlobalmapShader();
        if (mat.Shader == null) return;
        var common = GetCommonShaderParams(mat.Shader, _material.Shader);
        foreach (var p in common)
            mat.SetShaderParameter(p, _material.GetShaderParameter(p));
    }

    public Shader GetGlobalmapShader()
    {
        if (_shaderType == ShaderCustom)
        {
            if (_customGlobalmapShader != null) return _customGlobalmapShader;
            string fallback = _shaderUsesTextureArray
                ? _builtinShaders[ShaderArray].globalPath
                : _builtinShaders[ShaderClassic4].globalPath;
            return GD.Load<Shader>(fallback);
        }
        string gp = _builtinShaders[_shaderType].globalPath;
        return string.IsNullOrEmpty(gp) ? null : GD.Load<Shader>(gp);
    }

    private static List<string> GetCommonShaderParams(Shader s1, Shader s2)
    {
        var names1  = new System.Collections.Generic.HashSet<string>();
        var common  = new List<string>();
        foreach (var p in RenderingServer.Singleton.GetShaderParameterList(s1.GetRid()))
            names1.Add(p["name"].AsString());
        foreach (var p in RenderingServer.Singleton.GetShaderParameterList(s2.GetRid()))
            if (names1.Contains(p["name"].AsString())) common.Add(p["name"].AsString());
        return common;
    }

    // ── Lookdev ────────────────────────────────────────────────────────────────
    public bool IsLookdevEnabled() => _lookdevEnabled;

    public void SetLookdevEnabled(bool enable)
    {
        if (_lookdevEnabled == enable) return;
        _lookdevEnabled = enable;
        _materialParamsNeedUpdate = true;
        if (_lookdevEnabled)
            ForAllChunks(c => c.SetMaterial(GetLookdevMaterial()));
        else
            ForAllChunks(c => c.SetMaterial(_material));
    }

    public void SetLookdevShaderParam(string paramName, Variant value)
        => GetLookdevMaterial().SetShaderParameter(paramName, value);

    private ShaderMaterial GetLookdevMaterial()
    {
        if (_lookdevMaterial == null)
        {
            _lookdevMaterial = new ShaderMaterial();
            _lookdevMaterial.Shader = GD.Load<Shader>(LookdevShaderPath);
        }
        return _lookdevMaterial;
    }

    // ── Data directory helpers (editor) ────────────────────────────────────────
    private void SetDataDirectory(string dirpath)
    {
        if (dirpath != GetDataDirectory())
        {
            if (dirpath == "")
            {
                SetData(null);
            }
            else
            {
                string fpath = dirpath.PathJoin(HTerrainData.MetaFilename);
                if (FileAccess.FileExists(fpath))
                {
                    var d = GD.Load<HTerrainData>(fpath);
                    SetData(d);
                }
                else
                {
                    var d = new HTerrainData();
                    d.ResourcePath = fpath;
                    SetData(d);
                    d.SaveData(fpath.GetBaseDir());
                }
            }
        }
    }

    private string GetDataDirectory()
        => _data != null ? _data.ResourcePath.GetBaseDir() : "";

    // ── Utilities ──────────────────────────────────────────────────────────────
    private void ForAllChunks(Action<HTerrainChunk> action)
    {
        foreach (var lodGrid in _chunks)
            foreach (var row in lodGrid)
                foreach (var chunk in row)
                    if (chunk != null) action(chunk);
    }

    private static int NextPowerOfTwo(int v)
    {
        v--; v |= v>>1; v |= v>>2; v |= v>>4; v |= v>>8; v |= v>>16; return v+1;
    }

    // ── Obsolete accessors ─────────────────────────────────────────────────────
    [Obsolete] public void SetMapScale(Vector3 s)   => MapScale = s;
    [Obsolete] public void SetCentered(bool c)       => Centered = c;
    [Obsolete] public void SetAmbientWind(float a)   => AmbientWind = a;
    [Obsolete] public int  GetGroundTextureSlotCount()       => _groundTextureCountCache;
    [Obsolete] public int  GetMaxGroundTextureSlotCount()    => _groundTextureCountCache;
    [Obsolete] public int  GetCachedGroundTextureSlotCount() => _groundTextureCountCache;
    [Obsolete] public List<HTerrainDetailLayer> GetDetailLayersList() => GetDetailLayers();

    // ── Editor debug helpers ───────────────────────────────────────────────────
    /// <summary>
    /// Called by the minimap to draw LOD debug info. The native lodder isn't ported
    /// to C# yet, so this is a no-op stub.
    /// </summary>
    public void EditDebugDraw(CanvasItem ci)
    {
        // _lodder.debug_draw_tree(ci) — not available without the native quad-tree LOD port
    }
}