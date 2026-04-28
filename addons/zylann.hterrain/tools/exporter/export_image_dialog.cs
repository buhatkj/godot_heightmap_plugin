using Godot;
using System.Collections.Generic;


[Tool]
public partial class HTExportImageDialog : AcceptDialog
{
	private const int FormatRh = 0;
	private const int FormatRf = 1;
	private const int FormatR16 = 2;
	private const int FormatR32 = 3;
	private const int FormatPng8 = 4;
	private const int FormatExrh = 5;
	private const int FormatExrf = 6;
	private const int FormatCount = 7;

	private LineEdit _outputPathLineEdit;
	private OptionButton _formatSelector;
	private SpinBox _heightRangeMinSpinbox;
	private SpinBox _heightRangeMaxSpinbox;
	private Button _exportButton;
	private CheckBox _showInExplorerCheckbox;

	private HTerrain _terrain = null;
	private EditorFileDialog _fileDialog = null;
	private List<string> _formatNames = new();
	private List<string> _formatExtensions = new();
	private HTLoggerBase _logger;

	public HTExportImageDialog()
	{
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		_logger = HTLogger.GetFor(this);
		_outputPathLineEdit = GetNode<LineEdit>("VB/Grid/OutputPath/HeightmapPathLineEdit");
		_formatSelector = GetNode<OptionButton>("VB/Grid/FormatSelector");
		_heightRangeMinSpinbox = GetNode<SpinBox>("VB/Grid/HeightRange/HeightRangeMin");
		_heightRangeMaxSpinbox = GetNode<SpinBox>("VB/Grid/HeightRange/HeightRangeMax");
		_exportButton = GetNode<Button>("VB/Buttons/ExportButton");
		_showInExplorerCheckbox = GetNode<CheckBox>("VB/ShowInExplorerCheckbox");

		_formatNames.Add("16-bit RAW float");
		_formatNames.Add("32-bit RAW float");
		_formatNames.Add("16-bit RAW int unsigned (little endian)");
		_formatNames.Add("32-bit RAW int unsigned (little endian)");
		_formatNames.Add("8-bit PNG greyscale");
		_formatNames.Add("16-bit float greyscale EXR");
		_formatNames.Add("32-bit float greyscale EXR");

		_formatExtensions.Add("raw");
		_formatExtensions.Add("raw");
		_formatExtensions.Add("raw");
		_formatExtensions.Add("raw");
		_formatExtensions.Add("png");
		_formatExtensions.Add("exr");
		_formatExtensions.Add("exr");

		if (!HTUtil.IsInEditedScene(this))
		{
			for (int i = 0; i < _formatNames.Count; i++)
			{
				_formatSelector.GetPopup().AddItem(_formatNames[i], i);
			}
		}

		_outputPathLineEdit.TextChanged += OnHeightmapPathLineEditTextChanged;
		GetNode<Button>("VB/Grid/OutputPath/HeightmapPathBrowseButton").Pressed += OnHeightmapPathBrowseButtonPressed;
		GetNode<Button>("VB/Buttons/CancelButton").Pressed += OnCancelButtonPressed;
		GetNode<Button>("VB/Buttons/ExportButton").Pressed += OnExportButtonPressed;
		_formatSelector.ItemSelected += OnFormatSelectorItemSelected;
		GetNode<Button>("VB/Grid/HeightRange/HeightRangeAutoButton").Pressed += OnHeightRangeAutoButtonPressed;
	}

	public void SetupDialogs(Control baseControl)
	{
		if (_fileDialog != null)
			return;

		var fd = new EditorFileDialog();
		fd.FileMode = EditorFileDialog.FileModeEnum.SaveFile;
		fd.Unresizable = false;
		fd.Access = EditorFileDialog.AccessEnum.Filesystem;
		fd.FileSelected += OnFileDialogFileSelected;
		AddChild(fd);
		_fileDialog = fd;

		UpdateFileExtension();
	}

	public void SetTerrain(HTerrain terrain)
	{
		_terrain = terrain;
	}

	public override void _ExitTree()
	{
		if (_fileDialog != null)
		{
			_fileDialog.QueueFree();
			_fileDialog = null;
		}
	}

	private void OnFileDialogFileSelected(string fpath)
	{
		_outputPathLineEdit.Text = fpath;
	}

	private void AutoAdjustHeightRange()
	{
		if (_terrain == null || _terrain.GetData() == null)
			return;
		var aabb = _terrain.GetData().GetAabb();
		_heightRangeMinSpinbox.Value = aabb.Position.Y;
		_heightRangeMaxSpinbox.Value = aabb.Position.Y + aabb.Size.Y;
	}

