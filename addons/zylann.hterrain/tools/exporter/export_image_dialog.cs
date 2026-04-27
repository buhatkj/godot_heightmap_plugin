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
	private HTLogger _logger;

	public HTExportImageDialog()
	{
		_logger = HTLogger.GetFor(this);
		GetOkButton().Hide();
	}

	public override void _Ready()
	{
		_outputPathLineEdit = GetNode<LineEdit>("VB/Grid/OutputPath/HeightmapPathLineEdit");
		_formatSelector = GetNode<OptionButton>("VB/Grid/FormatSelector");
		_heightRangeMinSpinbox = GetNode<SpinBox>("VB/Grid/HeightRange/HeightRangeMin");
		_heightRangeMaxSpinbox = GetNode<SpinBox>("VB/Grid/HeightRange/HeightRangeMax");
		_exportButton = GetNode<Button>("VB/Buttons/ExportButton");
		_showInExplorerCheckbox = GetNode<CheckBox>("VB/ShowInExplorerCheckbox");

		_formatNames.Capacity = FormatCount;
		_formatExtensions.Capacity = FormatCount;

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
	}

	public void SetupDialogs(Control baseControl)
	{
		if (_fileDialog == null)
		{
			var fd = new Edito