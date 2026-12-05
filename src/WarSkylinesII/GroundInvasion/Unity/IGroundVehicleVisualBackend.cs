using System;
using UnityEngine;

namespace GroundInvasion.Unity
{
	public interface IGroundVehicleVisualBackend : IDisposable
	{
		Transform Root { get; }

		Transform TurretPivot { get; }

		Transform GunPivot { get; }

		Transform[] RecoilingParts { get; }

		Vector3 TurretPivotOffset { get; }

		Vector3 GunPivotOffset { get; }

		Vector3 MuzzleOffset { get; }

		string ModelName { get; }

		Vector3 BoundsMin { get; }

		Vector3 BoundsMax { get; }

		void ApplyPose(Vector3 worldPosition, Quaternion worldRotation, WeaponFrame frame, float signedSpeedMps, float dt, bool engineOn);

		void UpdateMotion(float signedSpeedMps, float dt, bool engineOn);

		void SetPaused(bool value);
	}
}
