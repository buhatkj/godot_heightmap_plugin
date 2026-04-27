using Godot;
using System;

/// <summary>
/// Constants for texture import configuration.
/// These represent settings not exposed by Godot for making .import files.
/// </summary>
[Tool]
public static class HTResourceImporterTexture
{
	public const int CompressLossless = 0;
	public const int CompressLossy = 1;
	public const int CompressVramCompressed = 2;
	public const int CompressVramUncompressed = 3;
	public const int CompressBasisUniversal = 4;

	public const int RoughnessDetect = 0;
	public const int RoughnessDisabled = 1;
	// Godot internally subtracts 2 to magically obtain a `Image.RoughnessChannel` enum
	// (also not exposed)
	public const int RoughnessRed = 2;
	public const int RoughnessGreen = 3;
	public const int RoughnessBlue = 4;
	public const int RoughnessAlpha = 5;
	public const int RoughnessGray = 6;
}
