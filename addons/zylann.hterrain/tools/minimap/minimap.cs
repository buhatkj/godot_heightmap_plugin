using Godot;

[Tool]
public partial class HTMinimap : Control
{
	private const int ModeQuadtree = 0;
	private const int ModeNormal = 1;
	private const string WhiteTexturePath = "res://addons/zylann.hterrain/tools/icons/white.png";

	private PopupMenu _popupMenu;
	private ColorRect _colorRect;
	private HTMinimapOverlay _overlay;
	private HTerrain _terrain = null;
	private int _mode = ModeNormal;
	private Transform3D _cameraTransform = Transform3D.Identity;

	private static readonly Shader MinimapShader =
		GD.Load<Shader>("res://addons/zylann.hterrain/tools/minimap/minimap_normal.gdshader");

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
			return;

		_popupMenu = GetNode<PopupMenu>("PopupMenu");
		_colorRect = GetNode<ColorRect>("ColorRect");
		_overlay = GetNode<HTMinimapOverlay>("Overlay");

		SetMode(_mode);

		_popupMenu.AddItem("Quadtree mode", ModeQuadtree);
		_popupMenu.AddItem("Normal mode", ModeNormal);

		_popupMenu.IdPressed += OnPopupMenuIdPressed;
	}

	public void SetTerrain(HTerrain node)
	{
		if (_terrain != node)
		{
			_terrain = node;
			SetProcess(_terrain != null);
		}
	}

	public void SetCameraTransform(Transform3D ct)
	{
		if (_cameraTransform == ct)
			return;
		if (_terrain == null)
			return;
		var data = _terrain.GetData();
		if (data == null)
			return;
		var toLocal = _terrain.GetInternalTransform().AffineInverse();
		var pos = GetXZ(toLocal * ct.Origin);
		var size = new Vector2(data.GetResolution(), data.GetResolution());
		pos /= size;
		var dir = GetXZ((toLocal.Basis * (-ct.Basis.Z)).Normalized());
		_overlay.SetCursorPositionNormalized(pos, dir);
		_cameraTransform = ct;
	}

	private static Vector2 GetXZ(Vector3 v)
	{
		return new Vector2(v.X, v.Z);
	}

	public override void _GuiInput(InputEvent @event)
	{
		var mb = @event as InputEventMouseButton;
		if (mb != null && mb.Pressed)
		{
			if (mb.ButtonIndex == MouseButton.Right)
			{
				_popupMenu.Position = (Vector2I)(GetScreenPosition() + mb.Position);
				_popupMenu.Popup();
			}
		}
	}

	public override void _Process(double unusedDelta)
	{
		if (_terrain != null)
		{
			if (_mode == ModeQuadtree)
			{
				QueueRedraw();
			}
			else
			{
				UpdateNormalMaterial();
			}
		}
	}

	private void SetMode(int mode)
	{
		if (mode == ModeQuadtree)
		{
			_colorRect.Hide();
		}
		else
		{
			var mat = new ShaderMaterial();
			mat.Shader = MinimapShader;
			_colorRect.Material = mat;
			_colorRect.Show();
			UpdateNormalMaterial();
		}
		_mode = mode;
		QueueRedraw();
	}

	private void UpdateNormalMaterial()
	{
		if (_terrain == null)
			return;
		var data = _terrain.GetData();
		if (data == null)
			return;

		var normalmap = data.GetTexture(HTerrainData.ChannelNormal);
		SetIfChanged(_colorRect.Material as ShaderMaterial, "u_normalmap", normalmap);

		ImageTexture globalmap = null;
		if (data.HasTexture(HTerrainData.ChannelGlobalAlbedo, 0))
		{
			globalmap = data.GetTexture(HTerrainData.ChannelGlobalAlbedo);
		}
		if (globalmap == null)
		{
			globalmap = GD.Load<ImageTexture>(WhiteTexturePath);
		}
		SetIfChanged(_colorRect.Material as ShaderMaterial, "u_globalmap", globalmap);
	}

	// Need to check if it has changed, otherwise Godot's update spinner
	// indicates that the editor keeps redrawing every frame.
	private static void SetIfChanged(ShaderMaterial sm, string param, Variant v)
	{
		if (sm == null)
			return;
		if (!sm.GetShaderParameter(param).Equals(v))
		{
			sm.SetShaderParameter(param, v);
		}
	}

	public override void _Draw()
	{
		if (_terrain == null)
			return;

		if (_mode == ModeQuadtree)
		{
			int lodCount = _terrain.GetLodCount();
			if (lodCount > 0)
			{
				// Fit drawing to rect
				var qsize = 1 << (lodCount - 1);
				var vsize = Size;
				DrawSetTransform(Vector2.Zero, 0, new Vector2(vsize.X / qsize, vsize.Y / qsize));

				_terrain.EditDebugDraw(this);
			}
		}
	}

	private void OnPopupMenuIdPressed(long id)
	{
		SetMode((int)id);
	}
}
