using Godot;
using System;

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
	public Variant Value { get; set; } = null;
	public string Message { get; set; } = "";
	public HTResult InnerResult { get; set; } = null;

	public HTResult(bool pSuccess, string pMessage = "", HTResult pInner = null)
	{
		Success = pSuccess;
		Message = pMessage;
		InnerResult = pInner;
	}

	public HTResult WithValue(Variant v)
	{
		Value = v;
		return this;
	}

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

	public bool IsOk()
	{
		return Success;
	}
}
