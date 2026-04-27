using Godot;

/// <summary>
/// If you make a container-based UI inside a WindowDialog, there is a chance it will overflow
/// because WindowDialogs don't adjust by themselves. This happens when the user has a different
/// font size than yours, and can cause controls to be unusable (like buttons at the bottom).
/// This script adjusts the size of the parent WindowDialog based on the first Container it finds
/// when the node becomes visible.
/// </summary>
[Tool]
public partial class HTDialogFitter : Control
{
	public override void _Notification(int what)
	{
		if (HTUtil.IsInEditedScene(this))
		{
			return;
		}

		if (IsInsideTree() && what == NotificationVisibilityChanged)
		{
			CallDeferred(MethodName._FitToContents);
		}
	}

	private void _FitToContents()
	{
		var dialog = GetParent() as Window;
		if (dialog == null)
		{
			return;
		}

		foreach (var child in dialog.GetChildren())
		{
			if (child is Container container)
			{
				var childRect = container.GetGlobalRect();
				var dialogRect = new Rect2(Vector2.Zero, dialog.Size);

				if (!dialogRect.Encloses(childRect))
				{
					var margin = container.GetRect().Position;
					dialog.MinSize = childRect.Size + margin * 2.0f;
				}
			}
		}
	}
}