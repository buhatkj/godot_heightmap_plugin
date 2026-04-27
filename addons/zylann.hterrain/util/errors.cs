using Godot;
using System;
using System.Collections.Generic;

[Tool]
public static class HTErrors
{
	private static readonly Dictionary<int, string> _names = new Dictionary<int, string>()
	{
		{ (int)Error.Ok, "ok" },
		{ (int)Error.Failed, "Generic error." },
		{ (int)Error.Unavailable, "Unavailable error" },
		{ (int)Error.Unconfigured, "Unconfigured error" },
		{ (int)Error.Unauthorized, "Unauthorized error" },
		{ (int)Error.ParameterRangeError, "Parameter range error" },
		{ (int)Error.OutOfMemory, "Out of memory (OOM) error" },
		{ (int)Error.FileNotFound, "File Not found error" },
		{ (int)Error.FileBadDrive, "File Bad drive error" },
		{ (int)Error.FileBadPath, "File Bad path error" },
		{ (int)Error.FileNoPermission, "File No permission error" },
		{ (int)Error.FileAlreadyInUse, "File Already in use error" },
		{ (int)Error.FileCantOpen, "File Can't open error" },
		{ (int)Error.FileCantWrite, "File Can't write error" },
		{ (int)Error.FileCantRead, "File Can't read error" },
		{ (int)Error.FileUnrecognized, "File Unrecognized error" },
		{ (int)Error.FileCorrupt, "File Corrupt error" },
		{ (int)Error.FileMissingDependencies, "File Missing dependencies error" },
		{ (int)Error.FileEof, "File End of file (EOF) error" },
		{ (int)Error.CantOpen, "Can't open error" },
		{ (int)Error.CantCreate, "Can't create error" },
		{ (int)Error.QueryFailed, "Query failed error" },
		{ (int)Error.AlreadyInUse, "Already in use error" },
		{ (int)Error.Locked, "Locked error" },
		{ (int)Error.Timeout, "Timeout error" },
		{ (int)Error.CantConnect, "Can't connect" },
		{ (int)Error.CantResolve, "Can't resolve" },
		{ (int)Error.ConnectionError, "Connection error" },
		{ (int)Error.CantAcquireResource, "Can't acquire resource error" },
		{ (int)Error.CantFork, "Can't fork" },
		{ (int)Error.InvalidData, "Invalid data error" },
		{ (int)Error.InvalidParameter, "Invalid parameter error" },
		{ (int)Error.AlreadyExists, "Already exists error" },
		{ (int)Error.DoesNotExist, "Does not exist error" },
		{ (int)Error.DatabaseCantRead, "Database Read error" },
		{ (int)Error.DatabaseCantWrite, "Database Write error" },
		{ (int)Error.CompilationFailed, "Compilation failed error" },
		{ (int)Error.MethodNotFound, "Method not found error" },
		{ (int)Error.LinkFailed, "Linking failed error" },
		{ (int)Error.ScriptFailed, "Script failed error" },
		{ (int)Error.CyclicLink, "Cycling link (import cycle) error" },
		{ (int)Error.InvalidDeclaration, "Invalid declaration" },
		{ (int)Error.DuplicateSymbol, "Duplicate symbol" },
		{ (int)Error.ParseError, "Parse error" },
		{ (int)Error.Busy, "Busy error" },
		{ (int)Error.Skip, "Skip error" },
		{ (int)Error.Help, "Help error" },
		{ (int)Error.Bug, "Bug error" },
		{ (int)Error.PrinterOnFire, "The printer is on fire" }
	};

	public static string GetMessage(int errCode)
	{
		string message;
		if (_names.TryGetValue(errCode, out message))
		{
			return $"[{errCode}]: {message}";
		}
		return $"[{errCode}]: Unknown error";
	}

	public static string GetMessage(Godot.Error err)
	{
		return GetMessage((int)err);
	}
}
