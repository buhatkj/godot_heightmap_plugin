using Godot;
using Godot.Collections;


[Tool]
public partial class HTPreviewGenerator : EditorResourcePreviewGenerator
{
	private HTLogger _logger;

	public HTPreviewGenerator()
	{
		_logger = HTLogger.GetFor(this);
	}

	public override Texture2D _Generate(Resource res, Vector2I size, Dictionary metadata)
	{
		if (res == null || res is not HTerrainData terrainData)
			return null;

		var normalmap = terrainData.GetImage(HTerrainData.ChannelNormal);
		if (normalmap == null)
			return null;

		return GenerateInternal(normalmap, size);
	}

	public override Texture2D _GenerateFromPath(string path, Vector2I size, Dictionary metadata)
	{
		if (!path.EndsWith("." + HTerrainData.MetaExtension))
			return null;

				var dataDir = path.GetBaseDir();
				var normalsFname = $"{HTerrainData.GetChannelName(HTerrainData.ChannelNormal)}.png";
				var normalsPath = dataDir.PathJoin(normalsFname);

				var normals = new Image();
				var err = normals.Load(normalsPath);
				if (err != Error.Ok)
				{
					logger.Error($"Could not load normal map at '{normalsPath}', error {err}");
					return null;
				}

				var globalFname = $"{HTerrainData.GetChannelName(HTerrainData.ChannelGlobalAlbedo)}.png";
				var globalPath = dataDir.PathJoin(globalFname);

				var global = new Image();
				var globalErr = global.Load(globalPath);
				if (globalErr != Error.Ok)
				{
					logger.Error($"Could not load global map at '{globalPath}', error {globalErr}");
					return null;
				}

				return new Godot.Collections.Array { normals, global };
			}
