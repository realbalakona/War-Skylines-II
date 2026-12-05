using System;
using System.IO;
using System.Security;

namespace WarSkylinesII.GroundIntegration
{
	internal static class GroundContentPaths
	{
		internal static string Resolve(string executablePath, string assemblyLocation, string localModDirectory)
		{
			string text = ExecutableDirectory(executablePath) ?? ExecutableDirectory(assemblyLocation);
			if (text == null)
			{
				text = AbsoluteDirectory(localModDirectory);
			}
			if (text != null)
			{
				return Path.Combine(text, "GroundModels");
			}
			return null;
		}

		private static string ExecutableDirectory(string path)
		{
			string text = AbsoluteDirectory(path);
			if (text == null)
			{
				return null;
			}
			try
			{
				return Path.GetDirectoryName(text);
			}
			catch (ArgumentException)
			{
				return null;
			}
			catch (NotSupportedException)
			{
				return null;
			}
		}

		private static string AbsoluteDirectory(string path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				return null;
			}
			try
			{
				if (!Path.IsPathRooted(path))
				{
					return null;
				}
				return Path.GetFullPath(path);
			}
			catch (ArgumentException)
			{
				return null;
			}
			catch (NotSupportedException)
			{
				return null;
			}
			catch (PathTooLongException)
			{
				return null;
			}
			catch (SecurityException)
			{
				return null;
			}
		}
	}
}
