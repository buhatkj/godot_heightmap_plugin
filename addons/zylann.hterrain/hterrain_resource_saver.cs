using Godot;

/// <summary>
/// Registers HTerrainData as a saveable Godot resource type via the ResourceFormatSaver API.
/// </summary>
[Tool]
public partial class HTerrainDataSaver : ResourceFormatSaver
{
    public override string[] _GetRecognizedExtensions(Resource res)
    {
        if (res is HTerrainData)
            return new[] { HTerrainData.MetaExtension };
        return System.Array.Empty<string>();
    }

    public override bool _Recognize(Resource res)
    {
        return res is HTerrainData;
    }

    public override Error _Save(Resource resource, string path, uint flags)
    {
        if (resource is HTerrainData data)
        {
            return data.SaveData(path.GetBaseDir()) ? Error.Ok : Error.Failed;
        }
        return Error.Failed;
    }
}