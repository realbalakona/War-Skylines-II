using System;
using System.IO;
using UnityEngine;

namespace WarSkylinesII
{
	internal static class WarLog
	{
		private static readonly object Sync = new object();

		private static string _logPath;

		private static bool _initialized;

		internal static string LogPath => _logPath ?? string.Empty;

		internal static string DisplayPath
		{
			get
			{
				if (!string.IsNullOrEmpty(_logPath))
				{
					return "Cities Skylines II\\Logs\\WarSkylinesII.log";
				}
				return "Player.log (file logger unavailable)";
			}
		}

		internal static void Initialize()
		{
			if (_initialized)
			{
				return;
			}
			_initialized = true;
			try
			{
				string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
				DirectoryInfo directoryInfo = new DirectoryInfo(folderPath);
				string text = ((directoryInfo.Parent != null) ? directoryInfo.Parent.FullName : folderPath);
				string text2 = Path.Combine(text, "LocalLow", "Colossal Order", "Cities Skylines II", "Logs");
				Directory.CreateDirectory(text2);
				_logPath = Path.Combine(text2, "WarSkylinesII.log");
				File.WriteAllText(_logPath, string.Empty);
			}
			catch (Exception ex)
			{
				_logPath = null;
				try
				{
					UnityEngine.Debug.LogWarning("[WarSkylinesII] FILE LOGGER INIT FAILED: " + ex.Message);
				}
				catch
				{
				}
			}
		}

		internal static void Shutdown()
		{
			_initialized = false;
		}

		internal static void Info(string message)
		{
			Write("INFO", message);
		}

		internal static void Warn(string message)
		{
			Write("WARN", message);
		}

		internal static void Error(string message)
		{
			Write("ERROR", message);
		}

		private static void Write(string level, string message)
		{
			string text = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] [" + level + "] [WarSkylinesII] " + message;
			try
			{
				if (level == "ERROR")
				{
					UnityEngine.Debug.LogError(text);
				}
				else if (level == "WARN")
				{
					UnityEngine.Debug.LogWarning(text);
				}
				else
				{
					UnityEngine.Debug.Log(text);
				}
			}
			catch
			{
			}
			try
			{
				lock (Sync)
				{
					if (!string.IsNullOrEmpty(_logPath))
					{
						File.AppendAllText(_logPath, text + Environment.NewLine);
					}
				}
			}
			catch
			{
			}
		}
	}
}
