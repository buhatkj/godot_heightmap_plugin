using Godot;
using Godot.Collections;
using GodotArray = Godot.Collections.Array;
using System;
using System.Collections.Generic;

/// <summary>
/// Dialog for importing heightmaps, splatmaps, and colormaps into terrain.
/// Supports RAW, PNG, EXR, and XYZ formats with bit depth detection.
/// </summary>
[Tool]
public partial class HTImporterDialog : AcceptDialog
{
	private enum RawEndianness
	{
		RawLittleEndian = 0,
		RawBigEndian = 1
	}

	[Signal]
	public delegate void PermanentChangePerformedEventHandler(string message);

	private Label _errorsLabel;
	private Label _warningsLabel;
	private HTInspector _inspector;
	private HTLoggerBase _logger;
	private HTerrain _terrain = null;

	public HTImporterDialog()
	{
		_logger = HTLogger.GetFor(this);
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		_inspector = GetNode<HTInspector>("VBoxContainer/Inspector");
		_errorsLabel = GetNode<Label>("VBoxContainer/ColorRect/ScrollContainer/VBoxContainer/Errors");
		_warningsLabel = GetNode<Label>("VBoxContainer/ColorRect/ScrollContainer/VBoxContainer/Warnings");

		_inspector.SetPrototype(new Dictionary
		{
			{
				"heightmap",
				new Dictionary
				{
					{ "type", Variant.Type.String },
					{ "usage", "file" },
					{ "exts", new GodotArray { "raw", "png", "exr", "xyz" } }
				}
			},
			{
				"raw_endianess",
				new Dictionary
				{
					{ "type", Variant.Type.Int },
					{ "usage", "enum" },
					{
						"enum_items",
						new GodotArray
						{
							new GodotArray { (int)RawEndianness.RawLittleEndian, "Little Endian" },
							new GodotArray { (int)RawEndianness.RawBigEndian, "Big Endian" }
						}
					},
					{ "enabled", false }
				}
			},
			{
				"bit_depth",
				new Dictionary
				{
					{ "type", Variant.Type.Int },
					{ "usage", "enum" },
					{
						"enum_items",
						new GodotArray
						{
							new GodotArray { HTerrainData.BitDepth16, "16-bit" },
							new GodotArray { HTerrainData.BitDepth32, "32-bit" }
						}
					},
					{ "enabled", false }
				}
			},
			{
				"min_height",
				new Dictionary
				{
					{ "type", Variant.Type.Float },
					{
						"range",
						new Dictionary
						{
							{ "min", -2000.0f },
							{ "max", 2000.0f },
							{ "step", 0.01f }
						}
					},
					{ "default_value", 0.0f }
				}
			},
			{
				"max_height",
				new Dictionary
				{
					{ "type", Variant.Type.Float },
					{
						"range",
						new Dictionary
						{
							{ "min", -2000.0f },
							{ "max", 2000.0f },
							{ "step", 0.01f }
						}
					},
					{ "default_value", 400.0f }
				}
			},
			{
				"splatmap",
				new Dictionary
				{
					{ "type", Variant.Type.String },
					{ "usage", "file" },
					{ "exts", new GodotArray { "png" } }
				}
			},
			{
				"colormap",
				new Dictionary
				{
					{ "type", Variant.Type.String },
					{ "usage", "file" },
					{ "exts", new GodotArray { "png" } }
				}
			}
		});
	}

	public void SetTerrain(HTerrain pTerrain)
	{
		_terrain = pTerrain;
	}

	public override void _Notification(int pWhat)
	{
		if (pWhat == NotificationVisibilityChanged)
		{
			if (Visible && _inspector != null)
			{
				ClearFeedback();
			}
		}
	}

	private void ClearFeedback()
	{
		_errorsLabel.Text = "";
		_warningsLabel.Text = "";
	}

	private static string FormatFeedbacks(List<string> feedbacks)
	{
		var items = new List<string>();
		foreach (var s in feedbacks)
		{
			items.Add("- " + s);
		}
		return string.Join("", items);
	}

	private class ErrorCheckReport
	{
		public List<string> Errors = new();
		public List<string> Warnings = new();
	}

	private void ShowFeedback(ErrorCheckReport pRes)
	{
		foreach (var e in pRes.Errors)
		{
			_logger.Error(e);
		}

		foreach (var w in pRes.Warnings)
		{
			_logger.Warn(w);
		}

		ClearFeedback();

		if (pRes.Errors.Count > 0)
		{
			_errorsLabel.Text = FormatFeedbacks(pRes.Errors);
		}

		if (pRes.Warnings.Count > 0)
		{
			_warningsLabel.Text = FormatFeedbacks(pRes.Warnings);
		}
	}

