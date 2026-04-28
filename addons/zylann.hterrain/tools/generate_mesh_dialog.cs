using Godot;


[Tool]
public partial class HTGenerateMeshDialog : AcceptDialog
{
	[Signal]
	public delegate void GenerateSelectedEventHandler(int lod);

	private Label _previewLabel;
	private SpinBox _lodSpinbox;
	private HTerrain _terrain = null;

	public HTGenerateMeshDialog()
	{
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		_previewLabel = GetNode<Label>("VBoxContainer/PreviewLabel");
		_lodSpinbox = GetNode<SpinBox>("VBoxContainer/HBoxContainer/LODSpinBox");

		_lodSpinbox.ValueChanged += OnLodSpinBoxValueChanged;
		GetNode<Button>("VBoxContainer/HBoxContainer/GenerateButton").Pressed += OnGeneratePressed;
		GetNode<Button>("VBoxContainer/HBoxContainer/CancelButton").Pressed += OnCancelPressed;
	}

	public void SetTerrain(HTerrain terrain)
	{
		_terrain = terrain;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged)
		{
			if (Visible && _terrain != null)
			{
				UpdatePreview();
			}
		}
	}

	private void OnLodSpinBoxValueChanged(double unusedValue)
	{
		UpdatePreview();
	}

	private void UpdatePreview()
	{
		if (_terrain == null || _terrain.GetData() == null)
			return;

		var resolution = _terrain.GetData().GetResolution();
		var stride = (int)_lodSpinbox.Value;
		resolution /= stride;
		var s = HTerrainMesher.GetMeshSize(resolution, resolution);
		_previewLabel.Text = $"{HTUtil.FormatInteger(s.Vertices)} vertices, {HTUtil.FormatInteger(s.Triangles)} triangles";
	}

	private void OnGeneratePressed()
	{
		var stride = (int)_lodSpinbox.Value;
		EmitSignal(SignalName.GenerateSelected, stride);
		Hide();
	}

	private void OnCancelPressed()
	{
		Hide();
	}
}
