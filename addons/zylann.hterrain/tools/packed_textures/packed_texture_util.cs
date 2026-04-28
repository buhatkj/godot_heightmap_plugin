using Godot;
using System;
using Godot.Collections;

/// <summary>
/// Utility class for generating packed textures from multiple image sources.
/// Supports channel packing (RGB, alpha, RGBA) and normalmap Y-flip transformation.
/// </summary>
[Tool]
public static class HTPackedTextureUtil
{
	private static readonly string[] TransformParams = new string[] { "normalmap_flip_y" };

	/// <summary>
	/// Generates a packed image from multiple source images and color values.
	///
	/// Sources dictionary format:
	/// {
	///     "a": "path_to_image_where_red_channel_will_be_stored_in_alpha.png",
	///     "rgb": "path_to_image_where_rgb_channels_will_be_stored.png",
	///     "rgba": "path_to_image.png",
	///     "rgb": "#hexcolor"
	/// }
	/// </summary>
	public static HTResult GenerateImage(Dictionary sources, int resolution, HTLoggerBase logger)
	{
		var image = Image.CreateEmpty(resolution, resolution, true, Image.Format.Rgba8);

		bool flipNormalmapY = false;

		// TODO Accelerate with GDNative
		foreach (var key in sources.Keys)
		{
			string keyStr = key.ToString();

			if (System.Array.IndexOf(TransformParams, keyStr) >= 0)
			{
				continue;
			}

			string srcPath = sources[key].ToString();

			logger.Debug($"Processing source \"{srcPath}\"");

			Image srcImage;
			if (srcPath.BeginsWith("#"))
			{
				// Plain color
				var col = new Color(srcPath);
				srcImage = Image.CreateEmpty(resolution, resolution, false, Image.Format.Rgba8);
				srcImage.Fill(col);
			}
			else
			{
				// File
				srcImage = new Image();
				var err = srcImage.Load(ProjectSettings.GlobalizePath(srcPath));
				if (err != Error.Ok)
				{
					return new HTResult(false,
						$"Could not open file \"{srcPath}\": {HTErrors.GetMessage(err)}")
						.WithValue((int)err);
				}
				srcImage.Decompress();
			}

			srcImage.Resize(image.GetWidth(), image.GetHeight());

			// TODO Support more channel configurations
			if (keyStr == "rgb")
			{
				for (int y = 0; y < image.GetHeight(); y++)
				{
					for (int x = 0; x < image.GetWidth(); x++)
					{
						var dstCol = image.GetPixel(x, y);
						float a = dstCol.A;
						dstCol = srcImage.GetPixel(x, y);
						dstCol.A = a;
						image.SetPixel(x, y, dstCol);
					}
				}
			}
			else if (keyStr == "a")
			{
				for (int y = 0; y < image.GetHeight(); y++)
				{
					for (int x = 0; x < image.GetWidth(); x++)
					{
						var dstCol = image.GetPixel(x, y);
						dstCol.A = srcImage.GetPixel(x, y).R;
						image.SetPixel(x, y, dstCol);
					}
				}
			}
			else if (keyStr == "rgba")
			{
				image.BlitRect(srcImage,
					new Rect2I(0, 0, image.GetWidth(), image.GetHeight()),
					Vector2I.Zero);
			}
		}

		if (sources.ContainsKey("normalmap_flip_y") && (bool)sources["normalmap_flip_y"])
		{
			FlipNormalmapY(image);
		}

		return new HTResult(true).WithValue(image);
	}

	private static void FlipNormalmapY(Image image)
	{
		for (int y = 0; y < image.GetHeight(); y++)
		{
			for (int x = 0; x < image.GetWidth(); x++)
			{
				var col = image.GetPixel(x, y);
				col.G = 1.0f - col.G;
				image.SetPixel(x, y, col);
			}
		}
	}
}