	private bool Export()
	{
		if (_terrain == null || _terrain.GetData() == null)
			return false;

		var srcHeightmap = _terrain.GetData().GetImage(HTerrainData.ChannelHeight);
		string fpath = _outputPathLineEdit.Text.StripEdges();
		int format = _formatSelector.Selected;
		double heightMin = _heightRangeMinSpinbox.Value;
		double heightMax = _heightRangeMaxSpinbox.Value;

		if (heightMin == heightMax)
		{
			_logger.Error("Cannot export, height range is zero");
			return false;
		}
		if (heightMin > heightMax)
		{
			_logger.Error("Cannot export, height min is greater than max");
			return false;
		}

		Error saveError = Error.Ok;
		var floatHeightmap = HTerrainData.ConvertHeightmapToFloat(srcHeightmap, _logger);

		if (format == FormatPng8)
		{
			float hscale = 1.0f / (float)(heightMax - heightMin);
			var im = Image.CreateEmpty(srcHeightmap.GetWidth(), srcHeightmap.GetHeight(), false, Image.Format.L8);
			for (int y = 0; y < srcHeightmap.GetHeight(); y++)
			{
				for (int x = 0; x < srcHeightmap.GetWidth(); x++)
				{
					float h = Mathf.Clamp((floatHeightmap.GetPixel(x, y).R - (float)heightMin) * hscale, 0.0f, 1.0f);
					im.SetPixel(x, y, new Color(h, h, h));
				}
			}
			saveError = im.SavePng(fpath);
		}
		else if (format == FormatExrh)
		{
			floatHeightmap.Convert(Image.Format.Rh);
			saveError = floatHeightmap.SaveExr(fpath, true);
		}
		else if (format == FormatExrf)
		{
			saveError = floatHeightmap.SaveExr(fpath, true);
		}
		else // RAW
		{
			var f = FileAccess.Open(fpath, FileAccess.ModeFlags.Write);
			if (f == null)
			{
				PrintFileError(fpath, (int)FileAccess.GetOpenError());
				return false;
			}

			if (format == FormatRh)
			{
				floatHeightmap.Convert(Image.Format.Rh);
				f.StoreBuffer(floatHeightmap.GetData());
			}
			else if (format == FormatRf)
			{
				f.StoreBuffer(floatHeightmap.GetData());
			}
			else if (format == FormatR16)
			{
				float hscale = 65535.0f / (float)(heightMax - heightMin);
				for (int y = 0; y < floatHeightmap.GetHeight(); y++)
				{
					for (int x = 0; x < floatHeightmap.GetWidth(); x++)
					{
						int h = (int)((floatHeightmap.GetPixel(x, y).R - (float)heightMin) * hscale);
						f.Store16((ushort)Mathf.Clamp(h, 0, 65535));
					}
				}
			}
			else if (format == FormatR32)
			{
				double hscale = 4294967295.0 / (heightMax - heightMin);
				for (int y = 0; y < floatHeightmap.GetHeight(); y++)
				{
					for (int x = 0; x < floatHeightmap.GetWidth(); x++)
					{
						long h = (long)((floatHeightmap.GetPixel(x, y).R - (float)heightMin) * hscale);
						f.Store32((uint)Mathf.Clamp(h, 0, 4294967295L));
					}
				}
			}
		}

		if (saveError == Error.Ok)
		{
			_logger.Debug($"Exported heightmap as \"{fpath}\"");
			return true;
		}
		else
		{
			PrintFileError(fpath, (int)saveError);
			return false;
		}
	}

	private void UpdateFileExtension()
	{
		if (_formatSelector.Selected == -1)
		{
			_formatSelector.Selected = 0;
			return;
		}

		int format = _formatSelector.Selected;
		string ext = _formatExtensions[format];

		if (_fileDialog != null)
		{
			_fileDialog.ClearFilters();
			_fileDialog.AddFilter($"*.{ext} ; {ext.ToUpper()} files");
		}

		string fpath = _outputPathLineEdit.Text.StripEdges();
		if (fpath != "")
		{
			_outputPathLineEdit.Text = fpath.GetBaseName() + "." + ext;
		}
	}

	private void PrintFileError(string fpath, int err)
	{
		_logger.Error($"Could not save path {fpath}, error: {HTErrors.GetMessage(err)}");
	}

	private void OnCancelButtonPressed()
	{
		Hide();
	}

	private void OnExportButtonPressed()
	{
		if (Export())
			Hide();
		if (_showInExplorerCheckbox.ButtonPressed)
			OS.ShellOpen(_outputPathLineEdit.Text.StripEdges().GetBaseDir());
	}

	private void OnHeightmapPathLineEditTextChanged(string newText)
	{
		_exportButton.Disabled = (newText.StripEdges() == "");
	}

	private void OnHeightmapPathBrowseButtonPressed()
	{
		_fileDialog?.PopupCenteredRatio();
	}

	private void OnFormatSelectorItemSelected(long unusedId)
	{
		UpdateFileExtension();
	}

	private void OnHeightRangeAutoButtonPressed()
	{
		AutoAdjustHeightRange();
	}
}
