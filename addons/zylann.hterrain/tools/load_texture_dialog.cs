using Godot;
using System;
using System.Collections.Generic;

[Tool]
public partial class HTLoadTextureDialog : EditorFileDialog
{
	public HTLoadTextureDialog()
	{
		FileMode = FileModeEnum.OpenFile;
		AddFilter("*.png ; PNG files");
		AddFilter("*.jpg ; JPG files");
		Unresizable = false;
		Access = AccessEnum.Resources;
		CloseRequested += OnClose;
	}

	private void OnClose()
	{
		// Disconnect listeners automatically,
		// so we can re-use the same dialog with different listeners
		var cons = GetSignalConnectionList(SignalName.FileSelected);
		foreach (var con in cons)
		{
			FileSelected -= (Callable)con["callable"];
		}
	}
}