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
		_progressBar.Ratio = progress;
	}

	public void HandleProgress(Dictionary info)
	{
		if (info.ContainsKey("finished") && (bool)info["finished"])
		{
			Hide();
		}
		else
		{
			if (!Visible)
				PopupCentered();

			string message = "";
			if (info.ContainsKey("message"))
				message = (string)info["message"];

			float progress = info.ContainsKey("progress") ? (float)info["progress"] : 0.0f;
			ShowProgress(message, progress);
		}
	}
}
