using Godot;


[Tool]
public partial class HTAboutDialog : AcceptDialog
{
	private const string PluginCfgPath = "res://addons/zylann.hterrain/plugin.cfg";

	private RichTextLabel _aboutRichTextLabel;
	private HTLoggerBase _logger;

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
			return;

		_logger = HTLogger.GetFor(this);
		_aboutRichTextLabel = GetNode<RichTextLabel>("VB/HB2/TC/About");

		var pluginCfg = new ConfigFile();
		var err = pluginCfg.Load(PluginCfgPath);
		if (err != Error.Ok)
		{
			_logger.Error($"Could not load {PluginCfgPath}: {HTErrors.GetMessage(err)}");
			return;
		}
		string version = (string)pluginCfg.GetValue("plugin", "version", "--.--.--");

		_aboutRichTextLabel.Text = _aboutRichTextLabel.Text.Replace("{version}", version);
	}
}
