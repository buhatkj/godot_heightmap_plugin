using Godot;
using Godot.Collections;


[Tool]
public partial class HTPreviewGenerator : EditorResourcePreviewGenerator
{
	private readonly HTLoggerBase _logger;

	public HTPreviewGenerator()
	{
		_logger = HTLogger.GetFor(this);
	}

	public override ImageTexture _Generate(Resource res, Vector2I size, Dictionary metadata)
	{
		if (res == null || res is not HTerrainData terrainData)
			return null;

		var normalmap = terrainData.GetImage(HTerrainData.ChannelNormal);
		if (normalmap == null)
			return null;

		return GenerateInternal(normalmap, size);
	}

	public override ImageTexture _GenerateFromPath(string path, Vector2I size, Dictionary metadata)
	{
		if (!path.EndsWith("." + HTerrainData.MetaExtension))
			return null;

		var dataDir = path.GetBaseDir();
		var normalsFname = $"{HTerrainData.GetChannelName(HTerrainData.ChannelNormal)}.png";
		var normalsPath = dataDir.PathJoin(normalsFname);

		var normals = new Image();
		var err = normals.Load(ProjectSettings.GlobalizePath(normalsPath));
		if (err != Error.Ok)
		{
			_logger.Error($"Could not load '{normalsPath}', error {HTErrors.GetMessage(err)}");
			return null;
		}

		return GenerateInternal(normals, size);
	}

	public override bool _Handles(string type)
	{
		return type == "Resource";
	}

	private static ImageTexture GenerateInternal(Image normals, Vector2I size)
	{
		var im = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgb8);
		var lightDir = new Vector3(-1, -0.5f, -1).Normalized();

		for (int y = 0; y < im.GetHeight(); y++)
		{
			for (int x = 0; x < im.GetWidth(); x++)
			{
				float fx = (float)x / im.GetWidth();
				float fy = (float)(im.GetHeight() - y - 1) / im.GetHeight();
				int mx = (int)(fx * normals.GetWidth());
				int my = (int)(fy * normals.GetHeight());

				var n = DecodeNormal(normals.GetPixel(mx, my));
				float ndot = -n.Dot(lightDir);
				float gs = Mathf.Clamp(0.5f * ndot + 0.5f, 0.0f, 1.0f);
				var col = new Color(gs, gs, gs, 1.0f);
				im.SetPixel(x, y, col);
			}
		}

		return ImageTexture.CreateFromImage(im);
	}

	private static Vector3 DecodeNormal(Color c)
	{
		return new Vector3(2.0f * c.R - 1.0f, 2.0f * c.B - 1.0f, 2.0f * c.G - 1.0f);
	}
}
