using Godot;


[Tool]
public partial class HTAboutDialog : AcceptDialog
{
	private const string PluginCfgPath = "res://addons/zylann.hterrain/plugin.cfg";

	private RichTextLabel _aboutRichTextLabel;

	public override void _Ready()
	{
		if (HTUtil.IsInEditedScene(this))
			return;

		var pluginCfg = new ConfigFile();
	