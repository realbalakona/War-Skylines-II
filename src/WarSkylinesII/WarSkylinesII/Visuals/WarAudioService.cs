using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class WarAudioService
	{
		private static readonly Dictionary<WarAudioCue, AudioClip> Clips = new Dictionary<WarAudioCue, AudioClip>();

		private static readonly HashSet<WarAudioCue> Failed = new HashSet<WarAudioCue>();

		private static bool s_loggedReady;

		internal static void Initialize()
		{
			if (!s_loggedReady)
			{
				s_loggedReady = true;
				WarLog.Info("AUDIO SYSTEM READY v0.1.1.40: full 3D positional combat audio + long-distance echo layers enabled; disk + embedded-resource loading active.");
			}
		}

		internal static bool Play3D(WarAudioCue cue, Vector3 position, float volume, float minDistance, float maxDistance)
		{
			volume *= WarRuntimeSettings.AudioMaster * ((cue == WarAudioCue.AASelection) ? WarRuntimeSettings.AudioInterface : WarRuntimeSettings.AudioCombat);
			Initialize();
			AudioClip clip = GetClip(cue);
			if (clip == null)
			{
				return false;
			}
			WarAudioCue echoCue = GetEchoCue(cue);
			AudioClip audioClip = ((echoCue == cue) ? clip : GetClip(echoCue));
			if (audioClip == null)
			{
				audioClip = clip;
			}
			try
			{
				float num = 0f;
				try
				{
					Camera main = Camera.main;
					if (main != null)
					{
						num = Vector3.Distance(main.transform.position, position);
					}
				}
				catch
				{
				}
				bool num2 = cue == WarAudioCue.PatriotLaunch || cue == WarAudioCue.HawkLaunch || cue == WarAudioCue.JetMissileLaunch || cue == WarAudioCue.PatriotLaunchCity || cue == WarAudioCue.JetMissileLaunchCity;
				bool flag = cue == WarAudioCue.DroneImpact || cue == WarAudioCue.MissileImpact || cue == WarAudioCue.AirInterception || cue == WarAudioCue.WaterImpact || cue == WarAudioCue.DroneImpactCity || cue == WarAudioCue.MissileImpactCity || cue == WarAudioCue.AirInterceptionCity || cue == WarAudioCue.WaterImpactCity;
				if (num2)
				{
					volume *= 0.65f;
				}
				if (flag)
				{
					minDistance *= 2f;
				}
				float num3 = Mathf.Max(maxDistance, 8000f);
				float maxDistance2 = Mathf.Max(num3 * 1.85f, 14000f);
				float maxDistance3 = Mathf.Max(num3 * 2.6f, 19000f);
				float num4 = Mathf.Clamp01(num / Mathf.Max(1f, num3));
				float delay = 0.18f + num4 * 0.42f;
				float num5 = 0.52f + num4 * 0.78f;
				GameObject gameObject = new GameObject("WSII Audio " + cue);
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.transform.position = position;
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				ConfigureSource(audioSource, clip, Mathf.Clamp01(volume), minDistance, num3, 1f);
				audioSource.Play();
				GameObject gameObject2 = new GameObject("WSII Echo Near " + cue);
				gameObject2.hideFlags = HideFlags.HideAndDontSave;
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				AudioSource audioSource2 = gameObject2.AddComponent<AudioSource>();
				ConfigureSource(audioSource2, audioClip, Mathf.Clamp01(volume * 0.33f), Mathf.Max(flag ? 180f : 90f, minDistance * 1.6f), maxDistance2, 0.985f);
				gameObject2.AddComponent<AudioLowPassFilter>().cutoffFrequency = 4200f;
				audioSource2.PlayDelayed(delay);
				GameObject gameObject3 = new GameObject("WSII Echo Far " + cue);
				gameObject3.hideFlags = HideFlags.HideAndDontSave;
				gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
				AudioSource audioSource3 = gameObject3.AddComponent<AudioSource>();
				ConfigureSource(audioSource3, audioClip, Mathf.Clamp01(volume * 0.18f), Mathf.Max(flag ? 320f : 160f, minDistance * 2.6f), maxDistance3, 0.955f);
				gameObject3.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2600f;
				audioSource3.PlayDelayed(num5);
				UnityEngine.Object.Destroy(gameObject, Mathf.Max(0.5f, Mathf.Max(clip.length, audioClip.length) + num5 + 0.75f));
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("AUDIO PLAY FAILED: cue=" + cue.ToString() + " error=" + ex.Message);
				return false;
			}
		}

		internal static AudioClip GetLoopClip(WarAudioCue cue)
		{
			Initialize();
			return GetClip(cue);
		}

		internal static bool Play2D(WarAudioCue cue, float volume)
		{
			volume *= WarRuntimeSettings.AudioMaster * ((cue == WarAudioCue.AASelection) ? WarRuntimeSettings.AudioInterface : WarRuntimeSettings.AudioCombat);
			Initialize();
			AudioClip clip = GetClip(cue);
			if (clip == null)
			{
				return false;
			}
			try
			{
				GameObject gameObject = new GameObject("WSII UI Audio " + cue)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.clip = clip;
				audioSource.volume = Mathf.Clamp01(volume);
				audioSource.spatialBlend = 0f;
				audioSource.dopplerLevel = 0f;
				audioSource.playOnAwake = false;
				audioSource.loop = false;
				audioSource.Play();
				UnityEngine.Object.Destroy(gameObject, Mathf.Max(0.5f, clip.length + 0.2f));
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("AUDIO UI PLAY FAILED: cue=" + cue.ToString() + " error=" + ex.Message);
				return false;
			}
		}

		private static void BoostInterception(WarAudioCue cue, AudioClip clip)
		{
			if (cue != WarAudioCue.AirInterception && cue != WarAudioCue.AirInterceptionCity)
			{
				return;
			}
			float[] array = new float[clip.samples * clip.channels];
			if (clip.GetData(array, 0))
			{
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = Mathf.Clamp(array[i] * 2f, -1f, 1f);
				}
				clip.SetData(array, 0);
			}
		}

		private static void ConfigureSource(AudioSource source, AudioClip clip, float volume, float minDistance, float maxDistance, float pitch)
		{
			source.clip = clip;
			source.volume = volume;
			source.pitch = pitch;
			source.spatialBlend = 1f;
			source.dopplerLevel = 0.06f;
			source.spread = 18f;
			source.rolloffMode = AudioRolloffMode.Logarithmic;
			source.minDistance = Mathf.Max(1f, minDistance);
			source.maxDistance = Mathf.Max(source.minDistance + 1f, maxDistance);
			source.playOnAwake = false;
			source.loop = false;
		}

		private static AudioClip GetClip(WarAudioCue cue)
		{
			if (Clips.TryGetValue(cue, out var value) && value != null)
			{
				return value;
			}
			if (Failed.Contains(cue))
			{
				return null;
			}
			string fileName = GetFileName(cue);
			string text = FindAssetPath("Audio", fileName);
			if (!string.IsNullOrEmpty(text) && File.Exists(text))
			{
				try
				{
					using FileStream stream = File.OpenRead(text);
					AudioClip audioClip = LoadPcmWave(stream, "WSII " + cue);
					if (audioClip != null)
					{
						BoostInterception(cue, audioClip);
						Clips[cue] = audioClip;
						WarLog.Info("AUDIO ASSET READY: cue=" + cue.ToString() + " source=disk file=" + fileName + " duration=" + audioClip.length.ToString("0.00") + "s channels=" + audioClip.channels + " rate=" + audioClip.frequency + "Hz.");
						return audioClip;
					}
				}
				catch (Exception ex)
				{
					WarLog.Warn("AUDIO DISK LOAD WARNING: cue=" + cue.ToString() + " error=" + ex.Message + "; trying embedded resource.");
				}
			}
			string name = "WarSkylinesII.Assets.Audio." + fileName;
			try
			{
				using Stream stream2 = typeof(WarAudioService).Assembly.GetManifestResourceStream(name);
				if (stream2 != null)
				{
					AudioClip audioClip2 = LoadPcmWave(stream2, "WSII " + cue);
					if (audioClip2 != null)
					{
						BoostInterception(cue, audioClip2);
						Clips[cue] = audioClip2;
						WarLog.Info("AUDIO ASSET READY: cue=" + cue.ToString() + " source=embedded file=" + fileName + " duration=" + audioClip2.length.ToString("0.00") + "s channels=" + audioClip2.channels + " rate=" + audioClip2.frequency + "Hz.");
						return audioClip2;
					}
				}
			}
			catch (Exception ex2)
			{
				WarLog.Warn("AUDIO EMBEDDED LOAD EXCEPTION: cue=" + cue.ToString() + " error=" + ex2.Message);
			}
			Failed.Add(cue);
			WarLog.Warn("AUDIO ASSET MISSING: cue=" + cue.ToString() + " file=" + fileName + " (disk and embedded resource unavailable).");
			return null;
		}

		private static WarAudioCue GetEchoCue(WarAudioCue cue)
		{
			return cue switch
			{
				WarAudioCue.DroneImpact => WarAudioCue.DroneImpactCity, 
				WarAudioCue.MissileImpact => WarAudioCue.MissileImpactCity, 
				WarAudioCue.AirInterception => WarAudioCue.AirInterceptionCity, 
				WarAudioCue.PatriotLaunch => WarAudioCue.PatriotLaunchCity, 
				WarAudioCue.WaterImpact => WarAudioCue.WaterImpactCity, 
				WarAudioCue.JetMissileLaunch => WarAudioCue.JetMissileLaunchCity, 
				WarAudioCue.Aa30mmFire => WarAudioCue.Aa30mmFireCity, 
				_ => cue, 
			};
		}

		private static string GetFileName(WarAudioCue cue)
		{
			return cue switch
			{
				WarAudioCue.GepardFire => "gepard_fire.wav", 
				WarAudioCue.DroneImpact => "WS2_Drone_Impact_Close.wav", 
				WarAudioCue.DroneImpactCity => "WS2_Drone_Impact_City.wav", 
				WarAudioCue.MissileImpact => "WS2_Large_Missile_Impact_Close.wav", 
				WarAudioCue.MissileImpactCity => "WS2_Large_Missile_Impact_City.wav", 
				WarAudioCue.AirInterception => "WS2_Midair_Interception_Close.wav", 
				WarAudioCue.AirInterceptionCity => "WS2_Midair_Interception_City.wav", 
				WarAudioCue.PatriotLaunch => "WS2_SAM_Patriot_Launch_Close.wav", 
				WarAudioCue.PatriotLaunchCity => "WS2_SAM_Patriot_Launch_City.wav", 
				WarAudioCue.HawkLaunch => "hawk_launch.wav", 
				WarAudioCue.CramFire => "cram_firing.wav", 
				WarAudioCue.AASelection => "aa_selection.wav", 
				WarAudioCue.DroneEngine => "drone_engine.wav", 
				WarAudioCue.WaterImpact => "WS2_Water_Impact_Close.wav", 
				WarAudioCue.WaterImpactCity => "WS2_Water_Impact_City.wav", 
				WarAudioCue.JetMissileLaunch => "WS2_Jet_Missile_Launch_Close.wav", 
				WarAudioCue.JetMissileLaunchCity => "WS2_Jet_Missile_Launch_City.wav", 
				WarAudioCue.JetCannon => "WS2_Jet_Cannon_Burst_APPROVED.wav", 
				WarAudioCue.Aa30mmFire => "WS2_AA_K30_Biho_30mm_Burst_Close.wav", 
				WarAudioCue.Aa30mmFireCity => "WS2_AA_K30_Biho_30mm_Burst_City.wav", 
				_ => string.Empty, 
			};
		}

		internal static string FindAssetPath(string folder, string fileName)
		{
			string text = string.Empty;
			try
			{
				text = Application.persistentDataPath;
			}
			catch
			{
			}
			List<string> list = new List<string>();
			if (!string.IsNullOrEmpty(text))
			{
				list.Add(Path.Combine(text, "Mods", "WarSkylinesII", folder, fileName));
				list.Add(Path.Combine(text, "Mods", "WarSkylinesII", "Assets", folder, fileName));
			}
			for (int i = 0; i < list.Count; i++)
			{
				try
				{
					if (File.Exists(list[i]))
					{
						return list[i];
					}
				}
				catch
				{
				}
			}
			return null;
		}

		internal static AudioClip LoadPcmWave(Stream stream, string clipName)
		{
			if (stream == null || !stream.CanRead)
			{
				return null;
			}
			if (stream.CanSeek)
			{
				stream.Position = 0L;
			}
			using BinaryReader binaryReader = new BinaryReader(stream);
			if (new string(binaryReader.ReadChars(4)) != "RIFF")
			{
				return null;
			}
			binaryReader.ReadInt32();
			if (new string(binaryReader.ReadChars(4)) != "WAVE")
			{
				return null;
			}
			short num = 0;
			short num2 = 0;
			int num3 = 0;
			short num4 = 0;
			byte[] array = null;
			while (stream.Position + 8 <= stream.Length)
			{
				string text = new string(binaryReader.ReadChars(4));
				int num5 = binaryReader.ReadInt32();
				long num6 = stream.Position + num5;
				if (text == "fmt ")
				{
					num = binaryReader.ReadInt16();
					num2 = binaryReader.ReadInt16();
					num3 = binaryReader.ReadInt32();
					binaryReader.ReadInt32();
					binaryReader.ReadInt16();
					num4 = binaryReader.ReadInt16();
				}
				else if (text == "data")
				{
					array = binaryReader.ReadBytes(num5);
				}
				if (stream.CanSeek)
				{
					stream.Position = Math.Min(stream.Length, num6 + (num5 & 1));
				}
				if (array != null && num2 > 0 && num3 > 0 && num4 > 0)
				{
					break;
				}
			}
			if (num != 1 || num2 <= 0 || num3 <= 0 || num4 != 16 || array == null || array.Length < 2)
			{
				return null;
			}
			int num7 = array.Length / 2 / num2;
			float[] array2 = new float[num7 * num2];
			int num8 = 0;
			for (int i = 0; i < array2.Length; i++)
			{
				short num9 = (short)(array[num8] | (array[num8 + 1] << 8));
				array2[i] = (float)num9 / 32768f;
				num8 += 2;
			}
			AudioClip audioClip = AudioClip.Create(clipName, num7, num2, num3, stream: false);
			audioClip.SetData(array2, 0);
			return audioClip;
		}
	}
}
