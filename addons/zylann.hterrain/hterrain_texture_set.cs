using Godot;
using Godot.Collections;

/// <summary>
/// Stores the set of ground textures (or texture arrays) used by an HTerrain node.
/// </summary>
[Tool]
public partial class HTerrainTextureSet : Resource
{
    // ── Modes ──────────────────────────────────────────────────────────────────
    public const int ModeTextures      = 0;
    public const int ModeTextureArrays = 1;
    public const int ModeCount         = 2;

    // ── Source texture types ───────────────────────────────────────────────────
    public const int SrcTypeAlbedo    = 0;
    public const int SrcTypeBump      = 1;
    public const int SrcTypeNormal    = 2;
    public const int SrcTypeRoughness = 3;
    public const int SrcTypeCount     = 4;

    // ── Ground texture types ───────────────────────────────────────────────────
    public const int TypeAlbedoBump      = 0;
    public const int TypeNormalRoughness = 1;
    public const int TypeCount           = 2;

    private static readonly string[] _modeNames         = { "Textures", "TextureArrays" };
    private static readonly string[] _textureTypeNames  = { "albedo_bump", "normal_roughness" };
    private static readonly string[] _srcTypeNames      = { "albedo", "bump", "normal", "roughness" };
    private static readonly string[] _srcDefaultColors  = { "#ff000000", "#ff888888", "#ff8888ff", "#ffffffff" };
    private static readonly int[][] _typeToSrcTypes     = { new[] { SrcTypeAlbedo, SrcTypeBump }, new[] { SrcTypeNormal, SrcTypeRoughness } };

    // State
    private int _mode = ModeTextures;
    // [type][slot] => ImageTexture or TextureLayered
    private Godot.Collections.Array<Godot.Collections.Array> _textures = new()
    {
        new Godot.Collections.Array(),
        new Godot.Collections.Array()
    };

    // ── Static helpers ─────────────────────────────────────────────────────────
    public static string GetTextureTypeName(int tt)       => _textureTypeNames[tt];
    public static string GetSourceTextureTypeName(int tt) => _srcTypeNames[tt];
    public static string GetSourceTextureDefaultColorCode(int tt) => _srcDefaultColors[tt];
    public static string GetImportModeName(int mode)      => _modeNames[mode];
    public static int[]  GetSrcTypesFromType(int t)       => _typeToSrcTypes[t];

    public static int GetMaxSlotsForMode(int mode)
    {
        return mode switch
        {
            ModeTextures      => 4,
            ModeTextureArrays => 16,
            _                 => 0
        };
    }

    // ── Godot property serialisation ───────────────────────────────────────────
    public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetPropertyList()
    {
        return new Godot.Collections.Array<Godot.Collections.Dictionary>
        {
            new() { { "name", "mode" },     { "type", (int)Variant.Type.Int },   { "usage", (int)PropertyUsageFlags.Storage } },
            new() { { "name", "textures" }, { "type", (int)Variant.Type.Array }, { "usage", (int)PropertyUsageFlags.Storage } }
        };
    }

    public override Variant _Get(StringName key)
    {
        if (key == "mode")     return _mode;
        if (key == "textures") return _textures;
        return default;
    }

    public override bool _Set(StringName key, Variant value)
    {
        if (key == "mode")     { _mode = value.As<int>(); return true; }
        if (key == "textures") { _textures = value.As<Godot.Collections.Array<Godot.Collections.Array>>(); return true; }
        return false;
    }

    // ── API ────────────────────────────────────────────────────────────────────
    public int GetSlotsCount()
    {
        if (_mode == ModeTextures)
            return GetTextureCount();

        if (_mode == ModeTextureArrays)
        {
            var texArray = _textures[TypeAlbedoBump].Count > 0
                ? _textures[TypeAlbedoBump][0].As<TextureLayered>()
                : null;
            if (texArray == null)
            {
                texArray = _textures[TypeNormalRoughness].Count > 0
                    ? _textures[TypeNormalRoughness][0].As<TextureLayered>()
                    : null;
            }
            return texArray?.GetLayers() ?? 0;
        }

        GD.PushError("Unknown HTerrainTextureSet mode");
        return 0;
    }

    public int GetTextureCount() => _textures[TypeAlbedoBump].Count;

    public ImageTexture GetTexture(int slotIndex, int groundTextureType)
    {
        if (_mode == ModeTextureArrays) return null;
        if (_mode == ModeTextures)
        {
            var texs = _textures[groundTextureType];
            if (slotIndex >= texs.Count) return null;
            return texs[slotIndex].As<ImageTexture>();
        }
        GD.PushError("Unknown HTerrainTextureSet mode");
        return null;
    }

    public void SetTexture(int slotIndex, int groundTextureType, ImageTexture texture)
    {
        var texs = _textures[groundTextureType];
        if (texs[slotIndex].As<ImageTexture>() != texture)
        {
            texs[slotIndex] = texture;
            EmitChanged();
        }
    }

    public TextureLayered GetTextureArray(int groundTextureType)
    {
        if (_mode != ModeTextureArrays) return null;
        return _textures[groundTextureType][0].As<TextureLayered>();
    }

    public void SetTextureArray(int groundTextureType, TextureLayered texarray)
    {
        var texs = _textures[groundTextureType];
        if (texs[0].As<TextureLayered>() != texarray)
        {
            texs[0] = texarray;
            EmitChanged();
        }
    }

    public void SetTextureNull(int slotIndex, int groundTextureType)
        => SetTexture(slotIndex, groundTextureType, null);

    public void SetTextureArrayNull(int groundTextureType)
        => SetTextureArray(groundTextureType, null);

    public int GetMode() => _mode;

    public void SetMode(int mode)
    {
        _mode = mode;
        Clear();
    }

    public void Clear()
    {
        switch (_mode)
        {
            case ModeTextures:
                for (int type = 0; type < TypeCount; type++)
                    _textures[type] = new Godot.Collections.Array();
                break;

            case ModeTextureArrays:
                for (int type = 0; type < TypeCount; type++)
                {
                    _textures[type] = new Godot.Collections.Array();
                    _textures[type].Add(default(Variant)); // null placeholder
                }
                break;

            default:
                GD.PushError("Unknown HTerrainTextureSet mode");
                break;
        }
        EmitChanged();
    }

    public int InsertSlot(int i)
    {
        if (i == -1) i = GetTextureCount();
        for (int type = 0; type < TypeCount; type++)
            _textures[type].Insert(i, default(Variant));
        EmitChanged();
        return i;
    }

    public void RemoveSlot(int i)
    {
        if (i == -1) i = GetSlotsCount() - 1;
        for (int type = 0; type < TypeCount; type++)
            _textures[type].RemoveAt(i);
        EmitChanged();
    }

    public bool HasAnyTextures()
    {
        foreach (var texList in _textures)
        {
            foreach (var t in texList)
            {
                if (t.As<GodotObject>() != null)
                    return true;
            }
        }
        return false;
    }
}