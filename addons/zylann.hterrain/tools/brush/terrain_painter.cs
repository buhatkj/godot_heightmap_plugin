using Godot;
using System.Collections.Generic;
using GodotDict = Godot.Collections.Dictionary;

[Tool]
public partial class HTTerrainPainter : Node
{
	public const int ModeRaise  = 0;
	public const int ModeLower  = 1;
	public const int ModeSmooth = 2;
	public const int ModeFlatten = 3;
	public const int ModeSplat  = 4;
	public const int ModeColor  = 5;
	public const int ModeMask   = 6;
	public const int ModeDetail = 7;
	public const int ModeLevel  = 8;
	public const int ModeErode  = 9;
	public const int ModeCount  = 10;

	public class ModifiedMap
	{
		public int MapType      = 0;
		public int MapIndex     = 0;
		public int PainterIndex = 0;
	}

	[Signal]
	public delegate void FlattenHeightChangedEventHandler();

	private HTPainter[] _painters = new HTPainter[4];
	private HTBrush     _brush    = new HTBrush();

	private Color _color              = new Color(1, 0, 0, 1);
	private bool  _maskFlag           = false;
	private int   _mode               = ModeRaise;
	private float _flattenHeight      = 0f;
	private int   _detailIndex        = 0;
	private float _detailDensity      = 1f;
	private int   _textureIndex       = 0;
	private float _slopeLimitLowAngle = 0f;
	private float _slopeLimitHighAngle = Mathf.Pi / 2f;

	private List<ModifiedMap> _modifiedMaps = new();
	private HTerrain          _terrain;
	private HTLoggerBase      _logger;

	public override void _EnterTree()
	{
		_logger = HTLogger.GetFor(this);

		for (int i = 0; i < 4; i++)
		{
			var p = new HTPainter();
			p.Name = $"Painter{i}";
			int painterIndex = i;
			p.TextureRegionChanged += (rect) => OnPainterTextureRegionChanged(rect, painterIndex);
			AddChild(p);
			_painters[i] = p;
		}
	}

	// ── Brush access ─────────────────────────────────────────────────────────
	public HTBrush GetBrush()         => _brush;
	public int     GetBrushSize()     => _brush.GetSize();
	public void    SetBrushSize(int s) => _brush.SetSize(s);

	public void SetBrushTexture(ImageTexture texture)
		=> _brush.SetShapes(new ImageTexture[] { texture });

	public float GetOpacity()         => _brush.GetOpacity();
	public void  SetOpacity(float o)  => _brush.SetOpacity(o);

	// ── Properties ────────────────────────────────────────────────────────────
	public void SetFlattenHeight(float h)
	{
		if (h == _flattenHeight) return;
		_flattenHeight = h;
		EmitSignal(SignalName.FlattenHeightChanged);
	}
	public float GetFlattenHeight() => _flattenHeight;

	public void  SetColor(Color c)   => _color = c;
	public Color GetColor()          => _color;

	public void SetMaskFlag(bool m) => _maskFlag = m;
	public bool GetMaskFlag()       => _maskFlag;

	public void  SetDetailDensity(float d) => _detailDensity = Mathf.Clamp(d, 0f, 1f);
	public float GetDetailDensity()        => _detailDensity;

	public void SetDetailIndex(int di) => _detailIndex = di;

	public void SetTextureIndex(int i) => _textureIndex = i;
	public int  GetTextureIndex()      => _textureIndex;

	public float GetSlopeLimitLowAngle()  => _slopeLimitLowAngle;
	public float GetSlopeLimitHighAngle() => _slopeLimitHighAngle;
	public void  SetSlopeLimitAngles(float low, float high)
	{
		_slopeLimitLowAngle  = low;
		_slopeLimitHighAngle = high;
	}

	public void SetMode(int mode)
	{
		GDCompat.Assert(mode >= 0 && mode < ModeCount);
		_mode = mode;
	}
	public int GetMode() => _mode;

	public void SetTerrain(HTerrain terrain)
	{
		if (terrain == _terrain) return;
		_terrain = terrain;
		foreach (var p in _painters)
		{
			p.SetImage(null, null);
			p.ClearBrushShaderParams();
		}
	}

	// ── Operation state ───────────────────────────────────────────────────────
	public bool IsOperationPending()
	{
		foreach (var p in _painters)
			if (p.IsOperationPending()) return true;
		return false;
	}

