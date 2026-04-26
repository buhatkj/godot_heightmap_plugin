using Godot;

/// <summary>
/// Registers HTerrainData as a loadable Godot resource type via the ResourceFormatLoader API.
/// </summary>
[Tool]
public partial class HTerrainDataLoader : ResourceFormatLoader
{
    public override string[] _GetRecognizedExtensions()
    {
        return new[] { HTerrainData.MetaExtension };
    }

    public override string _GetResourceType(string path)
    {
        string ext = path.GetExtension().ToLower();
        if (ext == HTerrainData.MetaExtension)
            return "Resource";
        return "";
    }

    public override bool _HandlesType(StringName typename)
    {
        return typename == "Resource";
    }

    public override Variant _Load(string path, string originalPath, bool useSubThreads, int cacheMode)
    {
        var res = new HTerrainData();
        res.LoadData(path.GetBaseDir());
        return res;
    }
}