	private void OnCheckButtonPressed()
	{
		var res = ValidateForm();
		ShowFeedback(res);
	}

	private void OnImportButtonPressed()
	{
		if (_terrain == null || _terrain.GetData() == null)
		{
			_logger.Error("Terrain or terrain data is null");
			return;
		}

		// Verify input to inform the user of potential issues
		var res = ValidateForm();
		ShowFeedback(res);

		if (res.Errors.Count != 0)
		{
			_logger.Debug("Cannot import due to errors, aborting");
			return;
		}

		var parms = new Dictionary();

		var heightmapPath = (string)_inspector.GetValue("heightmap");
		if (heightmapPath != "")
		{
			var endianess = (int)_inspector.GetValue("raw_endianess");
			parms[HTerrainData.ChannelHeight] = new Dictionary
			{
				{ "path", heightmapPath },
				{ "min_height", _inspector.GetValue("min_height") },
				{ "max_height", _inspector.GetValue("max_height") },
				{ "big_endian", endianess == (int)RawEndianness.RawBigEndian },
				{ "bit_depth", _inspector.GetValue("bit_depth") }
			};
		}

		var colormapPath = (string)_inspector.GetValue("colormap");
		if (colormapPath != "")
		{
			parms[HTerrainData.ChannelColor] = new Dictionary
			{
				{ "path", colormapPath }
			};
		}

		var splatmapPath = (string)_inspector.GetValue("splatmap");
		if (splatmapPath != "")
		{
			parms[HTerrainData.ChannelSplat] = new Dictionary
			{
				{ "path", splatmapPath }
			};
		}

		var data = _terrain.GetData();
		data.EditImportMaps(parms);
		EmitSignal(SignalName.PermanentChangePerformed, "Import maps");

		_logger.Debug("Terrain import finished");
		Hide();
	}

	private void OnCancelButtonPressed()
	{
		Hide();
	}

	private void OnInspectorPropertyChanged(string pKey, Variant pValue)
	{
		if (pKey == "heightmap")
		{
			var value = (string)pValue;
			var isRaw = value.GetExtension().ToLower() == "raw";
			_inspector.SetPropertyEnabled("raw_endianess", isRaw);
			_inspector.SetPropertyEnabled("bit_depth", isRaw);
			if (isRaw)
			{
				var bitDepth = EstimateBitDepthForRawFile(value);
				if (bitDepth == HTerrainData.BitDepthUndefined)
				{
					bitDepth = HTerrainData.BitDepth16;
				}
				_inspector.SetValue("bit_depth", bitDepth);
			}
		}
	}

	private static int EstimateBitDepthForRawFile(string pPath)
	{
		var ext = pPath.GetExtension().ToLower();
		if (ext == "raw")
		{
			var f = FileAccess.Open(pPath, FileAccess.ModeFlags.Read);
			if (f == null)
			{
				return HTerrainData.BitDepthUndefined;
			}

			var fileLen = f.GetLength();
			f = null;

			foreach (var bitDepth in new[] { HTerrainData.BitDepth16, HTerrainData.BitDepth32 })
			{
				var fileRes = HTUtil.IntegerSquareRoot(fileLen / (bitDepth / 8));
				if (fileRes > 0)
				{
					return bitDepth;
				}
			}
		}

		return HTerrainData.BitDepthUndefined;
	}

	private ErrorCheckReport ValidateForm()
	{
		var res = new ErrorCheckReport();

		var heightmapPath = (string)_inspector.GetValue("heightmap");
		var splatmapPath = (string)_inspector.GetValue("splatmap");
		var colormapPath = (string)_inspector.GetValue("colormap");
		var bitDepth = (int)_inspector.GetValue("bit_depth");

		if (colormapPath == "" && heightmapPath == "" && splatmapPath == "")
		{
			res.Errors.Add("No maps specified.");
			return res;
		}

		// If a heightmap is specified, it will override the size of the existing terrain.
		// If not specified, maps will have to match the resolution of the existing terrain.
		var heightmapSize = _terrain.GetData().GetResolution();

		if (heightmapPath != "")
		{
			var minHeight = (float)_inspector.GetValue("min_height");
			var maxHeight = (float)_inspector.GetValue("max_height");

			if (minHeight >= maxHeight)
			{
				res.Errors.Add("Minimum height must be lower than maximum height");
				// Returning early because min and max can be slid,
				// so we avoid loading other maps every time to do further checks.
				return res;
			}

			var imageSizeResult = LoadImageSize(heightmapPath, _logger, bitDepth);
			if (imageSizeResult.ErrorCode != Error.Ok)
			{
				res.Errors.Add($"Cannot open heightmap file: {imageSizeResult.ToString()}");
				return res;
			}

			var adjustedSize = HTerrainData.GetAdjustedMapSize(imageSizeResult.Width, imageSizeResult.Height);

			if (adjustedSize != imageSizeResult.Width)
			{
				res.Warnings.Add(
					"The square resolution deduced from heightmap file size is not power of two + 1." +
					"The heightmap will be cropped.");
			}

			heightmapSize = adjustedSize;
		}

		if (splatmapPath != "")
		{
			CheckMapSize(splatmapPath, "splatmap", heightmapSize, bitDepth, res, _logger);
		}

		if (colormapPath != "")
		{
			CheckMapSize(colormapPath, "colormap", heightmapSize, bitDepth, res, _logger);
		}

		return res;
	}

