using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// Holds all map data for an HTerrain node (heightmap, normalmap, splatmaps, etc.).
/// </summary>
[Tool]
public partial class HTerrainData : Resource
{
    // ── Channel (map type) constants ───────────────────────────────────────────
    public const int ChannelHeight       = 0;
    public const int ChannelNormal       = 1;
    public const int ChannelSplat        = 2;
    public const int ChannelColor        = 3;
    public const int ChannelDetail       = 4;
    public const int ChannelGlobalAlbedo = 5;
    public const int ChannelSplatIndex   = 6;
    public const int ChannelSplatWeight  = 7;
    public const int ChannelCount        = 8;

    // ── Resolution limits ──────────────────────────────────────────────────────
    public const int MaxResolution     = 4097;
    public const int MinResolution     = 65;
    public const int DefaultResolution = 513;

    // ── Bit-depth constants (used by importer) ─────────────────────────────────
    public const int BitDepthUndefined = 0;
    public const int BitDepth16        = 16;
    public const int BitDepth32        = 32;

    // ── Supported resolutions ──────────────────────────────────────────────────
    public static readonly int[] SupportedResolutions = { 65, 129, 257, 513, 1025, 2049, 4097 };

    // ── File metadata ──────────────────────────────────────────────────────────
    public const string MetaExtension = "hterrain";
    public const string MetaFilename  = "data.hterrain";
    public const string MetaVersion   = "0.11";

    public const int VerticalBoundsChunkSize = 16;

    // ── Signals ────────────────────────────────────────────────────────────────
    [Signal] public delegate void ResolutionChangedEventHandler();
    [Signal] public delegate void RegionChangedEventHandler(int x, int y, int w, int h, int channel);
    [Signal] public delegate void MapAddedEventHandler(int type, int index);
    [Signal] public delegate void MapRemovedEventHandler(int type, int index);
    [Signal] public delegate void MapChangedEventHandler(int type, int index);

    // ── Map type meta ──────────────────────────────────────────────────────────
    private struct MapTypeMeta
    {
        public string Name;
        public object ShaderParamName;   // string or string[]
        public bool Filter, Mipmaps;
        public Image.Format TextureFormat;
        public object DefaultFill;       // null, Color, or Color[2]
        public int DefaultCount;
        public bool CanBeSavedAsPng, Authored, Srgb;
    }

    private static readonly MapTypeMeta[] _mapTypes = new MapTypeMeta[ChannelCount]
    {
        new() { Name="height",        ShaderParamName="u_terrain_heightmap",
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.Rf,
                DefaultFill=new Color(0,0,0,1), DefaultCount=1,
                CanBeSavedAsPng=false, Authored=true,  Srgb=false },
        new() { Name="normal",        ShaderParamName="u_terrain_normalmap",
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.Rgb8,
                DefaultFill=new Color(0.5f,0.5f,1f), DefaultCount=1,
                CanBeSavedAsPng=true,  Authored=false, Srgb=false },
        new() { Name="splat",         ShaderParamName=new[]{"u_terrain_splatmap","u_terrain_splatmap_1","u_terrain_splatmap_2","u_terrain_splatmap_3"},
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.Rgba8,
                DefaultFill=new Color[]{new Color(1,0,0,0),new Color(0,0,0,0)}, DefaultCount=1,
                CanBeSavedAsPng=true,  Authored=true,  Srgb=false },
        new() { Name="color",         ShaderParamName="u_terrain_colormap",
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.Rgba8,
                DefaultFill=new Color(1,1,1,1), DefaultCount=1,
                CanBeSavedAsPng=true,  Authored=true,  Srgb=true  },
        new() { Name="detail",        ShaderParamName="u_terrain_detailmap",
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.L8,
                DefaultFill=new Color(0,0,0), DefaultCount=0,
                CanBeSavedAsPng=true,  Authored=true,  Srgb=false },
        new() { Name="global_albedo", ShaderParamName="u_terrain_globalmap",
                Filter=true,  Mipmaps=true,  TextureFormat=Image.Format.Rgb8,
                DefaultFill=null, DefaultCount=0,
                CanBeSavedAsPng=true,  Authored=false, Srgb=true  },
        new() { Name="splat_index",   ShaderParamName="u_terrain_splat_index_map",
                Filter=false, Mipmaps=false, TextureFormat=Image.Format.Rgb8,
                DefaultFill=new Color(0,0,0), DefaultCount=0,
                CanBeSavedAsPng=true,  Authored=true,  Srgb=false },
        new() { Name="splat_weight",  ShaderParamName="u_terrain_splat_weight_map",
                Filter=true,  Mipmaps=false, TextureFormat=Image.Format.Rg8,
                DefaultFill=new Color(1,0,0), DefaultCount=0,
                CanBeSavedAsPng=true,  Authored=true,  Srgb=false }
    };

