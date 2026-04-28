using Godot;

[Tool]
public class HTResult
{
	/// <summary>
	/// Data structure to hold the result of a function that can be expected to fail.
	/// The use case is to report errors back to the GUI and act accordingly,
	/// instead of forgetting them to the console or having the script break on an assertion.
	/// This is a C-like way of things, where the result can bubble, and does not require globals.
	/// </summary>

	public bool Success { get; set; } = false;
	/// <summary>Value is typed as object so it can hold any C# type (including Lists, etc.).</summary>
	public object Value { get; set; } = null;
	public string Message { get; set; } = "";
	public HTResult InnerResult { get; set; } = null;

	public HTResult(bool pSuccess, string pMessage = "", HTResult pInner = null)
	{
		Success = pSuccess;
		Message = pMessage;
		InnerResult = pInner;
	}

	// Static factory helpers
	public static HTResult Ok(object value = null, string message = "")
	{
		var r = new HTResult(true, message);
		r.Value = value;
		return r;
	}

	public static HTResult Error(string message, HTResult inner = null)
	{
		return new HTResult(false, message, inner);
	}

	public HTResult WithValue(object v)
	{
		Value = v;
		return this;
	}

	/// <summary>Cast Value to T.</summary>
	public T GetValue<T>() => (T)Value;

	public string GetMessage()
	{
		string msg = Message;
		if (InnerResult != null)
		{
			msg += "\n";
			msg += InnerResult.GetMessage();
		}
		return msg;
	}

	public bool IsOk() => Success;
}
