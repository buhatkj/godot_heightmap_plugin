using Godot;
using Godot.Collections;
using GodotArray = Godot.Collections.Array;
using System;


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
	private HTLogger _logger;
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
			{ "heightmap", new Dictionary
				{
					{ "type", Variant.Type.String },
					{ "usage", "file" },
					{ "exts", new GodotArray { "raw", "png", "exr", "xyz" } }
				}
			},
			{ "raw_endianess", new Dictionary
				{
					{ "type", Variant.Type.Int },
					{ "usage", "enum" },
					{ "enum_items", new GodotArray
						{
							new GodotArray { (int)RawEndianness.RawLittleEndian, "Little Endian" },
							new GodotArray { (int)RawEndianness.RawBigEndian, "Big Endian" }
						}
					},
					{ "enabled", false }
				}
			},
			{ "bit_depth", new Dictionary
				{
					{ "type", Variant.Type.Int },
					{ "usage", "enum" },
					{ "enum_items", new GodotArray
						{
							new GodotArray { HTerrainData.BitDepth16, "16-bit" },
							new GodotArray { HTerrainData.BitDepth32, "32-bit" }
						}
					},
					{ "enabled", false }
				}
			},
			{ "min_height", new Dictionary
				{
					{ "type", Variant.Type.Float },
					{ "range", new Dictionary
						{
							{ "min", -2000.0f },
							{ "max", 2000.0f },
							{ "step", 0.01f }
						}
	