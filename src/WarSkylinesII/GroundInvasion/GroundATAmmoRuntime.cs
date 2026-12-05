using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public static partial class GroundATAmmoRuntime
	{
		internal static class GroundATStrykerAmmo
		{
			public static GroundVehicle Register(GroundVehicle v, string model)
			{
				if (v == null || model != "M1134ATGM" || v.Team != GroundTeam.Defender || State(v) != null)
				{
					return v;
				}
				GroundWeaponRuntime.Register(v, model);
				GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
				groundWeaponState.Rack = new GroundMissileRack(2, 10, groundWeaponState.Profile.RackReload, groundWeaponState.Profile.MissileGap);
				States.Add(v, new GroundATAmmoState
				{
					Kind = 3,
					Capacity = 12
				});
				return v;
			}
		}

		public const int UnitResupplyCost = 600;

		public const float ResupplySeconds = 30f;

		private static readonly ConditionalWeakTable<GroundVehicle, GroundATAmmoState> States = new ConditionalWeakTable<GroundVehicle, GroundATAmmoState>();

		public static GroundATAmmoState State(GroundVehicle v)
		{
			if (v == null || !States.TryGetValue(v, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundVehicle Register(GroundVehicle v, string model)
		{
			GroundVehicle groundVehicle = GroundPlayerArmorAmmo.Register(v, model);
			if (groundVehicle != null)
			{
				return groundVehicle;
			}
			if (model == "M1134ATGM")
			{
				return GroundATStrykerAmmo.Register(v, model);
			}
			if (v == null || v.Team != GroundTeam.Defender || State(v) != null || (model != "StationaryTOW" && model != "M1167TOW"))
			{
				return v;
			}
			GroundWeaponRuntime.Register(v, model);
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			if (groundWeaponState == null)
			{
				return v;
			}
			int num = ((model == "StationaryTOW") ? 6 : 8);
			groundWeaponState.Rack = new GroundMissileRack(1, num - 1, groundWeaponState.Profile.RackReload, groundWeaponState.Profile.MissileGap);
			States.Add(v, new GroundATAmmoState
			{
				Kind = ((model == "StationaryTOW") ? 1 : 2),
				Capacity = num
			});
			return v;
		}

		public static bool Trigger(bool original, GroundVehicle v)
		{
			GroundATAmmoState groundATAmmoState = State(v);
			if (original)
			{
				if (groundATAmmoState != null)
				{
					return !groundATAmmoState.Supplying;
				}
				return true;
			}
			return false;
		}

		public static int Total(GroundVehicle v)
		{
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			if (groundWeaponState != null && groundWeaponState.Rack != null)
			{
				return groundWeaponState.Rack.Ready + Math.Max(0, groundWeaponState.Rack.Reserve);
			}
			return 0;
		}

		public static bool Tick(GroundVehicle v, float dt, bool paused, bool autoResupply, float reloadRate, Func<int, bool> purchase)
		{
			GroundATAmmoState groundATAmmoState = State(v);
			if (((groundATAmmoState == null || v.Health <= 0f) | paused) || dt == 0f)
			{
				return false;
			}
			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f || float.IsNaN(reloadRate) || float.IsInfinity(reloadRate) || reloadRate < 0f)
			{
				throw new ArgumentOutOfRangeException();
			}
			if (groundATAmmoState.Supplying)
			{
				groundATAmmoState.SupplyRemaining = Math.Max(0f, groundATAmmoState.SupplyRemaining - dt * reloadRate);
				if (groundATAmmoState.SupplyRemaining > 0f)
				{
					return false;
				}
				GroundMissileRack rack = GroundWeaponRuntime.State(v).Rack;
				int missiles = Math.Min(groundATAmmoState.Pending, Math.Max(0, groundATAmmoState.Capacity - Total(v)));
				rack.Resupply(missiles);
				groundATAmmoState.Pending = 0;
				groundATAmmoState.Paid = false;
				groundATAmmoState.Manual = false;
				groundATAmmoState.NextCheck = 5f;
				return true;
			}
			groundATAmmoState.NextCheck = Math.Max(0f, groundATAmmoState.NextCheck - dt);
			if (groundATAmmoState.NextCheck > 0f)
			{
				return false;
			}
			int num = Total(v);
			int num2 = groundATAmmoState.Capacity - num;
			if (num2 <= 0)
			{
				groundATAmmoState.Manual = false;
				return false;
			}
			if (!groundATAmmoState.Manual && (!autoResupply || num > Math.Max(1, groundATAmmoState.Capacity / 5)))
			{
				return false;
			}
			groundATAmmoState.NextCheck = 5f;
			if (purchase == null || !purchase(num2))
			{
				return false;
			}
			groundATAmmoState.Manual = false;
			groundATAmmoState.Pending = num2;
			groundATAmmoState.Paid = true;
			groundATAmmoState.SupplyRemaining = 30f;
			return false;
		}

		public static GroundATAmmoSnapshot Snapshot(GroundVehicle v)
		{
			GroundATAmmoState groundATAmmoState = State(v);
			GroundMissileRack rack = GroundWeaponRuntime.State(v).Rack;
			Vector3 hullPosition = v.Mount.HullPosition;
			return new GroundATAmmoSnapshot
			{
				Kind = groundATAmmoState.Kind,
				X = hullPosition.X,
				Y = hullPosition.Y,
				Z = hullPosition.Z,
				Ready = rack.Ready,
				Reserve = Math.Max(0, rack.Reserve),
				RackReload = rack.ReloadRemaining,
				Gap = rack.GapRemaining,
				Pending = groundATAmmoState.Pending,
				SupplyRemaining = groundATAmmoState.SupplyRemaining,
				Paid = groundATAmmoState.Paid
			};
		}

		public static bool Restore(GroundVehicle v, GroundATAmmoSnapshot snapshot)
		{
			GroundATAmmoState groundATAmmoState = State(v);
			if (groundATAmmoState == null || !snapshot.Valid || snapshot.Kind != groundATAmmoState.Kind || snapshot.Ready + snapshot.Reserve > groundATAmmoState.Capacity || snapshot.Pending > groundATAmmoState.Capacity)
			{
				return false;
			}
			GroundMissileRack.GroundATAmmoRackBridge.Restore(GroundWeaponRuntime.State(v).Rack, snapshot);
			groundATAmmoState.Pending = (snapshot.Paid ? snapshot.Pending : 0);
			groundATAmmoState.Paid = snapshot.Paid && groundATAmmoState.Pending > 0;
			groundATAmmoState.SupplyRemaining = (groundATAmmoState.Paid ? Math.Max(0.001f, snapshot.SupplyRemaining) : 0f);
			groundATAmmoState.NextCheck = 0f;
			return true;
		}

		public static string Status(GroundVehicle v)
		{
			GroundATAmmoState groundATAmmoState = State(v);
			if (groundATAmmoState == null)
			{
				return "";
			}
			if (groundATAmmoState.Supplying)
			{
				return "Resupplying " + groundATAmmoState.SupplyRemaining.ToString("0") + "s; ammo " + Total(v) + "/" + groundATAmmoState.Capacity;
			}
			return ((Total(v) == 0) ? "Out of ammo" : ("Ammo " + Total(v) + "/" + groundATAmmoState.Capacity)) + " (Resupply All to refill)";
		}
	}
}
