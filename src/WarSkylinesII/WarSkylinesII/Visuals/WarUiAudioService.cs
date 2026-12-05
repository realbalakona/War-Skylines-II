using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class WarUiAudioService
	{
		private static readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "back", "WS2_UI2_Back.wav" },
			{ "cancel", "WS2_UI2_Cancel.wav" },
			{ "click_primary", "WS2_UI2_ClickPrimary.wav" },
			{ "click_secondary", "WS2_UI2_ClickSecondary.wav" },
			{ "confirm", "WS2_UI2_Confirm.wav" },
			{ "error", "WS2_UI2_Error.wav" },
			{ "hover", "WS2_UI2_Hover.wav" },
			{ "insufficient_resources", "WS2_UI2_InsufficientResources.wav" },
			{ "panel_close", "WS2_UI2_PanelClose.wav" },
			{ "panel_open", "WS2_UI2_PanelOpen.wav" },
			{ "pause", "WS2_UI2_Pause.wav" },
			{ "purchase", "WS2_UI2_Purchase.wav" },
			{ "save", "WS2_UI2_Save.wav" },
			{ "tab_switch", "WS2_UI2_TabSwitch.wav" },
			{ "unpause", "WS2_UI2_Unpause.wav" },
			{ "wm_airbase_select", "WS2_WM_AirbaseSelect.wav" },
			{ "wm_allied_aircraft_ping", "WS2_WM_AlliedAircraftPing.wav" },
			{ "wm_allied_track_select", "WS2_WM_AlliedTrackSelect.wav" },
			{ "wm_city_select", "WS2_WM_CitySelect.wav" },
			{ "wm_close", "WS2_WM_Close.wav" },
			{ "wm_hostile_aircraft_ping", "WS2_WM_HostileAircraftPing.wav" },
			{ "wm_hostile_track_select", "WS2_WM_HostileTrackSelect.wav" },
			{ "wm_incoming_package", "WS2_WM_IncomingPackage.wav" },
			{ "wm_info_collapse", "WS2_WM_InfoCollapse.wav" },
			{ "wm_info_expand", "WS2_WM_InfoExpand.wav" },
			{ "wm_intercept_confirmed", "WS2_WM_InterceptConfirmed.wav" },
			{ "wm_intercept_failed", "WS2_WM_InterceptFailed.wav" },
			{ "wm_intercept_order", "WS2_WM_InterceptOrder.wav" },
			{ "wm_layer_off", "WS2_WM_LayerOff.wav" },
			{ "wm_layer_on", "WS2_WM_LayerOn.wav" },
			{ "wm_new_hostile_contact", "WS2_WM_NewHostileContact.wav" },
			{ "wm_no_interceptor", "WS2_WM_NoInterceptorAvailable.wav" },
			{ "wm_open", "WS2_WM_Open.wav" },
			{ "wm_package_launched", "WS2_WM_PackageLaunched.wav" },
			{ "wm_package_resolved", "WS2_WM_PackageResolved.wav" },
			{ "wm_patrol_diverted", "WS2_WM_PatrolDiverted.wav" },
			{ "wm_position_ping", "WS2_WM_PositionPing.wav" },
			{ "wm_regional_strike", "WS2_WM_RegionalStrike.wav" },
			{ "wm_search_focus", "WS2_WM_SearchFocus.wav" },
			{ "wm_search_result", "WS2_WM_SearchResult.wav" },
			{ "wm_target_destroyed", "WS2_WM_TargetDestroyed.wav" },
			{ "wm_track_acquired", "WS2_WM_TrackAcquired.wav" },
			{ "wm_track_lost", "WS2_WM_TrackLost.wav" }
		};

		private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

		private static readonly Dictionary<string, float> LastPlayed = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

		private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		private static bool s_loggedReady;

		internal static int RegisteredCueCount => Files.Count;

		internal static void Initialize()
		{
			if (!s_loggedReady)
			{
				s_loggedReady = true;
				WarLog.Info("UI AUDIO SYSTEM READY v0.1.1.40: " + Files.Count + " supplied UI/World Map cues registered with backend debounce.");
			}
		}

		internal static bool Play(string cue, float volume = 0.72f)
		{
			Initialize();
			if (string.IsNullOrWhiteSpace(cue) || !Files.ContainsKey(cue))
			{
				return false;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (LastPlayed.TryGetValue(cue, out var value) && realtimeSinceStartup - value < 0.055f)
			{
				return false;
			}
			LastPlayed[cue] = realtimeSinceStartup;
			AudioClip clip = GetClip(cue);
			if (clip == null)
			{
				return false;
			}
			try
			{
				GameObject gameObject = new GameObject("WSII UI SFX " + cue)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.clip = clip;
				audioSource.volume = Mathf.Clamp01(volume * WarRuntimeSettings.AudioMaster * WarRuntimeSettings.AudioInterface);
				audioSource.spatialBlend = 0f;
				audioSource.dopplerLevel = 0f;
				audioSource.playOnAwake = false;
				audioSource.loop = false;
				audioSource.Play();
				UnityEngine.Object.Destroy(gameObject, Mathf.Max(0.4f, clip.length + 0.12f));
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("UI AUDIO PLAY FAILED: cue=" + cue + " error=" + ex.Message);
				return false;
			}
		}

		private static AudioClip GetClip(string cue)
		{
			if (Clips.TryGetValue(cue, out var value) && value != null)
			{
				return value;
			}
			if (Missing.Contains(cue))
			{
				return null;
			}
			string text = Files[cue];
			string text2 = WarAudioService.FindAssetPath("Audio/UI", text);
			if (!string.IsNullOrEmpty(text2) && File.Exists(text2))
			{
				try
				{
					using FileStream stream = File.OpenRead(text2);
					AudioClip audioClip = WarAudioService.LoadPcmWave(stream, "WSII UI " + cue);
					if (audioClip != null)
					{
						Clips[cue] = audioClip;
						return audioClip;
					}
				}
				catch
				{
				}
			}
			try
			{
				string name = "WarSkylinesII.Assets.Audio.UI." + text;
				using Stream stream2 = typeof(WarUiAudioService).Assembly.GetManifestResourceStream(name);
				AudioClip audioClip2 = WarAudioService.LoadPcmWave(stream2, "WSII UI " + cue);
				if (audioClip2 != null)
				{
					Clips[cue] = audioClip2;
					return audioClip2;
				}
			}
			catch
			{
			}
			Missing.Add(cue);
			WarLog.Warn("UI AUDIO ASSET MISSING: cue=" + cue + " file=" + text + ".");
			return null;
		}
	}
}