    // ── Inner class: one map instance ─────────────────────────────────────────
    private class HtMap
    {
        public ImageTexture Texture;
        public Image     Image;
        public int       Id      = -1;
        public bool      Modified = true;

        public HtMap(int id) { Id = id; }
    }

    // ── State ──────────────────────────────────────────────────────────────────
    private int _resolution = 0;
    // [mapType][index] → HtMap
    private List<List<HtMap>> _maps = new();
    private Image _chunkedVerticalBounds = new Image();
    private bool _locked = false;
    private bool _editDisableApplyUndo = false;

    // ── Constructor ────────────────────────────────────────────────────────────
    public HTerrainData()
    {
        SetDefaultMaps();
    }

    private void SetDefaultMaps()
    {
        _maps.Clear();
        for (int c = 0; c < ChannelCount; c++)
        {
            var maps = new List<HtMap>();
            int n = _mapTypes[c].DefaultCount;
            for (int i = 0; i < n; i++)
                maps.Add(new HtMap(i));
            _maps.Add(maps);
        }
    }

    public void EditLoadDefault()
    {
        SetDefaultMaps();
        Resize(DefaultResolution);
    }

    // ── Basic accessors ────────────────────────────────────────────────────────
    public bool IsLocked() => _locked;
    public int  GetResolution() => _resolution;

    [Obsolete("Use Resize() instead")]
    public void SetResolution(int res) => Resize(res);

    [Obsolete("Use Resize() instead")]
    public void SetResolution2(int res, bool updateNormals) => Resize(res);

    public void Resize(int pRes, bool stretch = true, Vector2? anchor = null)
    {
        if (pRes == _resolution) return;
        pRes = Mathf.Clamp(pRes, MinResolution, MaxResolution);
        pRes = NextPowerOfTwo(pRes - 1) + 1;
        _resolution = pRes;

        for (int channel = 0; channel < ChannelCount; channel++)
        {
            var maps = _maps[channel];
            for (int index = 0; index < maps.Count; index++)
            {
                var map = maps[index];
                var im  = map.Image;

                if (im == null)
                {
                    im = Image.CreateEmpty(_resolution, _resolution, false, GetChannelFormat(channel));
                    var fill = GetMapDefaultFillColor(channel, index);
                    if (fill.HasValue) im.Fill(fill.Value);
                }
                else
                {
                    if (stretch && !_mapTypes[channel].Authored)
                    {
                        im = Image.CreateEmpty(_resolution, _resolution, false, GetChannelFormat(channel));
                    }
                    else if (stretch)
                    {
                        if (im.GetFormat() == Image.Format.Rgb8)
                        {
                            var floatHm = ConvertHeightmapToFloat(im, null);
                            floatHm.Resize(_resolution, _resolution);
                            im = Image.CreateEmpty(floatHm.GetWidth(), floatHm.GetHeight(), im.HasMipmaps(), im.GetFormat());
                            ConvertFloatHeightmapToRgb8(floatHm, im);
                        }
                        else
                        {
                            im.Resize(_resolution, _resolution);
                        }
                    }
                    else
                    {
                        var fill = GetMapDefaultFillColor(channel, index);
                        im = GetCroppedImage(im, _resolution, _resolution, fill, anchor ?? new Vector2(-1, -1));
                    }
                }
                map.Image    = im;
                map.Modified = true;
            }
        }

        UpdateAllVerticalBounds();
        EmitSignal(SignalName.ResolutionChanged);
    }

    // ── Height accessors ───────────────────────────────────────────────────────
    public float GetHeightAt(int x, int y)
    {
        var im = GetImage(ChannelHeight);
        return im.GetFormat() switch
        {
            Image.Format.Rf  or Image.Format.Rh => GetPixelClamped(im, x, y).R,
            Image.Format.Rgb8                    => DecodeHeightFromRgb8Unorm(GetPixelClamped(im, x, y)),
            _                                    => 0f
        };
    }

