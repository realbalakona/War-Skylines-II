using System;
using System.IO;
using System.Numerics;
using System.Reflection;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using GroundInvasion;
using GroundInvasion.Unity;
using Newtonsoft.Json;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.GroundIntegration
{
	internal sealed class NativeGroundVehicleVisualBackend : IGroundVehicleVisualBackend, IDisposable
	{
		[Serializable]
		private sealed class Manifest
		{
			public int schema;

			public string name;

			public string units;

			public string forward;

			public string up;

			public UnityEngine.Vector3 turretPivot;

			public UnityEngine.Vector3 gunPivot;

			public UnityEngine.Vector3 muzzleOffset;

			public UnityEngine.Vector3 boundsMin;

			public UnityEngine.Vector3 boundsMax;
		}

		private readonly EntityManager entityManager;

		private static MethodInfo createEntityFromArchetypeMethod;

		private Entity proxy;

		private bool disposed;

		private bool paused;

		public UnityEngine.Transform Root { get; private set; }

		public UnityEngine.Transform TurretPivot { get; private set; }

		public UnityEngine.Transform GunPivot { get; private set; }

		public UnityEngine.Transform[] RecoilingParts { get; private set; }

		public UnityEngine.Vector3 TurretPivotOffset { get; private set; }

		public UnityEngine.Vector3 GunPivotOffset { get; private set; }

		public UnityEngine.Vector3 MuzzleOffset { get; private set; }

		public string ModelName { get; private set; }

		public UnityEngine.Vector3 BoundsMin { get; private set; }

		public UnityEngine.Vector3 BoundsMax { get; private set; }

		private NativeGroundVehicleVisualBackend(EntityManager entityManager, Entity proxy, Manifest manifest, UnityEngine.Transform parent)
		{
			this.entityManager = entityManager;
			this.proxy = proxy;
			ModelName = manifest.name;
			TurretPivotOffset = manifest.turretPivot;
			GunPivotOffset = manifest.gunPivot;
			MuzzleOffset = manifest.muzzleOffset;
			BoundsMin = manifest.boundsMin;
			BoundsMax = manifest.boundsMax;
			Root = NewTransform(manifest.name + "_NativeRig", parent, UnityEngine.Vector3.zero);
			TurretPivot = NewTransform("TurretYaw_NativeRig", Root, TurretPivotOffset);
			GunPivot = NewTransform("GunPitch_NativeRig", TurretPivot, GunPivotOffset);
			UnityEngine.Transform transform = NewTransform("BarrelRecoil_NativeRig", GunPivot, UnityEngine.Vector3.zero);
			RecoilingParts = new UnityEngine.Transform[1] { transform };
		}

		internal static IGroundVehicleVisualBackend TryCreate(World world, string directory, UnityEngine.Transform parent)
		{
			if (world == null || !world.IsCreated || string.IsNullOrEmpty(directory))
			{
				return null;
			}
			string name = new DirectoryInfo(directory).Name;
			string path = Path.Combine(directory, "model.json");
			if (!File.Exists(path))
			{
				return null;
			}
			string text = File.ReadAllText(path);
			if (text.Length > 2000000)
			{
				throw new InvalidDataException("Runtime model manifest is oversized.");
			}
			Manifest manifest;
			try
			{
				manifest = JsonConvert.DeserializeObject<Manifest>(text);
			}
			catch (JsonException innerException)
			{
				throw new InvalidDataException("Invalid native vehicle manifest.", innerException);
			}
			if (manifest == null || manifest.schema != 1 || manifest.units != "metres" || manifest.forward != "+Z" || manifest.up != "+Y")
			{
				throw new InvalidDataException("Unsupported native vehicle schema or coordinate convention.");
			}
			PrefabSystem orCreateSystemManaged = world.GetOrCreateSystemManaged<PrefabSystem>();
			EntityManager entityManager = world.EntityManager;
			Entity entity = ExternalStaticPrefabUtility.FindPrefabEntity(orCreateSystemManaged, entityManager, name);
			if (entity == Entity.Null || !entityManager.Exists(entity))
			{
				return null;
			}
			Entity entity2 = ExternalStaticPrefabUtility.CreateProxy(entityManager, entity, ref createEntityFromArchetypeMethod, out var mode);
			if (entity2 == Entity.Null || !entityManager.Exists(entity2))
			{
				return null;
			}
			try
			{
				NativeGroundVehicleVisualBackend result = new NativeGroundVehicleVisualBackend(entityManager, entity2, manifest, parent);
				WarLog.Info("GROUND NATIVE VISUAL READY: model=" + name + " proxy=" + Label(entity2) + " mode=" + mode + ".");
				return result;
			}
			catch
			{
				ExternalStaticPrefabUtility.DeleteProxy(entityManager, entity2);
				throw;
			}
		}

		public void ApplyPose(UnityEngine.Vector3 worldPosition, UnityEngine.Quaternion worldRotation, WeaponFrame frame, float signedSpeedMps, float dt, bool engineOn)
		{
			if (disposed)
			{
				throw new ObjectDisposedException("NativeGroundVehicleVisualBackend");
			}
			if (paused)
			{
				return;
			}
			Root.SetPositionAndRotation(worldPosition, worldRotation);
			if (frame != null)
			{
				TurretPivot.localRotation = Q(frame.TurretLocalRotation);
				GunPivot.localRotation = Q(frame.GunLocalRotation);
				RecoilingParts[0].localPosition = V(frame.BarrelLocalOffset);
			}
			if (!(proxy == Entity.Null) && entityManager.Exists(proxy))
			{
				Game.Objects.Transform componentData = new Game.Objects.Transform
				{
					m_Position = new float3(worldPosition.x, worldPosition.y, worldPosition.z),
					m_Rotation = new quaternion(worldRotation.x, worldRotation.y, worldRotation.z, worldRotation.w)
				};
				if (entityManager.HasComponent<Game.Objects.Transform>(proxy))
				{
					entityManager.SetComponentData(proxy, componentData);
				}
				else
				{
					entityManager.AddComponentData(proxy, componentData);
				}
				if (!entityManager.HasComponent<Updated>(proxy))
				{
					entityManager.AddComponent<Updated>(proxy);
				}
			}
		}

		public void UpdateMotion(float signedSpeedMps, float dt, bool engineOn)
		{
		}

		public void SetPaused(bool value)
		{
			paused = value;
		}

		public void Dispose()
		{
			if (!disposed)
			{
				disposed = true;
				ExternalStaticPrefabUtility.DeleteProxy(entityManager, proxy);
				proxy = Entity.Null;
				if (Root != null)
				{
					UnityEngine.Object.Destroy(Root.gameObject);
				}
			}
		}

		private static UnityEngine.Transform NewTransform(string name, UnityEngine.Transform parent, UnityEngine.Vector3 position)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = position;
			gameObject.transform.localRotation = UnityEngine.Quaternion.identity;
			gameObject.transform.localScale = UnityEngine.Vector3.one;
			return gameObject.transform;
		}

		private static UnityEngine.Vector3 V(System.Numerics.Vector3 value)
		{
			return new UnityEngine.Vector3(value.X, value.Y, value.Z);
		}

		private static UnityEngine.Quaternion Q(System.Numerics.Quaternion value)
		{
			return new UnityEngine.Quaternion(value.X, value.Y, value.Z, value.W);
		}

		private static string Label(Entity entity)
		{
			if (!(entity == Entity.Null))
			{
				return entity.Index + ":" + entity.Version;
			}
			return "null";
		}
	}
}