	public bool HasModifiedChunks()
	{
		foreach (var p in _painters)
			if (p.HasModifiedChunks()) return true;
		return false;
	}

	public int GetUndoChunkSize() => HTPainter.UNDO_CHUNK_SIZE;

	/// <summary>
	/// Flushes modified chunks from all painters and returns a change dictionary
	/// for use with UndoRedo.
	/// </summary>
	public GodotDict Commit()
	{
		GDCompat.Assert(_terrain?.GetData() != null, "Terrain data must not be null");
		var terrainData = _terrain.GetData();
		GDCompat.Assert(!terrainData.IsLocked(), "Terrain data must not be locked");
		GDCompat.Assert(_modifiedMaps.Count > 0, "Must have modified maps after painting");

		var changes         = new Godot.Collections.Array();
		Godot.Collections.Array chunkPositions = null;

		foreach (var mm in _modifiedMaps)
		{
			var painter = _painters[mm.PainterIndex];
			var info    = painter.Commit();

			chunkPositions = (Godot.Collections.Array)info["chunk_positions"];

			changes.Add(new GodotDict
			{
				{ "map_type",            mm.MapType },
				{ "map_index",           mm.MapIndex },
				{ "chunk_initial_datas", info["chunk_initial_datas"] },
				{ "chunk_final_datas",   info["chunk_final_datas"] }
			});

			int cs = GetUndoChunkSize();
			foreach (Godot.Vector2 pos in chunkPositions)
			{
				var rect = new Rect2(pos * cs, new Vector2(cs, cs));
				terrainData.NotifyRegionChange(rect, mm.MapType, mm.MapIndex, false, true);
			}
		}

		GDCompat.Assert(!HasModifiedChunks(), "commit() should have consumed all modified chunks");

		return new GodotDict
		{
			{ "chunk_positions", chunkPositions },
			{ "maps",            changes }
		};
	}

	/// <summary>
	/// Applies a single paint stroke at the given terrain-space position.
	/// Returns true if any change was applied.
	/// </summary>
	public bool PaintInput(Vector2 position, float pressure, bool shiftPressed)
	{
		GDCompat.Assert(_terrain?.GetData() != null, "Terrain data must not be null");
		var data = _terrain.GetData();
		GDCompat.Assert(!data.IsLocked(), "Terrain data must not be locked");

		if (!_brush.ConfigurePaintInput(_painters, position, pressure))
			return false;

		_modifiedMaps.Clear();

		switch (_mode)
		{
			case ModeRaise:
				PaintHeight(data, position, shiftPressed ? -1f : 1f);
				break;
			case ModeLower:
				PaintHeight(data, position, shiftPressed ? 1f : -1f);
				break;
			case ModeSmooth:
				PaintSmooth(data, position);
				break;
			case ModeFlatten:
				PaintFlatten(data, position);
				break;
			case ModeLevel:
				PaintLevel(data, position);
				break;
			case ModeErode:
				PaintErode(data, position);
				break;
			case ModeSplat:
				if (_terrain.IsUsingIndexedSplatmap())
				{
					PaintSplatIndexed(data, position);
				}
				else
				{
					int splatmapCount = _terrain.GetUsedSplatmapsCount();
					if (splatmapCount == 1)
						PaintSplat4(data, position);
					else if (splatmapCount == 4)
						PaintSplat16(data, position);
				}
				break;
			case ModeColor:
				PaintColor(data, position, shiftPressed);
				break;
			case ModeMask:
				PaintMask(data, position, shiftPressed);
				break;
			case ModeDetail:
				PaintDetail(data, position, shiftPressed);
				break;
			default:
				_logger.Error($"Unknown mode {_mode}");
				break;
		}

		GDCompat.Assert(_modifiedMaps.Count > 0, "At least one map should be modified after paint");
		return true;
	}

	// ── Event handler ─────────────────────────────────────────────────────────
	private void OnPainterTextureRegionChanged(Rect2 rect, int painterIndex)
	{
		var data = _terrain?.GetData();
		if (data == null) return;
		foreach (var mm in _modifiedMaps)
		{
			if (mm.PainterIndex == painterIndex)
			{
				data.NotifyRegionChange(rect, mm.MapType, mm.MapIndex, false, false);
				break;
			}
		}
	}