    public float GetInterpolatedHeightAt(Vector3 pos)
    {
        var im = GetImage(ChannelHeight);
        int x0 = (int)Mathf.Floor(pos.X);
        int y0 = (int)Mathf.Floor(pos.Z);
        float xf = pos.X - x0;
        float yf = pos.Z - y0;

        float h00, h10, h01, h11;
        if (im.GetFormat() == Image.Format.Rf || im.GetFormat() == Image.Format.Rh)
        {
            h00 = GetPixelClamped(im, x0,   y0  ).R;
            h10 = GetPixelClamped(im, x0+1, y0  ).R;
            h01 = GetPixelClamped(im, x0,   y0+1).R;
            h11 = GetPixelClamped(im, x0+1, y0+1).R;
        }
        else
        {
            h00 = DecodeHeightFromRgb8Unorm(GetPixelClamped(im, x0,   y0  ));
            h10 = DecodeHeightFromRgb8Unorm(GetPixelClamped(im, x0+1, y0  ));
            h01 = DecodeHeightFromRgb8Unorm(GetPixelClamped(im, x0,   y0+1));
            h11 = DecodeHeightFromRgb8Unorm(GetPixelClamped(im, x0+1, y0+1));
        }
        return Mathf.Lerp(Mathf.Lerp(h00, h10, xf), Mathf.Lerp(h01, h11, xf), yf);
    }

    public float[] GetHeightsRegion(int x0, int y0, int w, int h)
    {
        var im   = GetImage(ChannelHeight);
        int minX = Mathf.Clamp(x0,     0, im.GetWidth());
        int minY = Mathf.Clamp(y0,     0, im.GetHeight());
        int maxX = Mathf.Clamp(x0 + w, 0, im.GetWidth()  + 1);
        int maxY = Mathf.Clamp(y0 + h, 0, im.GetHeight() + 1);

        int area = (maxX - minX) * (maxY - minY);
        var heights = new float[area];
        int i = 0;

        if (im.GetFormat() == Image.Format.Rf || im.GetFormat() == Image.Format.Rh)
        {
            for (int cy = minY; cy < maxY; cy++)
                for (int cx = minX; cx < maxX; cx++)
                    heights[i++] = im.GetPixel(cx, cy).R;
        }
        else if (im.GetFormat() == Image.Format.Rgb8)
        {
            for (int cy = minY; cy < maxY; cy++)
                for (int cx = minX; cx < maxX; cx++)
                    heights[i++] = DecodeHeightFromRgb8Unorm(im.GetPixel(cx, cy));
        }
        return heights;
    }

    public void CheckImages()
    {
        for (int mapType = 0; mapType < _maps.Count; mapType++)
        {
            var mapList = _maps[mapType];
            for (int mapIndex = 0; mapIndex < mapList.Count; mapIndex++)
            {
                var im = mapList[mapIndex].Image;
                if (im == null) continue;

                if (im.GetWidth() != _resolution || im.GetHeight() != _resolution)
                    GD.PushError($"Terrain image {GetMapDebugName(mapType, mapIndex)} has unexpected size.");

                if (im.GetFormat() != GetChannelFormat(mapType))
                    GD.PushError($"Terrain image {GetMapDebugName(mapType, mapIndex)} has unexpected format.");
            }
        }
    }

    public float[] GetAllHeights()
    {
        var im = GetImage(ChannelHeight);
        if (im.GetFormat() == Image.Format.Rf)
        {
            var bytes = im.GetData();
            var result = new float[bytes.Length / 4];
            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
            return result;
        }
        return GetHeightsRegion(0, 0, _resolution, _resolution);
    }

    // ── Notify / upload ────────────────────────────────────────────────────────
    public void NotifyRegionChange(Rect2 pRect, int pMapType, int pIndex = 0,
        bool pUploadToTexture = true, bool pUpdateVerticalBounds = true)
    {
        int minX  = (int)pRect.Position.X;
        int minY  = (int)pRect.Position.Y;
        int sizeX = (int)pRect.Size.X;
        int sizeY = (int)pRect.Size.Y;

        if (pMapType == ChannelHeight && pUpdateVerticalBounds)
            InternalUpdateVerticalBounds(minX, minY, sizeX, sizeY);

        if (pUploadToTexture)
            UploadRegion(pMapType, pIndex, minX, minY, sizeX, sizeY);

        _maps[pMapType][pIndex].Modified = true;
        EmitSignal(SignalName.RegionChanged, minX, minY, sizeX, sizeY, pMapType);
        EmitChanged();
    }

