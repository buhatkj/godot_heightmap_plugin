using Godot;
using Godot.Collections;
using System.Collections.Generic;

/// <summary>
/// Used to store temporary images on disk.
/// This is useful for undo/redo as image edition can quickly fill up memory.
///
/// Image data is stored in archive files together,
/// because when dealing with many images it speeds up filesystem I/O on Windows.
/// If the file exceeds a predefined size, a new one is created.
/// Writing to disk is performed from a thread, to leave the main thread responsive.
/// However if you want to obtain an image back while it didn't save yet, the main thread will block.
/// When the application or plugin is closed, the files get cleared.
/// </summary>
[Tool]
public partial class HTImageFileCache : GodotObject
{
	private const int CacheFileSizeThreshold = 1048576;
	private const bool UseThread = true;

	private string _cacheDir = "";
	private int _nextId = 0;
	private string _sessionId = "";
	private System.Collections.Generic.Dictionary<int, Dictionary> _cacheImageInfo = new();
	private HTLoggerBase _logger;
	private int _currentCacheFileIndex = 0;
	private int _cacheFileOffset = 0;

	private Godot.GodotThread _savingThread;
	private List<Dictionary> _saveQueue = new();
	private Mutex _saveQueueMutex = new();
	private Semaphore _saveSemaphore = new();
	private bool _saveThreadRunning = false;

	public HTImageFileCache(string cacheDir)
	{
		GDCompat.Assert(cacheDir != "");
		_cacheDir = cacheDir;

		var rng = new RandomNumberGenerator();
		rng.Randomize();
		for (int i = 0; i < 16; i++)
		{
			_sessionId += (rng.Randi() % 10).ToString();
		}

		_logger = HTLogger.GetFor(this);
		_logger.Debug($"Image cache session ID: {_sessionId}");

		if (!DirAccess.DirExistsAbsolute(_cacheDir))
		{
			var err = DirAccess.MakeDirAbsolute(_cacheDir);
			if (err != Error.Ok)
			{
				_logger.Error($"Could not create directory {_cacheDir}: {HTErrors.GetMessage(err)}");
			}
		}

		_saveThreadRunning = true;
		if (UseThread)
		{
			_savingThread = new Godot.GodotThread();
			_savingThread.Start(Callable.From(SaveThreadFunc));
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationPredelete)
		{
			_saveThreadRunning = false;
			_saveSemaphore.Post();
			if (UseThread && _savingThread != null)
			{
				_savingThread.WaitToFinish();
			}
		}
	}

	private void CreateNewCacheFile(string fpath)
	{
		var f = FileAccess.Open(fpath, FileAccess.ModeFlags.Write);
		if (f == null)
		{
			var err = FileAccess.GetOpenError();
			_logger.Error($"Failed to create new cache file {fpath}: {HTErrors.GetMessage(err)}");
			return;
		}
	}

	private string GetCurrentCacheFileName()
	{
		return _cacheDir.PathJoin($"{_sessionId}_{_currentCacheFileIndex}.cache");
	}

	public int SaveImage(Image im)
	{
		GDCompat.Assert(im != null);
		if (im.DetectAlpha() == Image.AlphaMode.Blend)
		{
			_logger.Error("Caching an image with mipmaps, this isn't supported");
		}

		string fpath = GetCurrentCacheFileName();
		if (_nextId == 0)
		{
			CreateNewCacheFile(fpath);
		}

		int id = _nextId;
		_nextId += 1;

		var item = new Dictionary
		{
			{ "image", im.Duplicate() },
			{ "path", fpath },
			{ "data_offset", _cacheFileOffset },
			{ "saved", false }
		};

		_cacheFileOffset += GetImageDataSize(im);
		if (_cacheFileOffset >= CacheFileSizeThreshold)
		{
			_cacheFileOffset = 0;
			_currentCacheFileIndex += 1;
			CreateNewCacheFile(GetCurrentCacheFileName());
		}

		_cacheImageInfo[id] = item;

		_saveQueueMutex.Lock();
		_saveQueue.Add(item);
		_saveQueueMutex.Unlock();

		_saveSemaphore.Post();

		if (!UseThread)
		{
			ulong before = Time.GetTicksMsec();
			while (_saveQueue.Count > 0)
			{
				SaveThreadFunc();
				if (Time.GetTicksMsec() - before > 10000)
				{
					_logger.Error("Taking too long to empty save queue in non-threaded mode!");
				}
			}
		}

		return id;
	}

