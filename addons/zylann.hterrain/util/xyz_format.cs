using Godot;
using System.Collections.Generic;

/// <summary>
/// XYZ files are text files containing a list of 3D points.
/// They can be found in GIS software as an export format for heightmaps.
/// In order to turn it into a heightmap we may calculate bounds first
/// to find the origin and then set points in an image.
/// </summary>
[Tool]
public static class HTXYZFormat
{
	/// <summary>
	/// Loads bounds information from an XYZ file.
	/// </summary>
	public static HTXYZBounds LoadBounds(FileAccess f)
	{
		string line = f.GetLine();
		var floats = line.Split(" ");

		if (floats.Length < 2)
		{
			return new HTXYZBounds();
		}

		double minPosX = double.Parse(floats[0]);
		double minPosY = double.Parse(floats[1]);

		double maxPosX = minPosX;
		double maxPosY = minPosY;

		int lineCount = 1;

		while (!f.EofReached())
		{
			line = f.GetLine();

			if (line.Length < 2)
			{
				break;
			}

			floats = line.Split(" ");

			if (floats.Length < 2)
			{
				break;
			}

			double posX = double.Parse(floats[0]);
			double posY = double.Parse(floats[1]);

			minPosX = Mathf.Min((float)minPosX, (float)posX);
			minPosY = Mathf.Min((float)minPosY, (float)posY);

			maxPosX = Mathf.Max((float)maxPosX, (float)posX);
			maxPosY = Mathf.Max((float)maxPosY, (float)posY);

			lineCount += 1;
		}

		var bounds = new HTXYZBounds
		{
			MinX = minPosX,
			MinY = minPosY,
			MaxX = maxPosX,
			MaxY = maxPosY,
			LineCount = lineCount,
			ImageWidth = (int)(maxPosX - minPosX) + 1,
			ImageHeight = (int)(maxPosY - minPosY) + 1
		};

		return bounds;
	}

	/// <summary>
	/// Loads points into an image with existing dimensions and format.
	/// f must be positioned at the beginning of the series of points.
	/// If bounds is null, it will be computed.
	/// </summary>
	public static void LoadHeightmap(FileAccess f, Image dstImage, HTXYZBounds bounds)
	{
		var dstFormat = dstImage.GetFormat();
		GDCompat.Assert(dstFormat == Image.Format.Rf || dstFormat == Image.Format.Rh);

		if (bounds == null)
		{
			long fileBegin = f.GetPosition();
			bounds = LoadBounds(f);
			f.Seek(fileBegin);
		}

		double minPosX = bounds.MinX;
		double minPosY = bounds.MinY;
		int lineCount = bounds.LineCount;

		for (int i = 0; i < lineCount; i++)
		{
			string line = f.GetLine();
			var floats = line.Split(" ");

			if (floats.Length < 3)
			{
				continue;
			}

			int x = (int)(double.Parse(floats[0]) - minPosX);
			int y = (int)(double.Parse(floats[1]) - minPosY);

			if (x >= 0 && y >= 0 && x < dstImage.GetWidth() && y < dstImage.GetHeight())
			{
				float z = (float)double.Parse(floats[2]);
				dstImage.SetPixel(x, y, new Color(z, 0, 0, 1));
			}
		}
	}
}

/// <summary>
/// Stores bounds information for XYZ data.
/// Note: It is important for these to be double-precision floats,
/// GIS data can have large coordinates.
/// </summary>
public class HTXYZBounds
{
	public double MinX { get; set; } = 0.0;
	public double MinY { get; set; } = 0.0;

	public double MaxX { get; set; } = 0.0;
	public double MaxY { get; set; } = 0.0;

	public int LineCount { get; set; } = 0;

	public int ImageWidth { get; set; } = 0;
	public int ImageHeight { get; set; } = 0;
}