    public void NotifyFullChange()
    {
        for (int mapType = 0; mapType < ChannelCount; mapType++)
        {
            if (mapType == ChannelNormal) continue;
            var maps = _maps[mapType];
            for (int index = 0; index < maps.Count; index++)
                NotifyRegionChange(new Rect2(0, 0, _resolution, _resolution), mapType, index);
        }
    }

    public void EditSetDisableApplyUndo(bool e) => _editDisableApplyUndo = e;

    /// <summary>
    /// No-op used as a placeholder do/undo action in UndoRedo for changes
    /// that don't need specific undo data (e.g. resize, import).
    /// </summary>
    public void DummyFunction() { }

    // Used for undoing full-terrain changes (ported from _edit_apply_maps_from_file_cache)
    public void EditApplyMapsFromFileCache(HTImageFileCache imageFileCache, Godot.Collections.Dictionary mapIds)
    {
        if (_editDisableApplyUndo)
            return;
        foreach (var mapTypeVariant in mapIds.Keys)
        {
            int mapType = mapTypeVariant.As<int>();
            int id = mapIds[mapTypeVariant].As<int>();
            var srcIm = imageFileCache.LoadImage(id);
            if (srcIm == null)
                continue;
            int index = 0;
            var dstIm = GetImage(mapType, index);
            var rect = new Rect2I(0, 0, srcIm.GetWidth(), srcIm.GetHeight());
            dstIm.BlitRect(srcIm, rect, Vector2I.Zero);
            NotifyRegionChange(new Rect2(0, 0, srcIm.GetWidth(), srcIm.GetHeight()), mapType, index);
        }
    }

    // ── Map management ─────────────────────────────────────────────────────────
    public int GetMapCount(int mapType)
    {
        return mapType < _maps.Count ? _maps[mapType].Count : 0;
    }

    public int EditAddMap(int mapType)
    {
        while (mapType >= _maps.Count) _maps.Add(new List<HtMap>());
        var maps  = _maps[mapType];
        var map   = new HtMap(GetFreeId(mapType));
        map.Image = Image.CreateEmpty(_resolution, _resolution, false, GetChannelFormat(mapType));
        int idx   = maps.Count;
        var def   = GetMapDefaultFillColor(mapType, idx);
        if (def.HasValue) map.Image.Fill(def.Value);
        maps.Add(map);
        EmitSignal(SignalName.MapAdded, mapType, idx);
        return idx;
    }

    public void EditRemoveMap(int mapType, int index)
    {
        _maps[mapType].RemoveAt(index);
        EmitSignal(SignalName.MapRemoved, mapType, index);
    }

    private int GetFreeId(int mapType)
    {
        int id = 0;
        while (GetMapById(mapType, id) != null) id++;
        return id;
    }

    private HtMap GetMapById(int mapType, int id)
    {
        foreach (var m in _maps[mapType])
            if (m.Id == id) return m;
        return null;
    }

    public Image GetImage(int mapType, int index = 0)
        => _maps[mapType][index].Image;

    public ImageTexture GetTexture(int mapType, int index = 0, bool writable = false)
    {
        var maps = _maps[mapType];
        var map  = maps[index];

        if (map.Image != null)
        {
            if (map.Texture == null)
                UploadChannel(mapType, index);
            else if (writable && !(map.Texture is ImageTexture))
                UploadChannel(mapType, index);
        }
        return map.Texture;
    }

    public bool HasTexture(int mapType, int index)
        => index < _maps[mapType].Count;

    // ── AABB helpers ───────────────────────────────────────────────────────────
    public Aabb GetAabb() => GetRegionAabb(0, 0, _resolution - 1, _resolution - 1);

    public Vector2 GetPointAabb(int cellX, int cellY)
    {
        int cx = Mathf.Clamp(cellX / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetWidth()  - 1);
        int cy = Mathf.Clamp(cellY / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetHeight() - 1);
        var b  = _chunkedVerticalBounds.GetPixel(cx, cy);
        return new Vector2(b.R, b.G);
    }