	// ── Paint helpers ─────────────────────────────────────────────────────────
	private void PaintHeight(HTerrainData data, Vector2 position, float factor)
	{
		var image   = data.GetImage(HTerrainData.ChannelHeight);
		var texture = data.GetTexture(HTerrainData.ChannelHeight, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelHeight, MapIndex = 0, PainterIndex = 0 }
		};

		float raiseStrength = 10f + _brush.GetSize();
		float delta         = factor * (2f / 60f) * raiseStrength;

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/raise.gdshader"));
		p.SetBrushShaderParam("u_factor", delta);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintSmooth(HTerrainData data, Vector2 position)
	{
		var image   = data.GetImage(HTerrainData.ChannelHeight);
		var texture = data.GetTexture(HTerrainData.ChannelHeight, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelHeight, MapIndex = 0, PainterIndex = 0 }
		};

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/smooth.gdshader"));
		p.SetBrushShaderParam("u_factor", 1f);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintFlatten(HTerrainData data, Vector2 position)
	{
		var image   = data.GetImage(HTerrainData.ChannelHeight);
		var texture = data.GetTexture(HTerrainData.ChannelHeight, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelHeight, MapIndex = 0, PainterIndex = 0 }
		};

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/flatten.gdshader"));
		p.SetBrushShaderParam("u_flatten_value", _flattenHeight);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintLevel(HTerrainData data, Vector2 position)
	{
		var image   = data.GetImage(HTerrainData.ChannelHeight);
		var texture = data.GetTexture(HTerrainData.ChannelHeight, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelHeight, MapIndex = 0, PainterIndex = 0 }
		};

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/level.gdshader"));
		p.SetBrushShaderParam("u_factor", 10f / 60f);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintErode(HTerrainData data, Vector2 position)
	{
		var image   = data.GetImage(HTerrainData.ChannelHeight);
		var texture = data.GetTexture(HTerrainData.ChannelHeight, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelHeight, MapIndex = 0, PainterIndex = 0 }
		};

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/erode.gdshader"));
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintSplat4(HTerrainData data, Vector2 position)
	{
		var image            = data.GetImage(HTerrainData.ChannelSplat);
		var texture          = data.GetTexture(HTerrainData.ChannelSplat, 0, true);
		var heightmapTexture = data.GetTexture(HTerrainData.ChannelHeight, 0);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelSplat, MapIndex = 0, PainterIndex = 0 }
		};

		var splat = new Color(0f, 0f, 0f, 0f);
		if      (_textureIndex == 0) splat.R = 1f;
		else if (_textureIndex == 1) splat.G = 1f;
		else if (_textureIndex == 2) splat.B = 1f;
		else if (_textureIndex == 3) splat.A = 1f;

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/splat4.gdshader"));
		p.SetBrushShaderParam("u_splat", splat);
		SetSlopeLimitShaderParams(p, heightmapTexture);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintSplatIndexed(HTerrainData data, Vector2 position)
	{
		int[] mapTypes = { HTerrainData.ChannelSplatIndex, HTerrainData.ChannelSplatWeight };
		_modifiedMaps  = new List<ModifiedMap>();

		var textures = new ImageTexture[2];
		for (int mode = 0; mode < 2; mode++)
			textures[mode] = data.GetTexture(mapTypes[mode], 0, true);

		for (int mode = 0; mode < 2; mode++)
		{
			var image = data.GetImage(mapTypes[mode]);
			_modifiedMaps.Add(new ModifiedMap
			{
				MapType      = mapTypes[mode],
				MapIndex     = 0,
				PainterIndex = mode
			});

			var p = _painters[mode];
			p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/splat_indexed.gdshader"));
			p.SetBrushShaderParam("u_mode",          mode);
			p.SetBrushShaderParam("u_index_map",     textures[0]);
			p.SetBrushShaderParam("u_weight_map",    textures[1]);
			p.SetBrushShaderParam("u_texture_index", _textureIndex);
			p.SetImage(image, textures[mode]);
			p.PaintInput(position);
		}
	}

	private void PaintSplat16(HTerrainData data, Vector2 position)
	{
		while (data.GetMapCount(HTerrainData.ChannelSplat) < 4)
			data.EditAddMap(HTerrainData.ChannelSplat);

		var splats = new Color[4];
		for (int i = 0; i < 4; i++) splats[i] = new Color(0f, 0f, 0f, 0f);

		int splatGroup   = _textureIndex / 4;
		int splatChannel = _textureIndex % 4;
		var sc = splats[splatGroup];
		if      (splatChannel == 0) sc.R = 1f;
		else if (splatChannel == 1) sc.G = 1f;
		else if (splatChannel == 2) sc.B = 1f;
		else if (splatChannel == 3) sc.A = 1f;
		splats[splatGroup] = sc;

		var textures = new ImageTexture[4];
		for (int i = 0; i < 4; i++)
			textures[i] = data.GetTexture(HTerrainData.ChannelSplat, i, true);

		var heightmapTexture = data.GetTexture(HTerrainData.ChannelHeight, 0);
		_modifiedMaps        = new List<ModifiedMap>();

		for (int i = 0; i < 4; i++)
		{
			var image   = data.GetImage(HTerrainData.ChannelSplat, i);
			var texture = textures[i];

			_modifiedMaps.Add(new ModifiedMap
			{
				MapType      = HTerrainData.ChannelSplat,
				MapIndex     = i,
				PainterIndex = i
			});

			var otherSplatmaps = new List<ImageTexture>();
			for (int j = 0; j < 4; j++)
				if (j != i) otherSplatmaps.Add(textures[j]);

			var p = _painters[i];
			p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/splat16.gdshader"));
			p.SetBrushShaderParam("u_splat",           splats[i]);
			p.SetBrushShaderParam("u_other_splatmap_1", otherSplatmaps[0]);
			p.SetBrushShaderParam("u_other_splatmap_2", otherSplatmaps[1]);
			p.SetBrushShaderParam("u_other_splatmap_3", otherSplatmaps[2]);
			SetSlopeLimitShaderParams(p, heightmapTexture);
			p.SetImage(image, texture);
			p.PaintInput(position);
		}
	}

	private void PaintColor(HTerrainData data, Vector2 position, bool shiftPressed)
	{
		var image   = data.GetImage(HTerrainData.ChannelColor);
		var texture = data.GetTexture(HTerrainData.ChannelColor, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelColor, MapIndex = 0, PainterIndex = 0 }
		};

		var p     = _painters[0];
		var color = shiftPressed ? new Color(1f, 1f, 1f) : _color;

		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/color.gdshader"));
		p.SetBrushShaderParam("u_color",          color);
		p.SetBrushShaderParam("u_normal_min_y",   0f);
		p.SetBrushShaderParam("u_normal_max_y",   1f);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintMask(HTerrainData data, Vector2 position, bool shiftPressed)
	{
		var image   = data.GetImage(HTerrainData.ChannelColor);
		var texture = data.GetTexture(HTerrainData.ChannelColor, 0, true);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelColor, MapIndex = 0, PainterIndex = 0 }
		};

		bool mask = shiftPressed ? !_maskFlag : _maskFlag;

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/alpha.gdshader"));
		p.SetBrushShaderParam("u_value", mask ? 1f : 0f);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void PaintDetail(HTerrainData data, Vector2 position, bool shiftPressed)
	{
		var image            = data.GetImage(HTerrainData.ChannelDetail, _detailIndex);
		var texture          = data.GetTexture(HTerrainData.ChannelDetail, _detailIndex, true);
		var heightmapTexture = data.GetTexture(HTerrainData.ChannelHeight, 0);

		_modifiedMaps = new List<ModifiedMap>
		{
			new ModifiedMap { MapType = HTerrainData.ChannelDetail, MapIndex = _detailIndex, PainterIndex = 0 }
		};

		float density = shiftPressed ? 0f : _detailDensity;
		var   c       = new Color(density, density, density, 1f);

		var p = _painters[0];
		p.SetBrushShader(GD.Load<Shader>("res://addons/zylann.hterrain/tools/brush/shaders/color.gdshader"));
		p.SetBrushShaderParam("u_color", c);
		SetSlopeLimitShaderParams(p, heightmapTexture);
		p.SetImage(image, texture);
		p.PaintInput(position);
	}

	private void SetSlopeLimitShaderParams(HTPainter p, ImageTexture heightmapTexture)
	{
		p.SetBrushShaderParam("u_normal_min_y", Mathf.Cos(_slopeLimitHighAngle));
		p.SetBrushShaderParam("u_normal_max_y", Mathf.Cos(_slopeLimitLowAngle) + 0.001f);
		p.SetBrushShaderParam("u_heightmap",    heightmapTexture);
	}
}
