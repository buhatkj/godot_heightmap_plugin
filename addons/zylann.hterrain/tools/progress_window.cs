using Godot;
using Godot.Collections;


[Tool]
public partial class HTProgressWindow : AcceptDialog
{
	private ProgressBar _progressBar;

	public HTProgressWindow()
	{
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		_progressBar = GetNode<ProgressBar>("VBoxContainer/ProgressBar");
	}

	private void ShowProgress(string message, float progress)
	{
		Title = message;
		_progressBar.Value = (int)(progress * 100);
	}

	public void Cancel()
	{
		Close();
	}
}
