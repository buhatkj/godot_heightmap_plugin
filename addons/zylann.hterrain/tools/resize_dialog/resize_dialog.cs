using Godot;
using System.Collections.Generic;


[Tool]
public partial class HTResizeDialog : AcceptDialog
{
	private const int AnchorTopLeft = 0;
	private const int AnchorCount = 9;

	private static readonly int[][] AnchorDirs = new[]
	{
		new[] { -1, -1 }, new[] { 0, -1 }, new[] { 1, -1 },
		new[] { -1, 0 }, new[] { 0, 0 }, new[] { 1, 0 },
		new[] { -1, 1 }, new[] { 0, 1 }, new[] { 1, 1 }
	};

	private static readonly string[] AnchorIconNames = new[]
	{
		"anchor_top_left", "anchor_top", "anchor_top_right",
		"anchor_left", "anchor_center", "anchor_right",
		"anchor_bottom_left", "anchor_bottom", "anchor_bottom_right"
	};

	[Signal]
	public delegate void PermanentChangePerformedEventHandler(string message);

	private OptionButton _resolutionDropdown;
	private CheckBox _stretchCheckbox;
	private Control _anchorControl;

	private List<Button> _anchorButtons = new();
	private Dictionary<Vector2, Button> _anchorButtonsGrid = new();
	private ButtonGroup _anchorButtonGroup = null;
	private int _selectedAnchor = AnchorTopLeft;
	private HTLoggerBase _logger;
	private HTerrain _terrain = null;

	public HTResizeDialog()
	{
		_logger = HTLogger.GetFor(this);
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
			return;

		_resolutionDropdown = GetNode<OptionButton>("VBoxContainer/GridContainer/ResolutionDropdown");
		_stretchCheckbox = GetNode<CheckBox>("VBoxContainer/GridContainer/StretchCheckBox");
		_anchorControl = GetNode<Control>("VBoxContainer/GridContainer/HBoxContainer/AnchorControl");

		var resolutions = HTerrainData.SupportedResolutions;
		for (int i = 0; i < resolutions.Length; i++)
		{
			_resolutionDropdown.AddItem(resolutions[i].ToString(), i);
		}

		_anchorButtonGroup = new ButtonGroup();
		_anchorButtons.Capacity = AnchorCount;
		int x = 0, y = 0;
		for (int i = 0; i < _anchorControl.GetChildCount(); i++)
		{
			var childNode = _anchorControl.GetChild(i);
			if (childNode is Button child)
			{
				child.ToggleMode = true;
				child.CustomMinimumSize = child.Size;
				child.Icon = null;
				child.Pressed += () => OnAnchorButtonPressed(i, x, y);
				child.ButtonGroup = _anchorButtonGroup;
				_anchorButtons.Add(child);
				_anchorButtonsGrid[new Vector2(x, y)] = child;
				x += 1;
				if (x >= 3)
				{
					x = 0;
					y += 1;
				}
			}
		}

		_anchorButtons[_selectedAnchor].ButtonPressed = true;
		OnAnchorButtonPressed(_selectedAnchor, 0, 0);
	}

	public void SetTerrain(HTerrain terrain)
	{
		_terrain = terrain;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged)
		{
			if (Visible)
			{
				if (_terrain != null && _terrain.GetData() != null)
				{
					var res = _terrain.GetData().GetResolution();
					var resolutions = HTerrainData.SupportedResolutions;
					for (int i = 0; i < resolutions.Length; i++)
					{
						if (res == resolutions[i])
						{
							_resolutionDropdown.Select(i);
							break;
						}
					}
				}
			}
		}
	}

	private void OnAnchorButtonPressed(int anchor0, int x0, int y0)
	{
		_selectedAnchor = anchor0;

		foreach (var button in _anchorButtons)
		{
			button.Icon = null;
		}

		for (int anchor = 0; anchor < AnchorCount; anchor++)
		{
			var d = AnchorDirs[anchor];
			int nx = x0 + d[0];
			int ny = y0 + d[1];
			var k = new Vector2(nx, ny);
			if (!_anchorButtonsGrid.ContainsKey(k))
				continue;
			var button = _anchorButtonsGrid[k];
			var icon = GetIcon(AnchorIconNames[anchor]);
			button.Icon = icon;
		}
	}

	private static ImageTexture GetIcon(string name)
	{
		return GD.Load<ImageTexture>("res://addons/zylann.hterrain/tools/icons/icon_" + name + ".svg");
	}

	private void SetAnchorControlActive(bool active)
	{
		foreach (var button in _anchorButtons)
		{
			button.Disabled = !active;
		}
	}

	private void OnStretchCheckBoxToggled(bool buttonPressed)
	{
		SetAnchorControlActive(!buttonPressed);
	}

	private void OnApplyButtonPressed()
	{
		var stretch = _stretchCheckbox.ButtonPressed;
		var resolutions = HTerrainData.SupportedResolutions;
		var res = resolutions[_resolutionDropdown.GetSelectedId()];
		var dir = AnchorDirs[_selectedAnchor];
		Apply(res, stretch, new Vector2(dir[0], dir[1]));
	}

	private void OnCancelButtonPressed()
	{
		Hide();
	}

	private void Apply(int resolution, bool stretch, Vector2 anchor)
	{
		if (_terrain == null)
		{
			_logger.Error("Cannot apply resize, terrain is not set");
			return;
		}
		var data = _terrain.GetData();
		if (data == null)
		{
			_logger.Error("Cannot apply resize, terrain has no data");
			return;
		}
		data.Resize(resolution, stretch, anchor);
		data.NotifyFullChange();
		EmitSignal(SignalName.PermanentChangePerformed, "Resize terrain");
	}
}
