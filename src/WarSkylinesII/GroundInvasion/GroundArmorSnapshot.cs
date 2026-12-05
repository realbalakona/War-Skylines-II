using System;
using System.Numerics;

namespace GroundInvasion
{
	public struct GroundArmorSnapshot
	{
		public int Kind;

		public int Hits;

		public int RackMask;

		public float X;

		public float Y;

		public float Z;

		public float RunningGear;

		public float Engine;

		public float Fuel;

		public float Ammunition;

		public float FireRemaining;

		public float FireAge;

		public bool FuelIgnited;

		public bool AmmoIgnited;

		public bool Valid
		{
			get
			{
				if (Kind >= 1 && Kind <= 6 && Hits >= 0 && RackMask >= 0 && RackMask <= ((Kind != 3) ? 1 : 3) && F(X, -100000f, 100000f) && F(Y, -100000f, 100000f) && F(Z, -100000f, 100000f) && F(RunningGear, 0f, 100f) && F(Engine, 0f, 100f) && F(Fuel, 0f, 100f) && F(Ammunition, 0f, 100f) && F(FireRemaining, 0f, 120f) && F(FireAge, 0f, 1200f))
				{
					if (FuelIgnited || AmmoIgnited)
					{
						return FireRemaining >= 0f;
					}
					return true;
				}
				return false;
			}
		}

		private static bool F(float x, float lo, float hi)
		{
			if (!float.IsNaN(x) && !float.IsInfinity(x) && x >= lo)
			{
				return x <= hi;
			}
			return false;
		}

		public static GroundArmorSnapshot Capture(GroundVehicle v)
		{
			GroundArmorState groundArmorState = GroundArmorRuntime.State(v);
			Vector3 hullPosition = v.Mount.HullPosition;
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			return new GroundArmorSnapshot
			{
				Kind = GroundATModelRules.Kind(groundArmorState.Profile.Model),
				Hits = groundArmorState.Hits,
				RackMask = GroundMissileRack.GroundATRackStateBridge.Mask(groundWeaponState?.Rack),
				X = hullPosition.X,
				Y = hullPosition.Y,
				Z = hullPosition.Z,
				RunningGear = groundArmorState.RunningGear,
				Engine = groundArmorState.Engine,
				Fuel = groundArmorState.Fuel,
				Ammunition = groundArmorState.Ammunition,
				FireRemaining = groundArmorState.FireRemaining,
				FireAge = groundArmorState.FireAge,
				FuelIgnited = groundArmorState.FuelIgnited,
				AmmoIgnited = groundArmorState.AmmoIgnited
			};
		}

		public bool Restore(GroundVehicle v)
		{
			GroundArmorState groundArmorState = GroundArmorRuntime.State(v);
			if (!Valid || groundArmorState == null || Kind != GroundATModelRules.Kind(groundArmorState.Profile.Model))
			{
				return false;
			}
			Vector3 hullPosition = v.Mount.HullPosition;
			if (Math.Abs(hullPosition.X - X) > 0.025f || Math.Abs(hullPosition.Y - Y) > 0.025f || Math.Abs(hullPosition.Z - Z) > 0.025f)
			{
				return false;
			}
			groundArmorState.Hits = Hits;
			groundArmorState.RunningGear = RunningGear;
			groundArmorState.Engine = Engine;
			groundArmorState.Fuel = Fuel;
			groundArmorState.Ammunition = Ammunition;
			groundArmorState.FireRemaining = FireRemaining;
			groundArmorState.FireAge = FireAge;
			groundArmorState.FuelIgnited = FuelIgnited;
			groundArmorState.AmmoIgnited = AmmoIgnited;
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			if (groundWeaponState != null)
			{
				GroundMissileRack.GroundATRackStateBridge.RestoreMask(groundWeaponState.Rack, RackMask);
			}
			return true;
		}
	}
}
