using Godot;


/// <summary>
/// Simple container keeping its children under the same aspect ratio
/// </summary>
[Tool]
public partial class HTRatioContainer : Container
{
	private float _ratio = 1.0f;

	[Export]
	public float Ratio
	{
		get => _ratio;
		set => _ratio = value;
	}
}