    public Aabb GetRegionAabb(int originX, int originY, int sizeX, int sizeY)
    {
        int cminX = Mathf.Clamp(originX / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetWidth()  - 1);
        int cminY = Mathf.Clamp(originY / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetHeight() - 1);
        int cmaxX = Mathf.Clamp((originX + sizeX - 1) / VerticalBoundsChunkSize + 1, 0, _chunkedVerticalBounds.GetWidth());
        int cmaxY = Mathf.Clamp((originY + sizeY - 1) / VerticalBoundsChunkSize + 1, 0, _chunkedVerticalBounds.GetHeight());

        var firstPixel = _chunkedVerticalBounds.GetPixel(cminX, cminY);
        float minH = firstPixel.R, maxH = firstPixel.G;

        for (int cy = cminY; cy < cmaxY; cy++)
        {
            for (int cx = cminX; cx < cmaxX; cx++)
            {
                var b = _chunkedVerticalBounds.GetPixel(cx, cy);
                minH = Mathf.Min(b.R, minH);
                maxH = Mathf.Max(b.G, maxH);
            }
        }

        return new Aabb(new Vector3(originX, minH, originY),
                        new Vector3(sizeX, maxH - minH, sizeY));
    }

    // ── Vertical bounds ────────────────────────────────────────────────────────
    private void UpdateAllVerticalBounds()
    {
        int cw = _resolution / VerticalBoundsChunkSize;
        int ch = _resolution / VerticalBoundsChunkSize;
        _chunkedVerticalBounds = Image.CreateEmpty(cw, ch, false, Image.Format.Rgf);
        InternalUpdateVerticalBounds(0, 0, _resolution - 1, _resolution - 1);
    }

    public void UpdateVerticalBounds(Rect2 pRect)
    {
        InternalUpdateVerticalBounds(
            (int)pRect.Position.X, (int)pRect.Position.Y,
            (int)pRect.Size.X,     (int)pRect.Size.Y);
    }

    private void InternalUpdateVerticalBounds(int ox, int oy, int sx, int sy)
    {
        int cminX = Mathf.Clamp(ox / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetWidth()  - 1);
        int cminY = Mathf.Clamp(oy / VerticalBoundsChunkSize, 0, _chunkedVerticalBounds.GetHeight() - 1);
        int cmaxX = Mathf.Clamp((ox + sx - 1) / VerticalBoundsChunkSize + 1, 0, _chunkedVerticalBounds.GetWidth());
        int cmaxY = Mathf.Clamp((oy + sy - 1) / VerticalBoundsChunkSize + 1, 0, _chunkedVerticalBounds.GetHeight());

        int chunkW = VerticalBoundsChunkSize + 1;
        int chunkH = VerticalBoundsChunkSize + 1;

        for (int cy = cminY; cy < cmaxY; cy++)
        {
            for (int cx = cminX; cx < cmaxX; cx++)
            {
                var b = ComputeVerticalBoundsAt(cx * VerticalBoundsChunkSize,
                                                cy * VerticalBoundsChunkSize,
                                                chunkW, chunkH);
                _chunkedVerticalBounds.SetPixel(cx, cy, new Color(b.X, b.Y, 0));
            }
        }
    }

    private Vector2 ComputeVerticalBoundsAt(int ox, int oy, int sx, int sy)
    {
        var heights = GetImage(ChannelHeight);
        var rect    = new Rect2I(ox, oy, sx, sy)
                      .Intersection(new Rect2I(0, 0, heights.GetWidth(), heights.GetHeight()));

        float minH, maxH;
        if (heights.GetFormat() == Image.Format.Rf || heights.GetFormat() == Image.Format.Rh)
        {
            minH = maxH = heights.GetPixel(rect.Position.X, rect.Position.Y).R;
            for (int y = rect.Position.Y; y < rect.Position.Y + rect.Size.Y; y++)
                for (int x = rect.Position.X; x < rect.Position.X + rect.Size.X; x++)
                {
                    float h = heights.GetPixel(x, y).R;
                    minH = Mathf.Min(h, minH);
                    maxH = Mathf.Max(h, maxH);
                }
        }
        else
        {
            minH = maxH = DecodeHeightFromRgb8Unorm(heights.GetPixel(rect.Position.X, rect.Position.Y));
            for (int y = rect.Position.Y; y < rect.Position.Y + rect.Size.Y; y++)
                for (int x = rect.Position.X; x < rect.Position.X + rect.Size.X; x++)
                {
                    float h = DecodeHeightFromRgb8Unorm(heights.GetPixel(x, y));
                    minH = Mathf.Min(h, minH);
                    maxH = Mathf.Max(h, maxH);
                }
        }
        return new Vector2(minH, maxH);
    }

