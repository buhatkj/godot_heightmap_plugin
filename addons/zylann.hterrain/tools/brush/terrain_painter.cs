using Godot;
using System;
using System.Collections.Generic;
using GodotDict = Godot.Collections.Dictionary;

[Tool]
public partial class HTTerrainPainter : Node
{
	public const int MODE_RAISE = 0;
	public const int MODE_LOWER = 1;
	public const int MODE_SMOOTH = 2;
	public const int MODE_FLATTEN = 3;
	public const int MODE_SPLAT = 4;
	public const int MODE_COLOR = 5;
	public const int MODE_MASK = 6;
	public const int MODE_DETAIL = 7;
	public const int MODE_LEVEL = 8;
	public const int MODE_ERODE = 9;
	public const int MODE_COUNT = 10;

	public class ModifiedMap
	{
		public int MapType = 0;
		public int MapIndex = 0;
		public int PainterIndex = 0;
	}

	[Signal]
	public delegate void FlattenHeightChangedEventHandler();

	private HTPainter[] _painters = new HTPainter[4];
	private HTBrush _brush = new HTBrush();

	private Color _color = new Color(1, 0, 0, 1);
	private bool _maskFlag = false;
	private int _mode = MODE_RAISE;
	private float _flattenHeight = 0.0f;
	private int _detailIndex = 0;
	private float _detailDensity = 1.0f;
	private int _textureIndex = 0;
	private float _slopeLimitLowAngle = 0.0f;
	private float _slopeLimitHighAngle = Mathf.Pi / 2.0f;

	private List<ModifiedMap> _modifiedMaps = new List<ModifiedMap>();
	private HTerrain _terrain;
	private HTLoggerBase _logger;

	public override void _EnterTree()
	{
		_logger = HTLogger.GetFor(this);

		for (int i = 0; i < 4; i++)
		{
			var p = new HTPainter();
			// The name is just for debugging
			p.Name = $"Painter{i}";
			var painterIndex = i;
			p.TextureRegionChanged += (rect) => OnPainterTextureRegionChanged(rect, painterIndex);
			AddChild(p);
			_painters[i] = p;
		}
	}

	public HTBrush GetBrush()
	{
		return _brush;
	}

	public int GetBrushSize()
	{
		return _brush.GetSize();
	}

	public void SetBrushSize(int s)
	{
		_brush.SetSize(s);
	}

	public void SetBrushTexture(Texture2D texture)
	{
		_brush.SetShapes(new Texture2D[] { texture });
	}

	public float GetOpacity()
	{
		return _brush.GetOpacity();
	}

	public void SetOpacity(float opacity)
	{
		_brush.SetOpacity(opacity);
	}

	public void SetFlattenHeight(float h)
	{
		if (h == _flattenHeight)
		{
			return;
		}
		_flattenHeight = h;
		EmitSignal(SignalName.FlattenHeightChanged);
	}

	public float GetFlattenHeight()
	{
		return _flattenHeight;
	}

	public void SetColor(Color c)
	{
		_color = c;
	}

	public Color GetColor()
	{
		return _color;
	}

	public void SetMaskFlag(bool m)
	{
		_maskFlag = m;
	}

	public bool GetMaskFlag()
	{
		return _maskFlag;
	}

	public void SetDetailDensity(float d)
	{
		_detailDensity = Mathf.Clamp(d, 0.0f, 1.0f);
	}

	public float GetDetailDensity()
	{
		return _detailDensity;
	}

	public void SetDetailIndex(int di)
	{
		_detailIndex = di;
	}

	public void SetTextureIndex(int i)
	{
		_textureIndex = i;
	}

	public int GetTextureIndex()
	{
		return _textureIndex;
	}

	public float GetSlopeLimitLowAngle()
	{
		return _slopeLimitLowAngle;
	}

	public float GetSlopeLimitHighAngle()
	{
		return _slopeLimitHighAngle;
	}

	public void SetSlopeLimitAngles(float low, float high)
	{
		_slopeLimitLowAngle = low;
		_slopeLimitHighAngle = high;
	}

	public bool IsOperationPending()
	{
		foreach (var p in _painters)
		{
			if (p.IsOperationPending())
			{
				return true;
			}
		}
		return false;
	}

	public bool HasModifiedChunks()
	{
		foreach (var p in _painters)
		{
			if (p.HasModifiedChunks())
			{
				return true;
			}
		}
		return false;
	}