	private static int GetImageDataSize(Image im)
	{
		return 1 + 4 + 4 + 4 + im.GetData().Length;
	}

	private static void WriteImage(FileAccess f, Image im)
	{
		f.Store8((byte)im.GetFormat());
		f.Store32((uint)im.GetWidth());
		f.Store32((uint)im.GetHeight());
		byte[] data = im.GetData();
		f.Store32((uint)data.Length);
		f.StoreBuffer(data);
	}

	private static Image ReadImage(FileAccess f)
	{
		int format = (int)f.Get8();
		int width = (int)f.Get32();
		int height = (int)f.Get32();
		int dataSize = (int)f.Get32();
		byte[] data = f.GetBuffer(dataSize);
		Image im = Image.CreateFromData(width, height, false, (Image.Format)format, data);
		return im;
	}

	public Image LoadImage(int id)
	{
		var info = _cacheImageInfo[id];

		double timeout = 5.0;
		ulong timeBefore = Time.GetTicksMsec();
		while ((bool)info["saved"] == false)
		{
			OS.DelayMsec(8);
			_logger.Debug($"Waiting for cached image {id}...");
			if (Time.GetTicksMsec() - timeBefore > (ulong)(timeout * 1000))
			{
				_logger.Error($"Could not get image {id} from cache. Something went wrong.");
				return null;
			}
		}

		string fpath = (string)info["path"];

		var f = FileAccess.Open(fpath, FileAccess.ModeFlags.Read);
		if (f == null)
		{
			var err = FileAccess.GetOpenError();
			_logger.Error($"Could not load cached image from {fpath}: {HTErrors.GetMessage(err)}");
			return null;
		}

		f.Seek((ulong)info["data_offset"]);
		Image im = ReadImage(f);
		f = null;

		GDCompat.Assert(im != null);
		return im;
	}

	public void Clear()
	{
		_logger.Debug("Clearing image cache");

		var dir = DirAccess.Open(_cacheDir);
		if (dir == null)
		{
			_logger.Error($"Could not open image file cache directory '{_cacheDir}'");
			return;
		}

		var err = dir.ListDirBegin();
		if (err != Error.Ok)
		{
			_logger.Error($"Could not start list_dir_begin in '{_cacheDir}'");
			return;
		}

		while (true)
		{
			string fpath = dir.GetNext();
			if (fpath == "")
			{
				break;
			}
			if (fpath.EndsWith(".cache"))
			{
				_logger.Debug($"Deleting {fpath}");
				err = dir.Remove(fpath);
				if (err != Error.Ok)
				{
					_logger.Error($"Failed to delete cache file '{_cacheDir.PathJoin(fpath)}': {HTErrors.GetMessage(err)}");
				}
			}
		}

		_cacheImageInfo.Clear();
	}

	private void SaveThreadFunc()
	{
		while (_saveThreadRunning)
		{
			_saveQueueMutex.Lock();
			var toSave = new List<Dictionary>(_saveQueue);
			_saveQueue.Clear();
			_saveQueueMutex.Unlock();

			if (toSave.Count == 0)
			{
				if (UseThread)
				{
					_saveSemaphore.Wait();
				}
				continue;
			}

			FileAccess f = null;
			string path = "";

			foreach (var item in toSave)
			{
				if ((string)item["path"] != path)
				{
					f = null;
					path = (string)item["path"];

					f = FileAccess.Open(path, FileAccess.ModeFlags.ReadWrite);
					if (f == null)
					{
						var err = FileAccess.GetOpenError();
						CallDeferred(MethodName.OnError, $"Could not open file {path}: {HTErrors.GetMessage(err)}");
						path = "";
						continue;
					}
				}

				f.Seek((ulong)item["data_offset"]);
				WriteImage(f, (Image)item["image"]);
				CallDeferred(MethodName.OnImageSaved, item);
			}

			f = null;

			if (!UseThread)
			{
				break;
			}
		}
	}

	private void OnError(string msg)
	{
		_logger.Error(msg);
	}

	private void OnImageSaved(Dictionary item)
	{
		_logger.Debug($"Saved {item["path"]}");
		item["saved"] = true;
		item["image"] = new Godot.Variant(); //This was a null???
	}
}