    // ── Upload ─────────────────────────────────────────────────────────────────
    private void UploadChannel(int channel, int index)
        => UploadRegion(channel, index, 0, 0, _resolution, _resolution);

    private void UploadRegion(int channel, int index, int minX, int minY, int sizeX, int sizeY)
    {
        var map   = _maps[channel][index];
        var image = map.Image;
        if (image == null) return;

        minX  = Mathf.Max(minX,  0);
        minY  = Mathf.Max(minY,  0);
        sizeX = Mathf.Min(sizeX, image.GetWidth()  - minX);
        sizeY = Mathf.Min(sizeY, image.GetHeight() - minY);
        if (sizeX <= 0 || sizeY <= 0) return;

        if (map.Texture == null || !(map.Texture is ImageTexture) ||
            map.Texture.GetSize() != image.GetSize())
        {
            map.Texture = ImageTexture.CreateFromImage(image);
            EmitSignal(SignalName.MapChanged, channel, index);
        }
        else
        {
            // Partial update
            var sub  = image.GetRegion(new Rect2I(minX, minY, sizeX, sizeY));
            ((ImageTexture)map.Texture).Update(sub);
        }
    }

    // ── Save / Load ────────────────────────────────────────────────────────────
    public bool SaveData(string dataDir)
    {
        _locked = true;
        SaveMetadata(dataDir.PathJoin(MetaFilename));

        bool ok = true;
        for (int mapType = 0; mapType < ChannelCount; mapType++)
        {
            var maps = _maps[mapType];
            for (int index = 0; index < maps.Count; index++)
            {
                var map = maps[index];
                if (!map.Modified) continue;
                ok = ok && SaveMap(dataDir, mapType, index);
                map.Modified = false;
            }
        }

        _locked = false;
        return ok;
    }

    public void LoadData(string dirPath,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse)
    {
        _locked = true;
        LoadMetadata(dirPath.PathJoin(MetaFilename));

        for (int mapType = 0; mapType < _maps.Count; mapType++)
        {
            var maps = _maps[mapType];
            for (int index = 0; index < maps.Count; index++)
            {
                LoadMap(dirPath, mapType, index, cacheMode, false);
                maps[index].Modified = false;
            }
        }

        UpdateAllVerticalBounds();
        _locked = false;
        EmitSignal(SignalName.ResolutionChanged);
    }

    public void Reload()
    {
        string dirPath = ResourcePath.GetBaseDir();
        LoadData(dirPath, ResourceLoader.CacheMode.Ignore);
    }

    public string GetDataDir() => ResourcePath.GetBaseDir();

    private bool SaveMap(string dirPath, int mapType, int index)
    {
        var map = _maps[mapType][index];
        var im  = map.Image;

        if (im == null)
        {
            if (map.Texture != null)
                im = map.Texture.GetImage();
            else
                return true; // nothing to save
        }

        if (!DirAccess.DirExistsAbsolute(dirPath))
        {
            var err = DirAccess.MakeDirAbsolute(dirPath);
            if (err != Error.Ok) return false;
        }

        string fpath = dirPath.PathJoin(GetMapFilename(mapType, index));
        return SaveMapImage(fpath, mapType, im);
    }

    private bool SaveMapImage(string fpath, int mapType, Image im)
    {
        if (ChannelCanBeSavedAsPng(mapType))
        {
            fpath += ".png";
            return im.SavePng(fpath) == Error.Ok;
        }
        else
        {
            fpath += ".res";
            return ResourceSaver.Save(im, fpath) == Error.Ok;
        }
    }

