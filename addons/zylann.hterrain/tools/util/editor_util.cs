using Godot;
using System;

/// <summary>
/// Editor-specific utilities.
/// This class cannot be used in an exported game.
/// </summary>
[Tool]
public static class HTEditorUtil
{
	/// <summary>
	/// Creates an open file dialog. Returns EditorFileDialog in editor, FileDialog otherwise.
	/// This is normally an EditorFileDialog, but FileDialog is used as a fallback
	/// when testing UI in isolation due to editor-only class constraints.
	/// </summary>
	public static ConfirmationDialog CreateOpenFileDialog()
	{
		ConfirmationDialog d;
		if (Engine.IsEditorHint())
		{
			// TODO Workaround bug when editor-only classes are created in source code, even if not run
			// https://github.com/godotengine/godot/issues/73525
			d = (EditorFileDialog)ClassDB.Instantiate("EditorFileDialog");
			d.As<EditorFileDialog>().FileMode = EditorFileDialog.FileModeEnum.OpenFile;
			d.As<EditorFileDialog>().Access = EditorFileDialog.AccessEnum.Resources;
		}
		else
		{
			d = new FileDialog();
			d.FileMode = FileDialog.FileModeEnum.OpenFile;
			d.Access = FileDialog.AccessEnum.Resources;
		}
		d.Unresizable = false;
		return d;
	}

	/// <summary>
	/// Creates an open directory dialog. Returns EditorFileDialog in editor, FileDialog otherwise.
	/// </summary>
	public static ConfirmationDialog CreateOpenDirDialog()
	{
		ConfirmationDialog d;
		if (Engine.IsEditorHint())
		{
			// TODO Workaround bug when editor-only classes are created in source code, even if not run
			// https://github.com/godotengine/godot/issues/73525
			d = (EditorFileDialog)ClassDB.Instantiate("EditorFileDialog");
			d.As<EditorFileDialog>().FileMode = EditorFileDialog.FileModeEnum.OpenDir;
			d.As<EditorFileDialog>().Access = EditorFileDialog.AccessEnum.Resources;
		}
		else
		{
			d = new FileDialog();
			d.FileMode = FileDialog.FileModeEnum.OpenDir;
			d.Access = FileDialog.AccessEnum.Resources;
		}
		d.Unresizable = false;
		return d;
	}

	/// <summary>
	/// Creates an open file dialog with image file filters.
	/// For loading images using Image.Load().
	/// </summary>
	public static ConfirmationDialog CreateOpenImageDialog()
	{
		ConfirmationDialog d = CreateOpenFileDialog();
		AddImageFilters(d);
		return d;
	}

	/// <summary>
	/// Creates an open file dialog with texture file filters.
	/// For loading using GD.Load(), although it might still fail if the file is imported as Image.
	/// </summary>
	public static ConfirmationDialog CreateOpenTextureDialog()
	{
		ConfirmationDialog d = CreateOpenFileDialog();
		AddTextureFilters(d);
		return d;
	}

	/// <summary>
	/// Creates an open file dialog with texture array file filters.
	/// </summary>
	public static ConfirmationDialog CreateOpenTextureArrayDialog()
	{
		ConfirmationDialog d = CreateOpenFileDialog();
		AddTextureArrayFilters(d);
		return d;
	}

	/// <summary>
	/// Adds image format filters to a file dialog.
	/// TODO: Post a proposal, we need a file dialog filtering on resource types, not on file extensions!
	/// </summary>
	private static void AddImageFilters(ConfirmationDialog fileDialog)
	{
		fileDialog.As<FileDialog>().AddFilter("*.png ; PNG files");
		fileDialog.As<FileDialog>().AddFilter("*.jpg ; JPG files");
		//fileDialog.AddFilter("*.exr ; EXR files");
	}

	/// <summary>
	/// Adds texture format filters to a file dialog.
	/// </summary>
	private static void AddTextureFilters(ConfirmationDialog fileDialog)
	{
		AddImageFilters(fileDialog);
		// Godot
		fileDialog.As<FileDialog>().AddFilter("*.ctex ; CompressedTexture files");
		// Packed textures
		// fileDialog.AddFilter("*.packed_tex ; HTerrainPackedTexture files");
	}

	/// <summary>
	/// Adds texture array format filters to a file dialog.
	/// </summary>
	private static void AddTextureArrayFilters(ConfirmationDialog fileDialog)
	{
		AddImageFilters(fileDialog);
		// Godot
		fileDialog.As<FileDialog>().AddFilter("*.ctexarray ; TextureArray files");
		// Packed textures
		// fileDialog.AddFilter("*.packed_texarr ; HTerrainPackedTextureArray files");
	}

	/// <summary>
	/// Tries to load a texture with the ResourceLoader, and if it fails, attempts
	/// to load it manually as an ImageTexture.
	/// </summary>
	public static Texture2D LoadTexture(string path, HTLogger.HTLoggerBase logger)
	{
		Texture2D tex = GD.Load<Texture2D>(path);
		if (tex != null)
		{
			return tex;
		}
		// This can unfortunately happen when the editor didn't import assets yet.
		// See https://github.com/godotengine/godot/issues/17483
		logger.Error($"Failed to load texture {path}, attempting to load manually");
		Image im = new Image();
		Error err = im.Load(ProjectSettings.GlobalizePath(path));
		if (err != Error.Ok)
		{
			logger.Error($"Failed to load image {path}");
			return null;
		}
		ImageTexture itex = ImageTexture.CreateFromImage(im);
		return itex;
	}
}
