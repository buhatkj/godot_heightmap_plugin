using Godot;

[Tool]
public partial class HTRichTextLabelHyperlinks : RichTextLabel
{
	public HTRichTextLabelHyperlinks()
	{
		MetaClicked += _OnMetaClicked;
	}

	private void _OnMetaClicked(Variant meta)
	{
		OS.ShellOpen((string)meta);
	}
}