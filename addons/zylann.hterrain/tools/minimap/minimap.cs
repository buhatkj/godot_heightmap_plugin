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
	}

	public void SetTerrain(HTerrain node)
	{
		if (_terrain != null)
		{
			_terrain = node;
			SetProcess(_terrain != null);
		}
	}

	public void SetCameraTransform(Transform3D ct)
	{
		_cameraTransform = ct;
		if (_terrain != null)
		{
			_updateSeaOutline();
		}
	}

	private void _updateSeaOutline()
	{
		if (_seaOutline == null)
		{
			var mesh = HTUtil.CreateWireframeCubeMesh();
			var mat2 = new StandardMaterial3D();
			mat2.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
			mat2.AlbedoColor = new Color(0, 0.5f, 1);
			mesh.SurfaceMaterials.Add(mat2);
			_seaOutline = new MeshInstance3D();
			_seaOutline.Mesh = mesh;
			_seaOutline.MaterialOverride = mat2;
			_seaOutline.CastShadows = false;
			_seaOutline.ReceivesShadows = false;
			AddChild(_seaOutline);
		}
	}
}