    private bool LoadMap(string dir, int mapType, int index,
        ResourceLoader.CacheMode cacheMode, bool external)
    {
        string fpath = dir.PathJoin(GetMapFilename(mapType, index));
        var map = _maps[mapType][index];

        fpath += ChannelCanBeSavedAsPng(mapType) ? ".png" : ".res";

        var tex = ResourceLoader.Load(fpath, "", cacheMode);
        bool mustLoadImageInEditor = true;

        if (tex is Image imgTex)
        {
            map.Image = imgTex;
            tex = ImageTexture.CreateFromImage(map.Image);
            mustLoadImageInEditor = false;
        }

        bool textureChanged = tex != map.Texture;
        map.Texture = tex as ImageTexture;

        if (Engine.IsEditorHint() && mustLoadImageInEditor)
        {
            if (map.Image == null)
                map.Image = Image.LoadFromFile(ProjectSettings.GlobalizePath(fpath));
            else
                map.Image.Load(ProjectSettings.GlobalizePath(fpath));
            map.Image = EnsureMapFormat(map.Image, mapType, index);
        }

        if (mapType == ChannelHeight && map.Image != null)
            _resolution = map.Image.GetWidth();

        if (textureChanged)
            EmitSignal(SignalName.MapChanged, mapType, index);

        return true;
    }

    private Image EnsureMapFormat(Image im, int mapType, int index)
    {
        var fmt      = im.GetFormat();
        var expected = GetChannelFormat(mapType);
        if (fmt != expected)
        {
            if (expected == Image.Format.L8)
            {
                im.Convert(Image.Format.R8);
                im = Image.CreateFromData(im.GetWidth(), im.GetHeight(), false, Image.Format.L8, im.GetData());
            }
            else
            {
                im.Convert(expected);
            }
        }
        return im;
    }

