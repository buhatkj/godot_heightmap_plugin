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

    private void OnLodSpinBoxValueChanged(float unusedValue)
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_terrain == null || _terrain.GetData() == null)
            return;

        var resolution = _terrain.GetData().GetResolution();
        var stride = (int)_lodSpinbox.Value;
        _previewLabel.Text = "Loading...";
    }

    private void OnLodSpinBoxValueChanged(float unusedValue)
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_terrain == null || _terrain.GetData() == null)
            return;

        var resolution = _terrain.GetData().GetResolution();
        var stride = (int)_lodSpinbox.Value;
        _previewLabel.Text = "Loading...";
    }
}
