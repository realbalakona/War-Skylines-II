using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	public static class InterceptorGroundImpactUtility
	{
		public static bool TryExplodeOnTerrain(EntityManager em, ref float3 position, float3 previousPosition, int missileRuntimeId, int ownerRuntimeId, string weaponLabel, float scale)
		{
			if (!VisibleSurfaceResolver.TrySample(position, out var height, out var water))
			{
				return false;
			}
			float num = height + 0.38f;
			if (position.y > num)
			{
				return false;
			}
			position.y = num;
			WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.MissileImpact, new Vector3(position.x, position.y, position.z), 0.96f, 70f, 10500f);
			Entity entity = em.CreateEntity();
			em.AddComponent<WarImpactVisualRequest>(entity);
			em.SetComponentData(entity, new WarImpactVisualRequest
			{
				Position = position,
				Scale = scale,
				Kind = (water ? WarImpactVisualKind.Water : WarImpactVisualKind.MissileGround),
				VanillaFireRequested = 0
			});
			if (!water)
			{
				NativeImpactConsequenceBridge.Enqueue(position, NativeImpactKind.InterceptorStrike, Entity.Null, Entity.Null);
			}
			WarLog.Info("INTERCEPTOR " + (water ? "WATER" : "GROUND") + " IMPACT: weapon=" + weaponLabel + " missile #" + missileRuntimeId + " owner #" + ownerRuntimeId + " pos=(" + position.x.ToString("0.0") + "," + position.y.ToString("0.0") + "," + position.z.ToString("0.0") + ") surfaceMode=" + (water ? WaterSurfaceResolver.Mode : TerrainHeightResolver.Mode) + ".");
			return true;
		}
	}
}