    private void SaveMetadata(string path)
    {
        var data = new System.Collections.Generic.List<object>();
        for (int i = 0; i < _maps.Count; i++)
        {
            var mapsData = new System.Collections.Generic.List<object>();
            foreach (var m in _maps[i])
                mapsData.Add(new System.Collections.Generic.Dictionary<string, int> { { "id", m.Id } });
            data.Add(mapsData);
        }
        var root = new System.Collections.Generic.Dictionary<string, object> { { "version", MetaVersion }, { "maps", data } };
        string json = System.Text.Json.JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true });
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        f.StoreString(json);
    }

    private void LoadMetadata(string path)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        string text = f.GetAsText();
        var doc = System.Text.Json.JsonDocument.Parse(text);
        var root = doc.RootElement;

        var version = root.GetProperty("version").GetString();
        if (version != MetaVersion)
        {
            GD.PushError($"Terrain metadata version mismatch. Got {version}, expected {MetaVersion}");
            return;
        }

        var mapsJson = root.GetProperty("maps");
        for (int i = 0; i < mapsJson.GetArrayLength() && i < _maps.Count; i++)
        {
            var mapList  = _maps[i];
            var mapsData = mapsJson[i];
            int len      = mapsData.GetArrayLength();

            while (mapList.Count < len) mapList.Add(null);
            while (mapList.Count > len) mapList.RemoveAt(mapList.Count - 1);

            for (int j = 0; j < len; j++)
            {
                int id = mapsData[j].GetProperty("id").GetInt32();
                if (mapList[j] == null)
                    mapList[j] = new HtMap(id);
                else
                    mapList[j].Id = id;
            }
        }
    }

    // ── Raycast ────────────────────────────────────────────────────────────────
    public Vector2? CellRaycast(Vector3 rayOrigin, Vector3 rayDirection, float maxDistance)
    {
        // Simplified version – full implementation requires HT_Util.grid_raytrace_2d
        // which is a utility not included here. This stub performs a brute-force march.
        var heightmap = GetImage(ChannelHeight);
        if (heightmap == null) return null;

        float stepSize = 0.5f;
        var   pos      = rayOrigin;
        for (float t = 0; t < maxDistance; t += stepSize)
        {
            pos = rayOrigin + rayDirection * t;
            if (pos.X < 0 || pos.Z < 0 || pos.X >= _resolution || pos.Z >= _resolution)
                continue;
            float h = GetHeightAt((int)pos.X, (int)pos.Z);
            if (pos.Y <= h)
                return new Vector2(pos.X, pos.Z);
        }
        return null;
    }

    // ── Static helpers ─────────────────────────────────────────────────────────

    /// <summary>
    /// Given an arbitrary image size, returns the nearest valid terrain resolution
    /// (power-of-two + 1, clamped to [MinResolution, MaxResolution]).
    /// Mirrors GDScript's static get_adjusted_map_size().
    /// </summary>
    public static int GetAdjustedMapSize(int width, int height)
    {
        int wPo2 = HTUtil.NextPowerOfTwo(width  - 1) + 1;
        int hPo2 = HTUtil.NextPowerOfTwo(height - 1) + 1;
        int size = Mathf.Min(wPo2, hPo2);
        return Mathf.Clamp(size, MinResolution, MaxResolution);
    }

    public static Image.Format GetChannelFormat(int channel)
        => _mapTypes[channel].TextureFormat;

    public static string GetChannelName(int c) => _mapTypes[c].Name;

    public static string GetMapDebugName(int mapType, int index)
        => $"{GetChannelName(mapType)}[{index}]";

    public static string GetMapShaderParamName(int mapType, int index)
    {
        var param = _mapTypes[mapType].ShaderParamName;
        if (param is string s) return s;
        return ((string[])param)[index];
    }

    public static float DecodeHeightFromF(Color c)      => c.R;
    public static Color EncodeNormal(Vector3 n)
    {
        n = 0.5f * (n + Vector3.One);
        return new Color(n.X, n.Z, n.Y);
    }

    private const float V2UnitSteps = 1024f;
    private const float V2Min       = -8192f;
    private const float V2Df        = 255f / V2UnitSteps;

    public static float DecodeHeightFromRgb8Unorm(Color c)
        => (c.R * 0.25f + c.G * 64f + c.B * 16384f) * (4f * V2Df) + V2Min;

    public static Color EncodeHeightToRgb8Unorm(float h)
    {
        h -= V2Min;
        int iv = (int)(h * V2UnitSteps);
        int r  = iv % 256;
        int g  = (iv / 256) % 256;
        int b  = iv / 65536;
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }

    public static Image ConvertHeightmapToFloat(Image src, object logger)
    {
        var fmt = src.GetFormat();
        if (fmt == Image.Format.Rh)
        {
            var im = (Image)src.Duplicate();
            im.Convert(Image.Format.Rf);
            return im;
        }
        if (fmt == Image.Format.Rf)
            return (Image)src.Duplicate();
        if (fmt == Image.Format.Rgb8)
        {
            var im = Image.CreateEmpty(src.GetWidth(), src.GetHeight(), false, Image.Format.Rf);
            for (int y = 0; y < src.GetHeight(); y++)
                for (int x = 0; x < src.GetWidth(); x++)
                {
                    float hv = DecodeHeightFromRgb8Unorm(src.GetPixel(x, y));
                    im.SetPixel(x, y, new Color(hv, hv, hv, 1f));
                }
            return im;
        }
        return null;
    }

    public static void ConvertFloatHeightmapToRgb8(Image src, Image dst)
    {
        for (int y = 0; y < src.GetHeight(); y++)
            for (int x = 0; x < src.GetWidth(); x++)
                dst.SetPixel(x, y, EncodeHeightToRgb8Unorm(src.GetPixel(x, y).R));
    }

    // ── Private utilities ──────────────────────────────────────────────────────
    private string GetMapFilename(int mapType, int index)
    {
        string name = GetChannelName(mapType);
        int id      = _maps[mapType][index].Id;
        if (id > 0) name += (id + 1).ToString();
        return name;
    }

    private static bool ChannelCanBeSavedAsPng(int channel)
        => _mapTypes[channel].CanBeSavedAsPng;

    private static Color? GetMapDefaultFillColor(int mapType, int mapIndex)
    {
        var fill = _mapTypes[mapType].DefaultFill;
        if (fill == null)       return null;
        if (fill is Color c)    return c;
        var arr = (Color[])fill;
        return mapIndex == 0 ? arr[0] : arr[1];
    }

    private static Color GetPixelClamped(Image im, int x, int y)
    {
        x = Mathf.Clamp(x, 0, im.GetWidth()  - 1);
        y = Mathf.Clamp(y, 0, im.GetHeight() - 1);
        return im.GetPixel(x, y);
    }

    private static Image GetCroppedImage(Image src, int w, int h, Color? fill, Vector2 anchor)
    {
        var dst = Image.CreateEmpty(w, h, false, src.GetFormat());
        if (fill.HasValue) dst.Fill(fill.Value);
        dst.BlitRect(src, new Rect2I(0, 0, src.GetWidth(), src.GetHeight()), new Vector2I(0, 0));
        return dst;
    }

    private static int NextPowerOfTwo(int v)
    {
        v--;
        v |= v >> 1; v |= v >> 2; v |= v >> 4; v |= v >> 8; v |= v >> 16;
        return v + 1;
    }
}