	private static void CheckMapSize(
		string pPath,
		string pMapName,
		int pHeightmapSize,
		int pBitDepth,
		ErrorCheckReport pRes,
		HTLoggerBase pLogger
	)
	{
		var sizeResult = LoadImageSize(pPath, pLogger, pBitDepth);
		if (sizeResult.ErrorCode != Error.Ok)
		{
			pRes.Errors.Add($"Cannot open {pMapName} file: {sizeResult.ToString()}");
			return;
		}

		var adjustedSize = HTerrainData.GetAdjustedMapSize(sizeResult.Width, sizeResult.Height);
		if (adjustedSize != pHeightmapSize)
		{
			pRes.Errors.Add(
				$"The {pMapName} must have the same resolution as the heightmap ({pHeightmapSize})");
		}
		else
		{
			if (adjustedSize != sizeResult.Width)
			{
				pRes.Warnings.Add(
					$"The square resolution deduced from {pMapName} file size is not power of two + 1." +
					$"The {pMapName} will be cropped.");
			}
		}
	}

	private class ImageSizeResult
	{
		public int Width = 0;
		public int Height = 0;
		public Error ErrorCode = Error.Ok;
		public string ErrorMessage = "";

		public override string ToString()
		{
			if (ErrorMessage != "")
			{
				return ErrorMessage;
			}
			return HTErrors.GetMessage((int)ErrorCode);
		}
	}

	private static ImageSizeResult LoadImageSize(string pPath, HTLoggerBase pLogger, int pBitDepth)
	{
		var ext = pPath.GetExtension().ToLower();
		var result = new ImageSizeResult();

		if (ext == "png" || ext == "exr")
		{
			// Godot can load these formats natively
			var im = Image.New();
			var err = im.Load(ProjectSettings.GlobalizePath(pPath));
			if (err != Error.Ok)
			{
				pLogger.Error($"An error occurred loading image '{pPath}', code {(int)err}");
				result.ErrorCode = err;
				return result;
			}

			result.Width = im.GetWidth();
			result.Height = im.GetHeight();
			return result;
		}
		else if (ext == "raw")
		{
			var f = FileAccess.Open(pPath, FileAccess.ModeFlags.Read);
			if (f == null)
			{
				var err = FileAccess.GetOpenError();
				pLogger.Error($"Error opening file {pPath}");
				result.ErrorCode = err;
				return result;
			}

			// Assume the raw data is square, so its size is function of file length
			var flen = f.GetLength();
			f = null;
			var sizePx = HTUtil.IntegerSquareRoot(flen / (pBitDepth / 8));
			if (sizePx == -1)
			{
				result.ErrorCode = Error.InvalidData;
				result.ErrorMessage = "RAW image is not square or your bit depth choice is incorrect…";
				return result;
			}

			pLogger.Debug($"Deduced RAW heightmap resolution: {sizePx}*{sizePx}, for a length of {flen}");

			result.Width = sizePx;
			result.Height = sizePx;
			return result;
		}
		else if (ext == "xyz")
		{
			var f = FileAccess.Open(pPath, FileAccess.ModeFlags.Read);
			if (f == null)
			{
				var err = FileAccess.GetOpenError();
				pLogger.Error($"Error opening file {pPath}");
				result.ErrorCode = err;
				return result;
			}

			var bounds = HTXyzFormat.LoadBounds(f);

			result.Width = bounds.ImageWidth;
			result.Height = bounds.ImageHeight;
			return result;
		}
		else
		{
			result.ErrorCode = Error.FileUnrecognized;
			return result;
		}
	}
}
