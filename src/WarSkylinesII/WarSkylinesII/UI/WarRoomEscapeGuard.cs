using System;
using System.Collections.Generic;
using Game.Input;
using UnityEngine.InputSystem;


namespace WarSkylinesII.UI
{
	// Fix60: while the War Room is open, Esc closes it (or leaves the World Map) instead of
	// opening the game's pause menu. Every vanilla "Pause Menu" action is blocked with an
	// action barrier for as long as the War Room is open; the press itself is read from the
	// keyboard and handed to the frontend as a counter (WarSkylinesII.WarRoomEscape).
	internal sealed class WarRoomEscapeGuard
	{
		internal const string BlockedActionName = "Pause Menu";

		private readonly List<InputBarrier> _barriers = new List<InputBarrier>();

		private bool _barriersCreated;

		private bool _blocked;

		public int EscapeCount { get; private set; }

		public bool Blocked => _blocked;

		// Call once per frame. Returns true when the frontend counter changed.
		public bool Update(bool warRoomOpen)
		{
			SetBlocked(warRoomOpen);
			if (!warRoomOpen)
			{
				return false;
			}
			InputManager input = InputManager.instance;
			if (input != null && input.hasInputFieldFocus)
			{
				return false;
			}
			Keyboard keyboard = Keyboard.current;
			if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
			{
				return false;
			}
			EscapeCount++;
			return true;
		}

		public void Release()
		{
			SetBlocked(false);
		}

		private void SetBlocked(bool value)
		{
			if (_blocked == value)
			{
				return;
			}
			if (value)
			{
				EnsureBarriers();
			}
			for (int i = 0; i < _barriers.Count; i++)
			{
				try
				{
					_barriers[i].blocked = value;
				}
				catch (Exception ex)
				{
					WarLog.Warn("WAR ROOM ESC GUARD Fix60: could not " + (value ? "block" : "unblock") + " barrier " + i + ": " + ex.Message);
				}
			}
			_blocked = value;
		}

		private void EnsureBarriers()
		{
			if (_barriersCreated)
			{
				return;
			}
			InputManager input = InputManager.instance;
			if (input == null)
			{
				return;
			}
			_barriersCreated = true;
			try
			{
				foreach (ProxyAction action in input.actions)
				{
					if (action == null || !string.Equals(action.name, BlockedActionName, StringComparison.Ordinal))
					{
						continue;
					}
					_barriers.Add(input.CreateActionBarrier(action.mapName, action.name, "WarSkylinesII.WarRoomEscape"));
					WarLog.Info("WAR ROOM ESC GUARD Fix60: barrier on " + action.mapName + "/" + action.name + ".");
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("WAR ROOM ESC GUARD Fix60: barrier setup failed: " + ex.Message);
			}
			if (_barriers.Count == 0)
			{
				WarLog.Warn("WAR ROOM ESC GUARD Fix60: no \"" + BlockedActionName + "\" action found; Esc will still open the pause menu.");
			}
		}
	}
}