	public int GetUndoChunkSize()
	{
		return HTPainter.UNDO_CHUNK_SIZE;
	}

	public GodotDict Commit()
	{
		GD.AssertMsg(_terrain.GetData() != null, "Terrain data must not be null");
		var terrainData = _terrain.GetData();
		GD.AssertMsg(!terrainData.IsLocked(), "Terrain data must not be locked");

		var changes = new Godot.Collections.Array();
		Godot.Collections.Array chunkPositions = null;

		GD.AssertMsg(_modifiedMaps.Count > 0, "Must have modified maps");

		foreach (var mm in _modifiedMaps)
		{
			var painter = _painters[mm.PainterIndex];
			var info = painter.CommitModifiedChunks();

			// Note, positions are always the same for each map
			chunkPositions = (Godot.Collections.Array)info["chunk_positions"];

			var change = new Dictionary();
			change["map_type"] = mm.MapType;
			change["map_index"] = mm.MapIndex;
			change["chunk_initial_datas"] = info["chunk_initial_datas"];
			change["chunk_final_datas"] = info["chunk_final_datas"];
			changes.Add(change);

			var cs = GetUndoChunkSize();
			foreach (var pos in chunkPositions)
			{
				var posVec2 = (Vector2)pos;
				var rect = new Rect2(posVec2 * cs, new Vector2(cs, cs));
				terrainData.NotifyRegionChange(rect, mm.MapType, mm.MapIndex, false, true);
			}
		}

		GD.AssertMsg(!HasModifiedChunks(), "Must have consumed all modified chunks");

		var result = new Dictionary();
		result["chunk_positions"] = chunkPositions;
		result["maps"] = changes;
		return result;
	}

	public void SetMode(int mode)
	{
		GD.AssertMsg(mode >= 0 && mode < MODE_COUNT, "Mode must be valid");
		_mode = mode;
	}

	public int GetMode()
	{
		return _mode;
	}

	public void SetTerrain(HTerrain terrain)
	{
		if (terrain == _terrain)
		{
			return;
		}
		_terrain = terrain;
		// It's important to release resources here,
		// otherwise Godot keeps modified terrain maps in memory and "reloads" them like that
		// next time we reopen the scene, even if we didn't save it
		foreach (var p in _painters)
		{
			p.SetImage(null, null);
			p.ClearBrushShaderParams();
		}
	}

	// This may be called from an `_input` callback.
	// Returns `true` if any change was performed.
	public bool PaintInput(Vector2 position, float pressure, bool shiftPressed)
	{
		GD.AssertMsg(_terrain.GetData() != null, "Terrain data must not be null");
		var data = _terrain.GetData();
		GD.AssertMsg(!data.IsLocked(), "Terrain data must not be locked");

		if (!_brush.ConfigurePaintInput(_painters, position, pressure))
		{
			// Sometimes painting may not happen due to frequency options
			return false;
		}

		_modifiedMaps.Clear();

		switch (_mode)
		{
			case MODE_RAISE:
				PaintHeight(data, position, shiftPressed ? -1.0f : 1.0f);
				break;

			case MODE_LOWER:
				PaintHeight(data, position, shiftPressed ? 1.0f : -1.0f);
				break;

			case MODE_SMOOTH:
				PaintSmooth(data, position);
				break;

			case MODE_FLATTEN:
				PaintFlatten(data, position);
				break;

			case MODE_LEVEL:
				PaintLevel(data, position);
				break;

			case MODE_ERODE:
				PaintErode(data, position);
				break;

			case MODE_SPLAT:
				if (_terrain.IsUsingIndexedSplatmap())
				{
					PaintSplatIndexed(data, position);
				}
				else
				{
					var splatmapCount = _terrain.GetUsedSplatmapsCount();
					switch (splatmapCount)
					{
						case 1:
							PaintSplat4(data, position);
							break;
						case 4:
							PaintSplat16(data, position);
							break;
					}
				}
				break;

			case MODE_COLOR:
				PaintColor(data, position, shiftPressed);
				break;

			case MODE_MASK:
				PaintMask(data, position, shiftPressed);
				break;

			case MODE_DETAIL:
				PaintDetail(data, position, shiftPressed);
				break;

			default:
				_logger.Error($"Unknown mode {_mode}");
				break;
		}

		GD.AssertMsg(_modifiedMaps.Count > 0, "Must ha