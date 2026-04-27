using Godot;
using System;
using Godot.Collections;
using System.Collections.Generic;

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
		Image image = Image.Create(resolution, resolution, true, Image.Format.Rgba8);

		bool flipNormalmapY = false;

		// TODO Accelerate with GDNative
		foreach (var key in sources.Keys)
		{
			string keyStr = key.ToString();

			if (System.Array.IndexOf(TransformPa