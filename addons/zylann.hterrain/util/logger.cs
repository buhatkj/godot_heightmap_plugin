using Godot;

[Tool]
public class HTLoggerBase
{
	protected string _context = "";

	public HTLoggerBase(string pContext)
	{
		_context = pContext;
	}

	public virtual void Debug(string msg)
	{
		// Base implementation does nothing (non-verbose mode)
	}

	public virtual void Warn(string msg)
	{
		GD.PushWarning($"{_context}: {msg}");
	}

	public virtual void Error(string msg)
	{
		GD.PushError($"{_context}: {msg}");
	}
}

[Tool]
public class HTLoggerVerbose : HTLoggerBase
{
	public HTLoggerVerbose(string pContext) : base(pContext)
	{
	}

	public override void Debug(string msg)
	{
		GD.Print($"{_context}: {msg}");
	}
}

[Tool]
public static class HTLogger
{
	public static HTLoggerBase GetFor(GodotObject owner)
	{
		var script = owner.GetScript().As<Script>();
		string context = script != null ? script.ResourcePath.GetFile() : owner.GetType().Name;
		if (OS.IsStdoutVerbose())
		{
			return new HTLoggerVerbose(context);
		}
		return new HTLoggerBase(context);
	}
}
