using System;
using System.Collections.Generic;
using Game.Input;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace WarSkylinesII.UI
{
	// Fix61: one key opens and closes the War Room. The first candidate that no game action is bound to
	// (checked against the player's current key bindings) is used; its label is shown in the UI.
	internal sealed class WarRoomHotkey
	{
		internal struct Combo
		{
			public Key Key;
			public string Path;
			public bool Ctrl;
			public bool Shift;
			public bool Alt;
			public string Label;
		}

		internal static readonly Combo[] Candidates = new Combo[]
		{
			new Combo { Key = Key.W, Path = "<Keyboard>/w", Ctrl = true, Label = "Ctrl+W" },
			new Combo { Key = Key.F8, Path = "<Keyboard>/f8", Label = "F8" },
			new Combo { Key = Key.F7, Path = "<Keyboard>/f7", Label = "F7" },
			new Combo { Key = Key.W, Path = "<Keyboard>/w", Ctrl = true, Shift = true, Label = "Ctrl+Shift+W" },
			new Combo { Key = Key.F6, Path = "<Keyboard>/f6", Label = "F6" }
		};

		private bool _resolved;

		private int _chosen = -1;

		private int _attempts;

		public int ToggleCount { get; private set; }

		public string Label => (_chosen >= 0) ? Candidates[_chosen].Label : string.Empty;

		// Call once per frame; returns true when the label or the toggle count changed.
		public bool Update(bool active)
		{
			bool changed = false;
			if (!_resolved)
			{
				changed = Resolve();
			}
			if (!active || _chosen < 0)
			{
				return changed;
			}
			InputManager input = InputManager.instance;
			if (input != null && input.hasInputFieldFocus)
			{
				return changed;
			}
			Keyboard keyboard = Keyboard.current;
			if (keyboard == null)
			{
				return changed;
			}
			Combo combo = Candidates[_chosen];
			KeyControl key = keyboard[combo.Key];
			if (key == null || !key.wasPressedThisFrame)
			{
				return changed;
			}
			if (keyboard.ctrlKey.isPressed != combo.Ctrl || keyboard.shiftKey.isPressed != combo.Shift || keyboard.altKey.isPressed != combo.Alt)
			{
				return changed;
			}
			ToggleCount++;
			return true;
		}

		private bool Resolve()
		{
			InputManager input = InputManager.instance;
			if (input == null)
			{
				return false;
			}
			List<BindingInfo> bindings = new List<BindingInfo>();
			try
			{
				foreach (ProxyAction action in input.actions)
				{
					if (action == null)
					{
						continue;
					}
					foreach (ProxyBinding binding in action.bindings)
					{
						if (!binding.isKeyboard || string.IsNullOrEmpty(binding.path))
						{
							continue;
						}
						BindingInfo info = new BindingInfo
						{
							Path = binding.path.ToLowerInvariant(),
							IgnoreModifiers = binding.ignoreModifiers,
							Action = action.mapName + "/" + action.name
						};
						if (binding.modifiers != null)
						{
							foreach (ProxyModifier modifier in binding.modifiers)
							{
								string p = (modifier.m_Path ?? string.Empty).ToLowerInvariant();
								info.Ctrl |= p.Contains("ctrl") || p.Contains("control");
								info.Shift |= p.Contains("shift");
								info.Alt |= p.Contains("alt");
							}
						}
						bindings.Add(info);
					}
				}
			}
			catch (Exception ex)
			{
				// Actions may not be ready on the first frames; try again a few times, then use the first candidate.
				if (++_attempts < 120)
				{
					return false;
				}
				WarLog.Warn("WAR ROOM HOTKEY Fix61: key bindings unreadable (" + ex.Message + "); using " + Candidates[0].Label + ".");
				_chosen = 0;
				_resolved = true;
				return true;
			}
			if (bindings.Count == 0 && ++_attempts < 120)
			{
				return false;
			}
			_resolved = true;
			_chosen = PickFree(bindings);
			if (_chosen >= 0)
			{
				WarLog.Info("WAR ROOM HOTKEY Fix61: " + Candidates[_chosen].Label + " opens the War Room (" + bindings.Count + " keyboard bindings checked).");
			}
			else
			{
				WarLog.Warn("WAR ROOM HOTKEY Fix61: every candidate key is used by the game; no War Room hotkey.");
			}
			return true;
		}

		internal static int PickFree(List<BindingInfo> bindings)
		{
			for (int i = 0; i < Candidates.Length; i++)
			{
				Combo combo = Candidates[i];
				string path = combo.Path.ToLowerInvariant();
				bool clash = false;
				foreach (BindingInfo b in bindings)
				{
					if (b.Path != path)
					{
						continue;
					}
					if (b.IgnoreModifiers || (b.Ctrl == combo.Ctrl && b.Shift == combo.Shift && b.Alt == combo.Alt))
					{
						clash = true;
						break;
					}
				}
				if (!clash)
				{
					return i;
				}
			}
			return -1;
		}

		internal struct BindingInfo
		{
			public string Path;
			public bool Ctrl;
			public bool Shift;
			public bool Alt;
			public bool IgnoreModifiers;
			public string Action;
		}
	}
}
