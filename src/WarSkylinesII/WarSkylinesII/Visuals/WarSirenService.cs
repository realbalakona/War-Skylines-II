using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class WarSirenService
	{
		private sealed class SirenOption
		{
			public string FileName;

			public string Label;

			public string DiskPath;

			public string ResourceName;
		}

		private static readonly List<SirenOption> Options = new List<SirenOption>();

		private static readonly Dictionary<int, AudioClip> Clips = new Dictionary<int, AudioClip>();

		private static bool s_catalogReady;

		private static GameObject s_activeRoot;

		private static GameObject s_previewRoot;

		internal static int OptionCount
		{
			get
			{
				EnsureCatalog();
				return Options.Count;
			}
		}

		internal static void UpdateVolume()
		{
			float volume = Mathf.Clamp01(WarRuntimeSettings.SirenVolume * WarRuntimeSettings.AudioMaster);
			if (s_activeRoot != null)
			{
				AudioSource component = s_activeRoot.GetComponent<AudioSource>();
				if (component != null)
				{
					component.volume = volume;
				}
			}
			if (s_previewRoot != null)
			{
				AudioSource component2 = s_previewRoot.GetComponent<AudioSource>();
				if (component2 != null)
				{
					component2.volume = volume;
				}
			}
		}

		internal static string GetOptionsJson()
		{
			EnsureCatalog();
			StringBuilder stringBuilder = new StringBuilder(256);
			stringBuilder.Append('[');
			AppendJsonString(stringBuilder, "Off");
			for (int i = 0; i < Options.Count; i++)
			{
				stringBuilder.Append(',');
				AppendJsonString(stringBuilder, Options[i].Label);
			}
			stringBuilder.Append(']');
			return stringBuilder.ToString();
		}

		internal static string GetSelectedLabel(int selection)
		{
			EnsureCatalog();
			if (selection <= 0 || selection > Options.Count)
			{
				return "Off";
			}
			return Options[selection - 1].Label;
		}

		internal static void Stop()
		{
			try
			{
				if (s_activeRoot != null)
				{
					UnityEngine.Object.Destroy(s_activeRoot);
				}
			}
			catch
			{
			}
			s_activeRoot = null;
		}

		internal static void StopPreview()
		{
			if (s_previewRoot != null)
			{
				UnityEngine.Object.Destroy(s_previewRoot);
			}
			s_previewRoot = null;
		}

		internal static bool PreviewSelected()
		{
			EnsureCatalog();
			StopPreview();
			int sirenSelection = WarRuntimeSettings.SirenSelection;
			if (sirenSelection <= 0 || sirenSelection > Options.Count)
			{
				return false;
			}
			AudioClip clip = GetClip(sirenSelection);
			if (clip == null)
			{
				return false;
			}
			try
			{
				GameObject gameObject = new GameObject("WSII Siren Preview")
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.clip = clip;
				audioSource.volume = Mathf.Clamp01(WarRuntimeSettings.SirenVolume * WarRuntimeSettings.AudioMaster);
				audioSource.spatialBlend = 0f;
				audioSource.dopplerLevel = 0f;
				audioSource.loop = false;
				audioSource.playOnAwake = false;
				audioSource.Play();
				s_previewRoot = gameObject;
				UnityEngine.Object.Destroy(gameObject, Mathf.Min(8f, clip.length + 0.1f));
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("SIREN PREVIEW: " + ex.Message);
				StopPreview();
				return false;
			}
		}

		internal static bool PlaySelected()
		{
			EnsureCatalog();
			int sirenSelection = WarRuntimeSettings.SirenSelection;
			if (sirenSelection <= 0 || sirenSelection > Options.Count)
			{
				return false;
			}
			float num = Mathf.Clamp01(WarRuntimeSettings.SirenVolume * WarRuntimeSettings.AudioMaster);
			if (num <= 0.001f)
			{
				return false;
			}
			AudioClip clip = GetClip(sirenSelection);
			if (clip == null)
			{
				return false;
			}
			try
			{
				Stop();
				GameObject gameObject = new GameObject("WSII Air Raid Siren")
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.clip = clip;
				audioSource.volume = num;
				audioSource.spatialBlend = 0f;
				audioSource.dopplerLevel = 0f;
				audioSource.loop = false;
				audioSource.playOnAwake = false;
				audioSource.priority = 32;
				audioSource.Play();
				s_activeRoot = gameObject;
				UnityEngine.Object.Destroy(gameObject, Mathf.Max(0.5f, clip.length + 0.25f));
				WarLog.Info("AIR RAID SIREN PLAY: option='" + GetSelectedLabel(sirenSelection) + "' volume=" + (num * 100f).ToString("0", CultureInfo.InvariantCulture) + "%.");
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("AIR RAID SIREN PLAY FAILED: " + ex.Message);
				return false;
			}
		}

		internal static void RefreshCatalog()
		{
			Stop();
			StopPreview();
			Options.Clear();
			Clips.Clear();
			s_catalogReady = false;
			EnsureCatalog();
		}

		private static void EnsureCatalog()
		{
			if (s_catalogReady)
			{
				return;
			}
			s_catalogReady = true;
			Dictionary<string, SirenOption> dictionary = new Dictionary<string, SirenOption>(StringComparer.OrdinalIgnoreCase);
			try
			{
				string persistentDataPath = Application.persistentDataPath;
				string[] array = new string[2]
				{
					Path.Combine(persistentDataPath, "Mods", "WarSkylinesII", "Audio", "Sirens"),
					Path.Combine(persistentDataPath, "Mods", "WarSkylinesII", "Assets", "Audio", "Sirens")
				};
				foreach (string text in array)
				{
					if (string.IsNullOrEmpty(text) || !Directory.Exists(text))
					{
						continue;
					}
					string[] files = Directory.GetFiles(text, "*.wav", SearchOption.TopDirectoryOnly);
					for (int j = 0; j < files.Length; j++)
					{
						string fileName = Path.GetFileName(files[j]);
						if (!dictionary.TryGetValue(fileName, out var value))
						{
							value = (dictionary[fileName] = new SirenOption
							{
								FileName = fileName,
								Label = BuildLabel(fileName)
							});
						}
						value.DiskPath = files[j];
					}
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("SIREN DISK CATALOG WARNING: " + ex.Message);
			}
			try
			{
				Assembly assembly = typeof(WarSirenService).Assembly;
				string text2 = "WarSkylinesII.Assets.Audio.Sirens.";
				string[] manifestResourceNames = assembly.GetManifestResourceNames();
				foreach (string text3 in manifestResourceNames)
				{
					if (text3.StartsWith(text2, StringComparison.Ordinal) && text3.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
					{
						string text4 = text3.Substring(text2.Length);
						if (!dictionary.TryGetValue(text4, out var value2))
						{
							value2 = (dictionary[text4] = new SirenOption
							{
								FileName = text4,
								Label = BuildLabel(text4)
							});
						}
						value2.ResourceName = text3;
					}
				}
			}
			catch (Exception ex2)
			{
				WarLog.Warn("SIREN EMBEDDED CATALOG WARNING: " + ex2.Message);
			}
			List<SirenOption> list = new List<SirenOption>(dictionary.Values);
			list.Sort((SirenOption a, SirenOption b) =>
			{
				bool flag = a.FileName.Equals("cram_incoming_alarm.wav", StringComparison.OrdinalIgnoreCase);
				bool flag2 = b.FileName.Equals("cram_incoming_alarm.wav", StringComparison.OrdinalIgnoreCase);
				return (flag != flag2) ? (flag ? 1 : (-1)) : string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
			});
			Options.AddRange(list);
			WarLog.Info("AIR RAID SIREN CATALOG READY v0.1.1.1: options=" + Options.Count + " (+ Off). Labels use '[name] Air Raid Siren' or '[name] EAS Siren'.");
		}

		private static AudioClip GetClip(int selection)
		{
			if (Clips.TryGetValue(selection, out var value) && value != null)
			{
				return value;
			}
			if (selection <= 0 || selection > Options.Count)
			{
				return null;
			}
			SirenOption sirenOption = Options[selection - 1];
			if (!string.IsNullOrEmpty(sirenOption.DiskPath) && File.Exists(sirenOption.DiskPath))
			{
				try
				{
					using FileStream stream = File.OpenRead(sirenOption.DiskPath);
					AudioClip audioClip = WarAudioService.LoadPcmWave(stream, "WSII " + sirenOption.Label);
					if (audioClip != null)
					{
						Clips[selection] = audioClip;
						return audioClip;
					}
				}
				catch (Exception ex)
				{
					WarLog.Warn("SIREN DISK LOAD WARNING: file=" + sirenOption.FileName + " error=" + ex.Message);
				}
			}
			if (!string.IsNullOrEmpty(sirenOption.ResourceName))
			{
				try
				{
					using Stream stream2 = typeof(WarSirenService).Assembly.GetManifestResourceStream(sirenOption.ResourceName);
					AudioClip audioClip2 = WarAudioService.LoadPcmWave(stream2, "WSII " + sirenOption.Label);
					if (audioClip2 != null)
					{
						Clips[selection] = audioClip2;
						return audioClip2;
					}
				}
				catch (Exception ex2)
				{
					WarLog.Warn("SIREN EMBEDDED LOAD WARNING: file=" + sirenOption.FileName + " error=" + ex2.Message);
				}
			}
			WarLog.Warn("SIREN ASSET MISSING/UNREADABLE: " + sirenOption.FileName + ". PCM WAV is required.");
			return null;
		}

		private static string BuildLabel(string fileName)
		{
			string text = Path.GetFileNameWithoutExtension(fileName) ?? string.Empty;
			string text2 = text.ToLowerInvariant();
			if (text2 == "cram_incoming_alarm")
			{
				return "C-RAM Incoming Alarm";
			}
			if (text2.Contains("neba55"))
			{
				return "NEBA55 Air Raid Siren";
			}
			if (text2.Contains("greece"))
			{
				return "Greece EAS Siren";
			}
			if (text2.Contains("france"))
			{
				return "France EAS Siren";
			}
			if (text2.Contains("singapore"))
			{
				return "Singapore EAS Siren";
			}
			if (text2.Contains("clm"))
			{
				return "CLM Air Raid Siren";
			}
			if (text2.Contains("usa"))
			{
				return "USA EAS Siren";
			}
			bool flag = text2.IndexOf("eas", StringComparison.OrdinalIgnoreCase) >= 0;
			text = text.Replace('_', ' ').Replace('-', ' ');
			string text3 = text.ToLowerInvariant().Replace("jeremayjimenez", " ");
			string[] array = new string[8] { "air raid siren", "air raid alert", "air raid", "eas alarm", "eas siren", "eas", "alarm", "siren" };
			for (int i = 0; i < array.Length; i++)
			{
				text3 = text3.Replace(array[i], " ");
			}
			while (text3.Contains("  "))
			{
				text3 = text3.Replace("  ", " ");
			}
			text3 = text3.Trim();
			if (text3.Length == 0)
			{
				text3 = "standard";
			}
			return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text3) + (flag ? " EAS Siren" : " Air Raid Siren");
		}

		private static void AppendJsonString(StringBuilder sb, string value)
		{
			sb.Append('"');
			string text = value ?? string.Empty;
			foreach (char c in text)
			{
				switch (c)
				{
				case '"':
				case '\\':
					sb.Append('\\');
					sb.Append(c);
					break;
				case '\n':
					sb.Append("\\n");
					break;
				case '\r':
					sb.Append("\\r");
					break;
				default:
					sb.Append(c);
					break;
				}
			}
			sb.Append('"');
		}
	}
}
