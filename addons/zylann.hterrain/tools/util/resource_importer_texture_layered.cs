using Godot;
using System;

/// <summary>
/// Constants for texture layered import configuration.
/// These represent settings not exposed by Godot for making .import files.
/// </summary>
[Tool]
public static class HTResourceImporterTextureLayered
{
	public const int CompressLossless = 0;
	public const int CompressLossy = 1;
	public const int CompressVramCompressed = 2;
	public const int CompressVramUncompressed = 3;
	public const int CompressBasisUniversal = 4;
}
