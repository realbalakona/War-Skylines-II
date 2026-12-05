using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Colossal.Mathematics;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using GroundInvasion;
using GroundInvasion.Unity;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.Navigation;
using WarSkylinesII.Stats;
using WarSkylinesII.Targeting;
using WarSkylinesII.UI;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.GroundIntegration
{
	[CompilerGenerated]
	public sealed partial class GroundInvasionSystem : SystemBase, IGroundPresentation
	{
		private sealed class PendingImpact
		{
			internal ImpactEvent Impact;

			internal bool Heavy;

			internal bool Invader;
		}

		internal static partial class GroundTargetNativeDriver
		{
			internal sealed class CarRecord
			{
				internal Entity Entity;

				internal int Id;

				internal OrientedBox Box;

				internal System.Numerics.Vector3 Velocity;

				internal double LastSeen;

				internal float Distance;

				internal bool GeometryCached;

				internal bool GeometryValid;

				internal uint GeometryVersion;
			}

			internal sealed class Session
			{
				internal EntityManager Em;

				internal readonly GroundTargetPolicy Policy = new GroundTargetPolicy();

				internal readonly Dictionary<Entity, CarRecord> CarIds = new Dictionary<Entity, CarRecord>();

				internal readonly Dictionary<int, CarRecord> CarsById = new Dictionary<int, CarRecord>();

				internal readonly List<CarRecord> Cars = new List<CarRecord>();

				internal readonly SimpleCollisionWorld CarCollision = new SimpleCollisionWorld
				{
					GroundHeight = null
				};

				internal readonly Dictionary<Entity, bool> HitDefenses = new Dictionary<Entity, bool>();

				internal int Cursor;

				internal int NextCarId = 1000000000;

				internal double NextScan;

				internal int CandidateBudget;

				internal CarRecord CandidateWorst;
			}

			internal static class GroundWeaponNativeDriver
			{
				private sealed class Resolver
				{
					internal GroundInvasionSystem Owner;

					internal TargetKinematics Resolve(int id)
					{
						GroundInvasionSystem groundInvasionSystem = Owner;
						if (groundInvasionSystem.environment == null)
						{
							return null;
						}
						if (groundInvasionSystem.environment.TryGetSite(id, out var site))
						{
							if (!Targetable(groundInvasionSystem.EntityManager, site))
							{
								return null;
							}
							return new TargetKinematics
							{
								EntityId = id,
								Position = site.Position
							};
						}
						Session session = Get(groundInvasionSystem.environment, groundInvasionSystem.EntityManager);
						if (!session.CarsById.TryGetValue(id, out var value) || !UpdateCar(session, value))
						{
							return null;
						}
						return new TargetKinematics
						{
							EntityId = id,
							Position = value.Box.Center,
							Velocity = value.Velocity
						};
					}
				}

				public static GroundVehicle Register(GroundVehicle v, GroundInvasionSystem self)
				{
					if (self.visuals.TryGetValue(v.Id, out var value))
					{
						GroundWeaponRuntime.Register(v, value.ModelName);
					}
					if (self.combat != null && GroundWeaponRuntime.Session(self.combat).ResolveNativeTarget == null)
					{
						GroundWeaponSession groundWeaponSession = GroundWeaponRuntime.Session(self.combat);
						GroundInvasionSystem Owner = self;
						groundWeaponSession.ResolveNativeTarget = (int id) =>
						{
							GroundInvasionSystem groundInvasionSystem = Owner;
							if (groundInvasionSystem.environment == null)
							{
								return (TargetKinematics)null;
							}
							if (groundInvasionSystem.environment.TryGetSite(id, out var site))
							{
								if (!Targetable(groundInvasionSystem.EntityManager, site))
								{
									return (TargetKinematics)null;
								}
								return new TargetKinematics
								{
									EntityId = id,
									Position = site.Position
								};
							}
							Session session = Get(groundInvasionSystem.environment, groundInvasionSystem.EntityManager);
							CarRecord value2;
							return (!session.CarsById.TryGetValue(id, out value2) || !UpdateCar(session, value2)) ? null : new TargetKinematics
							{
								EntityId = id,
								Position = value2.Box.Center,
								Velocity = value2.Velocity
							};
						};
					}
					if (self.presenter != null && !string.IsNullOrEmpty(self.assetRoot))
					{
						UnityGroundPresenter.GroundWeaponPresentation.AudioDirectory = Path.GetFullPath(Path.Combine(self.assetRoot, "..", "Audio", "Ground"));
					}
					return v;
				}

				public static void UpdateTargets(GroundInvasionSystem self)
				{
					if (self.environment == null || self.combat == null || self.waves == null)
					{
						return;
					}
					Session session = Get(self.environment, self.EntityManager);
					foreach (GroundUnitMotion unit in self.waves.Units)
					{
						GroundVehicle vehicle = unit.Vehicle;
						GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(vehicle);
						if (groundWeaponState == null)
						{
							continue;
						}
						groundWeaponState.MachineGunTarget = null;
						groundWeaponState.TargetClass = GroundTargetClass.CivilianBuilding;
						if (vehicle.Target == null || vehicle.Health <= 0f || unit.Outcome != GroundUnitOutcome.Moving)
						{
							continue;
						}
						if (self.environment.TryGetSite(vehicle.Target.EntityId, out var site))
						{
							groundWeaponState.TargetClass = Classify(session.Em, site.Entity);
						}
						else if (self.combat.FindVehicle(vehicle.Target.EntityId) != null)
						{
							groundWeaponState.TargetClass = GroundTargetClass.OtherDefense;
						}
						else if (session.CarsById.ContainsKey(vehicle.Target.EntityId))
						{
							groundWeaponState.TargetClass = GroundTargetClass.Car;
						}
						if (!WarRuntimeSettings.CityDamageEnabled || groundWeaponState.MG == null || vehicle.Frame == null)
						{
							continue;
						}
						System.Numerics.Vector3 vector = vehicle.Mount.HullPosition + System.Numerics.Vector3.Transform(vehicle.Mount.TurretPivotOffset + vehicle.Mount.GunPivotOffset, vehicle.Mount.HullRotation);
						float num = groundWeaponState.Profile.MachineGun.Projectile.MaxRange;
						CarRecord carRecord = null;
						foreach (CarRecord item in session.Cars)
						{
							if (UpdateCar(session, item) && GroundWeaponRuntime.MachineGunInSector(vehicle.Frame.MuzzleWorldPosition, vehicle.Frame.MuzzleWorldForward, item.Box.Center))
							{
								float num2 = System.Numerics.Vector3.Distance(vector, item.Box.Center);
								if (num2 <= num && !Rejected(self, vehicle, item.Id) && Clear(self, vehicle, vector, item.Box.Center, item.Id))
								{
									num = num2;
									carRecord = item;
								}
							}
						}
						if (carRecord != null)
						{
							groundWeaponState.MachineGunTarget = new TargetKinematics
							{
								EntityId = carRecord.Id,
								Position = carRecord.Box.Center,
								Velocity = carRecord.Velocity
							};
						}
					}
				}

				public static NativeImpactKind Kind(ImpactEvent impact, NativeImpactKind original)
				{
					return (NativeImpactKind)GroundWeaponRuntime.NativeKind(impact, (int)original);
				}

				public static float Damage(NativeImpactKind kind, float original)
				{
					return GroundWeaponProfiles.NativeDamage((int)kind, original);
				}

				public static float Effect(int effect, NativeImpactKind kind, float original)
				{
					if ((int)kind < 11 || (int)kind > 16)
					{
						return original;
					}
					bool flag = kind == NativeImpactKind.GroundMachineGun;
					bool flag2 = kind == NativeImpactKind.GroundAutocannon || kind == NativeImpactKind.Ground25mm;
					switch (effect)
					{
					case 0:
						if (!flag)
						{
							return flag2 ? 4 : ((kind == NativeImpactKind.GroundGuidedMissile) ? 10 : 9);
						}
						return 2.5f;
					case 1:
						if (!flag)
						{
							if (!flag2)
							{
								return (kind == NativeImpactKind.GroundGuidedMissile) ? 4 : 3;
							}
							return 1.25f;
						}
						return 0.5f;
					case 2:
						if (!flag)
						{
							return flag2 ? 2 : ((kind == NativeImpactKind.GroundGuidedMissile) ? 7 : 6);
						}
						return 0.5f;
					case 3:
						if (!flag)
						{
							if (!flag2)
							{
								return (kind == NativeImpactKind.GroundGuidedMissile) ? 9 : 7;
							}
							return 2.5f;
						}
						return 0.4f;
					case 4:
						if (!flag)
						{
							if (!flag2)
							{
								return 0.8f;
							}
							return 0.3f;
						}
						return 0.1f;
					case 5:
						if (!flag)
						{
							if (!flag2)
							{
								return 0.3f;
							}
							return 0.08f;
						}
						return 0.015f;
					default:
						return original;
					}
				}
			}

			internal static class GroundApproachNativeDriver
			{
				private sealed class Context
				{
					internal GroundInvasionSystem Owner;

					internal GroundVehicle Vehicle;

					internal int Revision = int.MinValue;

					internal readonly List<System.Numerics.Vector3> Roads = new List<System.Numerics.Vector3>();

					internal readonly Dictionary<long, List<GroundWorldAdapter.Site>> Cells = new Dictionary<long, List<GroundWorldAdapter.Site>>();

					internal Func<System.Numerics.Vector3, GroundApproachTarget, bool> Clear;

					internal bool Visible(System.Numerics.Vector3 origin, GroundApproachTarget target)
					{
						if (GroundTargetNativeDriver.Clear(Owner, Vehicle, origin, target.Position, target.Id))
						{
							return Owner.combat.ClearLine(origin, target.Position, Vehicle.Id, target.Id);
						}
						return false;
					}

					internal void Refresh()
					{
						GroundWorldAdapter groundWorldAdapter = Owner.environment;
						if (Revision == groundWorldAdapter.Revision)
						{
							return;
						}
						Revision = groundWorldAdapter.Revision;
						Roads.Clear();
						Cells.Clear();
						int count = groundWorldAdapter.Roads.Count;
						int num = Math.Max(1, (count + 255) / 256);
						for (int i = 0; i < count; i += num)
						{
							Roads.Add(groundWorldAdapter.Roads.Point(i));
						}
						HashSet<int> hashSet = new HashSet<int>();
						for (int j = 0; j < 2; j++)
						{
							foreach (GroundWorldAdapter.Site item in (j == 0) ? groundWorldAdapter.Defenses : groundWorldAdapter.CitySites)
							{
								if (hashSet.Add(item.Id))
								{
									long key = Key((int)Math.Floor(item.Position.X / 128f), (int)Math.Floor(item.Position.Z / 128f));
									if (!Cells.TryGetValue(key, out var value))
									{
										value = new List<GroundWorldAdapter.Site>();
										Cells.Add(key, value);
									}
									value.Add(item);
								}
							}
						}
					}
				}

				private static readonly ConditionalWeakTable<GroundWorldAdapter, Context> Contexts = new ConditionalWeakTable<GroundWorldAdapter, Context>();

				private static long Key(int x, int z)
				{
					return ((long)x << 32) ^ (uint)z;
				}

				public static bool Rejected(bool original, GroundInvasionSystem self, GroundVehicle v, int id)
				{
					return GroundApproachRuntime.Rejected(original, self.waves, v, id, self.combat.SimulationTime);
				}

				public static void UpdateTargets(GroundInvasionSystem self)
				{
					if (self.environment == null || self.combat == null || self.waves == null || self.waves.State != InvasionWaveState.Active)
					{
						return;
					}
					if (!Contexts.TryGetValue(self.environment, out var value))
					{
						Context context = new Context();
						context.Owner = self;
						value = context;
						value.Clear = value.Visible;
						Contexts.Add(self.environment, value);
					}
					value.Refresh();
					Session session = Get(self.environment, self.EntityManager);
					foreach (GroundUnitMotion unit in self.waves.Units)
					{
						GroundVehicle vehicle = unit.Vehicle;
						if (unit.Outcome != GroundUnitOutcome.Moving || vehicle.Health <= 0f || vehicle.MobilityDisabled)
						{
							continue;
						}
						float firingRange = GroundWeaponRuntime.CompatibleRange(vehicle.Definition.Projectile, vehicle) * 0.85f;
						float num = GroundApproachRuntime.AwarenessRange(firingRange);
						List<GroundApproachTarget> list = new List<GroundApproachTarget>();
						System.Numerics.Vector3 hullPosition = vehicle.Mount.HullPosition;
						for (int i = (int)Math.Floor((hullPosition.X - num) / 128f); i <= (int)Math.Floor((hullPosition.X + num) / 128f); i++)
						{
							for (int j = (int)Math.Floor((hullPosition.Z - num) / 128f); j <= (int)Math.Floor((hullPosition.Z + num) / 128f); j++)
							{
								if (!value.Cells.TryGetValue(Key(i, j), out var value2))
								{
									continue;
								}
								foreach (GroundWorldAdapter.Site item in value2)
								{
									if (!(System.Numerics.Vector3.DistanceSquared(hullPosition, item.Position) > num * num) && Targetable(session.Em, item) && !GroundTargetNativeDriver.Rejected(self, vehicle, item.Id) && (session.Em.HasComponent<WarDefenseIdentity>(item.Entity) || (WarRuntimeSettings.CityDamageEnabled && PlayerBuilding(session.Em, item.Entity))))
									{
										list.Add(new GroundApproachTarget
										{
											Id = item.Id,
											Class = Classify(session.Em, item.Entity),
											Position = item.Position
										});
									}
								}
							}
						}
						foreach (GroundVehicle item2 in self.antiTanks)
						{
							System.Numerics.Vector3 vector = item2.Mount.HullPosition + System.Numerics.Vector3.UnitY;
							if (item2.Health > 0f && System.Numerics.Vector3.DistanceSquared(vehicle.Mount.HullPosition, vector) <= num * num && !GroundTargetNativeDriver.Rejected(self, vehicle, item2.Id))
							{
								list.Add(new GroundApproachTarget
								{
									Id = item2.Id,
									Class = GroundTargetClass.OtherDefense,
									Position = vector
								});
							}
						}
						GroundTargetClass currentClass = GroundTargetClass.Car;
						if (vehicle.Target != null)
						{
							if (self.environment.TryGetSite(vehicle.Target.EntityId, out var site))
							{
								currentClass = Classify(session.Em, site.Entity);
							}
							else if (self.combat.FindVehicle(vehicle.Target.EntityId) != null)
							{
								currentClass = GroundTargetClass.OtherDefense;
							}
						}
						value.Vehicle = vehicle;
						GroundApproachRuntime.Update(self.waves, unit, list, self.combat.SimulationTime, firingRange, currentClass, value.Clear, value.Roads);
					}
				}
			}

			private static readonly ConditionalWeakTable<GroundWorldAdapter, Session> Sessions = new ConditionalWeakTable<GroundWorldAdapter, Session>();

			private static Session Get(GroundWorldAdapter world, EntityManager em)
			{
				if (!Sessions.TryGetValue(world, out var value))
				{
					Session session = new Session();
					session.Em = em;
					value = session;
					Sessions.Add(world, value);
				}
				return value;
			}

			public static void Dispose(GroundWorldAdapter world)
			{
				Sessions.Remove(world);
			}

			private static System.Numerics.Vector3 N(float3 v)
			{
				return new System.Numerics.Vector3(v.x, v.y, v.z);
			}

			private static float3 U(System.Numerics.Vector3 v)
			{
				return new float3(v.X, v.Y, v.Z);
			}

			private static bool Live(EntityManager em, Entity entity)
			{
				if (entity != Entity.Null && em.Exists(entity) && !em.HasComponent<Deleted>(entity) && !em.HasComponent<Temp>(entity) && !em.HasComponent<Unspawned>(entity) && !em.HasComponent<Destroyed>(entity))
				{
					return !em.HasComponent<Placeholder>(entity);
				}
				return false;
			}

			public static bool Targetable(EntityManager em, GroundWorldAdapter.Site site)
			{
				if (site == null || !Live(em, site.Entity))
				{
					return false;
				}
				return StrategicDamageService.GetState(em, site.Entity) != StrategicDamageState.Destroyed;
			}

			internal static bool PlayerBuilding(EntityManager em, Entity e)
			{
				if (!Live(em, e) || em.HasComponent<Native>(e) || !em.HasComponent<Building>(e) || !em.HasComponent<PrefabRef>(e))
				{
					return false;
				}
				Entity prefab = em.GetComponentData<PrefabRef>(e).m_Prefab;
				if (em.Exists(prefab) && em.HasComponent<BuildingData>(prefab) && !em.HasComponent<PlaceholderBuildingData>(prefab))
				{
					if (!em.HasComponent<SpawnableBuildingData>(prefab) && !em.HasComponent<ServiceObjectData>(prefab))
					{
						return em.HasComponent<SignatureBuildingData>(prefab);
					}
					return true;
				}
				return false;
			}

			private static GroundTargetClass Classify(EntityManager em, Entity e)
			{
				if (em.HasComponent<WarDefenseIdentity>(e))
				{
					if (!DefenseRegistry.TryGet(em.GetComponentData<WarDefenseIdentity>(e).ProfileId.ToString(), out var profile) || profile == null)
					{
						return GroundTargetClass.OtherDefense;
					}
					return GroundTargetClass.AirDefense;
				}
				Entity entity = (em.HasComponent<PrefabRef>(e) ? em.GetComponentData<PrefabRef>(e).m_Prefab : Entity.Null);
				if (em.HasComponent<ElectricityProducer>(e) || em.HasComponent<Game.Buildings.Transformer>(e) || em.HasComponent<Game.Buildings.Battery>(e) || em.HasComponent<Game.Buildings.WaterPumpingStation>(e) || em.HasComponent<Game.Buildings.SewageOutlet>(e) || em.HasComponent<Game.Buildings.WaterTower>(e) || (entity != Entity.Null && em.Exists(entity) && (em.HasComponent<PowerPlantData>(entity) || em.HasComponent<Game.Prefabs.TransformerData>(entity) || em.HasComponent<BatteryData>(entity) || em.HasComponent<WaterPumpingStationData>(entity) || em.HasComponent<SewageOutletData>(entity) || em.HasComponent<WaterTowerData>(entity))))
				{
					return GroundTargetClass.PowerOrWater;
				}
				return GroundTargetClass.CivilianBuilding;
			}

			private static bool UpdateCar(Session s, CarRecord car)
			{
				EntityManager em = s.Em;
				if (!Live(em, car.Entity) || !em.HasComponent<Car>(car.Entity) || !em.HasComponent<Game.Objects.Transform>(car.Entity) || em.HasComponent<WarImpactVehicleCleanup>(car.Entity))
				{
					return false;
				}
				uint globalSystemVersion = em.GlobalSystemVersion;
				if (car.GeometryCached && car.GeometryVersion == globalSystemVersion)
				{
					return car.GeometryValid;
				}
				bool flag = RefreshCarGeometry(s, car);
				car.GeometryVersion = globalSystemVersion;
				car.GeometryValid = flag;
				car.GeometryCached = true;
				return flag;
			}

			private static void RefreshCars(Session s, GroundInvasionSystem self)
			{
				if (!GroundIncrementalNative.ShouldRefreshTraffic(self))
				{
					return;
				}
				double simulationTime = self.combat.SimulationTime;
				if (simulationTime < s.NextScan - 1.000001)
				{
					s.NextScan = simulationTime;
					foreach (CarRecord value3 in s.CarIds.Values)
					{
						value3.LastSeen = simulationTime - 6.0;
					}
				}
				if (simulationTime < s.NextScan)
				{
					return;
				}
				s.NextScan = simulationTime + 1.0;
				s.CandidateBudget = 16;
				s.CandidateWorst = null;
				EntityQuery entityQuery = s.Em.CreateEntityQuery(new EntityQueryDesc
				{
					All = new ComponentType[2]
					{
						ComponentType.ReadOnly<Car>(),
						ComponentType.ReadOnly<Game.Objects.Transform>()
					},
					None = new ComponentType[4]
					{
						ComponentType.ReadOnly<Deleted>(),
						ComponentType.ReadOnly<Temp>(),
						ComponentType.ReadOnly<Destroyed>(),
						ComponentType.ReadOnly<Unspawned>()
					}
				});
				try
				{
					using NativeArray<ArchetypeChunk> nativeArray = entityQuery.ToArchetypeChunkArray(Allocator.Temp);
					int num = 0;
					for (int i = 0; i < nativeArray.Length; i++)
					{
						num += nativeArray[i].Count;
					}
					if (num > 0)
					{
						int num2 = s.Cursor % num;
						if (num2 < 0)
						{
							num2 += num;
						}
						int num3 = Math.Min(num, 4096);
						int num4 = num3;
						int j = 0;
						int num5;
						for (num5 = num2; num5 >= nativeArray[j].Count; j++)
						{
							num5 -= nativeArray[j].Count;
						}
						EntityTypeHandle entityTypeHandle = s.Em.GetEntityTypeHandle();
						while (num3 > 0)
						{
							NativeArray<Entity> nativeArray2 = nativeArray[j].GetNativeArray(entityTypeHandle);
							int num6 = Math.Min(nativeArray2.Length - num5, num3);
							for (int k = 0; k < num6; k++)
							{
								ScanCar(s, self, nativeArray2[num5 + k], simulationTime);
							}
							num3 -= num6;
							num5 = 0;
							j++;
							if (j == nativeArray.Length)
							{
								j = 0;
							}
						}
						s.Cursor = (int)(((long)num2 + (long)num4) % num);
					}
					else
					{
						s.Cursor = 0;
					}
				}
				finally
				{
					entityQuery.Dispose();
				}
				List<Entity> list = new List<Entity>();
				s.Cars.Clear();
				foreach (KeyValuePair<Entity, CarRecord> item in s.CarIds)
				{
					CarRecord value = item.Value;
					if (!UpdateCar(s, value))
					{
						list.Add(item.Key);
						continue;
					}
					System.Numerics.Vector3 value2 = N(s.Em.GetComponentData<Game.Objects.Transform>(value.Entity).m_Position);
					float num7 = float.MaxValue;
					IReadOnlyList<GroundUnitMotion> units = self.waves.Units;
					for (int l = 0; l < units.Count; l++)
					{
						GroundUnitMotion groundUnitMotion = units[l];
						if (groundUnitMotion.Outcome == GroundUnitOutcome.Moving && groundUnitMotion.Vehicle.Health > 0f)
						{
							num7 = Math.Min(num7, System.Numerics.Vector3.DistanceSquared(value2, groundUnitMotion.Vehicle.Mount.HullPosition));
						}
					}
					value.Distance = num7;
					if (num7 <= 422500f)
					{
						value.LastSeen = simulationTime;
					}
					if (simulationTime - value.LastSeen > 5.0)
					{
						list.Add(item.Key);
						continue;
					}
					int m;
					for (m = 0; m < s.Cars.Count && s.Cars[m].Distance <= value.Distance; m++)
					{
					}
					if (m < 128)
					{
						s.Cars.Insert(m, value);
						if (s.Cars.Count > 128)
						{
							s.Cars.RemoveAt(128);
						}
					}
				}
				foreach (Entity item2 in list)
				{
					s.CarsById.Remove(s.CarIds[item2].Id);
					s.CarIds.Remove(item2);
				}
			}

			public static bool SweepCars(GroundWorldAdapter world, System.Numerics.Vector3 start, System.Numerics.Vector3 end, float radius, int ignored, ref HitResult hit, bool originalHit)
			{
				if (!Sessions.TryGetValue(world, out var value))
				{
					return originalHit;
				}
				value.CarCollision.Boxes.Clear();
				foreach (CarRecord item in value.Cars)
				{
					if (!(System.Numerics.Vector3.DistanceSquared(start, item.Box.Center) > 490000f) && UpdateCar(value, item))
					{
						value.CarCollision.Boxes.Add(item.Box);
					}
				}
				if (value.CarCollision.Sweep(start, end, radius, ignored, out var hit2) && (!originalHit || hit2.Fraction < hit.Fraction))
				{
					hit = hit2;
					return true;
				}
				return originalHit;
			}

			private static bool Rejected(GroundInvasionSystem self, GroundVehicle vehicle, int id)
			{
				if (!EngagementWatchdog.IsRejected(self.combat, vehicle.Id, id))
				{
					if (self.rejectedTargets.TryGetValue(vehicle.Id, out var value) && value.Item1 == id)
					{
						return GroundApproachNativeDriver.Rejected(value.Item2 > self.combat.SimulationTime, self, vehicle, id);
					}
					return GroundApproachNativeDriver.Rejected(original: false, self, vehicle, id);
				}
				return GroundApproachNativeDriver.Rejected(original: true, self, vehicle, id);
			}

			private static bool Clear(GroundInvasionSystem self, GroundVehicle vehicle, System.Numerics.Vector3 origin, System.Numerics.Vector3 point, int id)
			{
				HitResult hit2;
				if (!self.environment.Sweep(origin, point, 0.03f, vehicle.Id, out var hit) || hit.EntityId == id)
				{
					return !self.friendlyBlockers.Sweep(origin, point, 0.1f, vehicle.Id, out hit2);
				}
				return false;
			}

			public static void UpdateTargets(GroundInvasionSystem self)
			{
				Session session = Get(self.environment, self.EntityManager);
				RefreshCars(session, self);
				CountDestroyed(self, session);
				self.friendlyBlockers.Boxes.Clear();
				foreach (GroundUnitMotion unit in self.waves.Units)
				{
					if (unit.Outcome == GroundUnitOutcome.Moving)
					{
						self.friendlyBlockers.Boxes.Add(new OrientedBox
						{
							EntityId = unit.Vehicle.Id,
							Part = HitPart.Hull,
							Center = unit.Vehicle.Mount.HullPosition + new System.Numerics.Vector3(0f, 1.3f, 0f),
							HalfExtents = new System.Numerics.Vector3(1.9f, 1.2f, 4f),
							Rotation = unit.Vehicle.Mount.HullRotation
						});
					}
				}
				foreach (GroundUnitMotion unit2 in self.waves.Units)
				{
					if (unit2.Outcome != GroundUnitOutcome.Moving)
					{
						continue;
					}
					GroundVehicle vehicle = unit2.Vehicle;
					if (vehicle.Target != null && vehicle.Frame != null && (!vehicle.Frame.HasBallisticSolution || !vehicle.Frame.TargetWithinElevationLimits || !vehicle.Frame.TargetInRange))
					{
						self.rejectedTargets[vehicle.Id] = Tuple.Create(vehicle.Target.EntityId, self.combat.SimulationTime + 5.0);
					}
					List<GroundAttackTarget> list = new List<GroundAttackTarget>();
					HashSet<int> hashSet = new HashSet<int>();
					System.Numerics.Vector3 vector = vehicle.Mount.HullPosition + System.Numerics.Vector3.Transform(vehicle.Mount.TurretPivotOffset + vehicle.Mount.GunPivotOffset, vehicle.Mount.HullRotation);
					float num = GroundWeaponRuntime.CompatibleRange(vehicle.Definition.Projectile, vehicle) * 0.85f;
					for (int i = 0; i < 2; i++)
					{
						foreach (GroundWorldAdapter.Site item in (i == 0) ? self.environment.Defenses : self.environment.CitySites)
						{
							if (hashSet.Add(item.Id) && !(System.Numerics.Vector3.DistanceSquared(vector, item.Position) > num * num) && !Rejected(self, vehicle, item.Id) && Targetable(session.Em, item) && (session.Em.HasComponent<WarDefenseIdentity>(item.Entity) || (WarRuntimeSettings.CityDamageEnabled && PlayerBuilding(session.Em, item.Entity))))
							{
								list.Add(new GroundAttackTarget
								{
									Id = item.Id,
									Class = Classify(session.Em, item.Entity),
									Position = item.Position,
									Exists = true,
									Targetable = true,
									PlayerAsset = true,
									DamageAllowed = true,
									HasLineOfFire = Clear(self, vehicle, vector, item.Position, item.Id)
								});
							}
						}
					}
					foreach (GroundVehicle item2 in self.antiTanks)
					{
						System.Numerics.Vector3 vector2 = item2.Mount.HullPosition + System.Numerics.Vector3.UnitY;
						if (item2.Health > 0f && System.Numerics.Vector3.DistanceSquared(vector, vector2) <= num * num && !Rejected(self, vehicle, item2.Id))
						{
							list.Add(new GroundAttackTarget
							{
								Id = item2.Id,
								Class = GroundTargetClass.OtherDefense,
								Position = vector2,
								Exists = true,
								Targetable = true,
								PlayerAsset = true,
								DamageAllowed = true,
								HasLineOfFire = (self.combat.ClearLine(vector, vector2, vehicle.Id, item2.Id) && Clear(self, vehicle, vector, vector2, item2.Id))
							});
						}
					}
					if (WarRuntimeSettings.CityDamageEnabled)
					{
						foreach (CarRecord item3 in session.Cars)
						{
							if (UpdateCar(session, item3) && System.Numerics.Vector3.DistanceSquared(vector, item3.Box.Center) <= num * num && !Rejected(self, vehicle, item3.Id))
							{
								list.Add(new GroundAttackTarget
								{
									Id = item3.Id,
									Class = GroundTargetClass.Car,
									Position = item3.Box.Center,
									Velocity = item3.Velocity,
									Exists = true,
									Targetable = true,
									PlayerAsset = true,
									DamageAllowed = true,
									HasLineOfFire = Clear(self, vehicle, vector, item3.Box.Center, item3.Id)
								});
							}
						}
					}
					GroundAttackTarget groundAttackTarget = session.Policy.Select(vehicle, list, self.combat.SimulationTime);
					vehicle.Target = ((groundAttackTarget == null) ? null : new TargetKinematics
					{
						EntityId = groundAttackTarget.Id,
						Position = groundAttackTarget.Position,
						Velocity = groundAttackTarget.Velocity
					});
					vehicle.Trigger = groundAttackTarget != null;
					self.waves.SetHold(vehicle.Id, groundAttackTarget != null);
				}
			}

			private static void CountDestroyed(GroundInvasionSystem self, Session s)
			{
				List<Entity> list = new List<Entity>();
				foreach (KeyValuePair<Entity, bool> item in s.HitDefenses)
				{
					if (!item.Value && s.Em.Exists(item.Key) && StrategicDamageService.GetState(s.Em, item.Key) == StrategicDamageState.Destroyed)
					{
						list.Add(item.Key);
					}
				}
				foreach (Entity item2 in list)
				{
					s.HitDefenses[item2] = true;
					self.defensesLost++;
				}
			}

			public static void ProcessImpacts(GroundInvasionSystem self)
			{
				Session session = Get(self.environment, self.EntityManager);
				CountDestroyed(self, session);
				while (self.impacts.Count > 0)
				{
					PendingImpact pendingImpact = self.impacts.Dequeue();
					ImpactEvent impactEvent = pendingImpact.Impact;
					Entity entity = Entity.Null;
					if (pendingImpact.Invader)
					{
						CarRecord value;
						if (self.environment.TryGetSite(impactEvent.Hit.EntityId, out var site) && Targetable(session.Em, site))
						{
							bool flag = session.Em.HasComponent<WarDefenseIdentity>(site.Entity);
							if (flag || (WarRuntimeSettings.CityDamageEnabled && PlayerBuilding(session.Em, site.Entity)))
							{
								entity = site.Entity;
								if (flag && !session.HitDefenses.ContainsKey(entity))
								{
									session.HitDefenses.Add(entity, value: false);
								}
							}
						}
						else if (WarRuntimeSettings.CityDamageEnabled && session.CarsById.TryGetValue(impactEvent.Hit.EntityId, out value) && UpdateCar(session, value))
						{
							entity = value.Entity;
						}
					}
					if (entity != Entity.Null)
					{
						float3 position = U(impactEvent.Hit.Point);
						int original = (pendingImpact.Heavy ? 11 : 12);
						NativeImpactConsequenceBridge.Enqueue(position, GroundWeaponNativeDriver.Kind(impactEvent, (NativeImpactKind)original), Entity.Null, entity);
					}
					Entity entity2 = session.Em.CreateEntity(ComponentType.ReadWrite<WarImpactVisualRequest>());
					ref EntityManager reference = ref session.Em;
					WarImpactVisualRequest componentData = new WarImpactVisualRequest
					{
						Position = U(impactEvent.Hit.Point),
						Kind = WarImpactVisualKind.MissileGround
					};
					float original2 = 0.1f;
					componentData.Scale = GroundWeaponRuntime.ImpactScale(impactEvent, original2);
					componentData.VanillaFireRequested = 0;
					reference.SetComponentData(entity2, componentData);
				}
			}

			private static bool RefreshCarGeometry(Session s, CarRecord car)
			{
				EntityManager em = s.Em;
				if (!Live(em, car.Entity) || !em.HasComponent<Car>(car.Entity) || !em.HasComponent<Game.Objects.Transform>(car.Entity) || em.HasComponent<WarImpactVehicleCleanup>(car.Entity))
				{
					return false;
				}
				Game.Objects.Transform componentData = em.GetComponentData<Game.Objects.Transform>(car.Entity);
				if (!math.all(math.isfinite(componentData.m_Position)) || !math.all(math.isfinite(componentData.m_Rotation.value)))
				{
					return false;
				}
				System.Numerics.Vector3 halfExtents = new System.Numerics.Vector3(1f, 0.8f, 2.3f);
				System.Numerics.Vector3 value = new System.Numerics.Vector3(0f, 0.8f, 0f);
				if (em.HasComponent<PrefabRef>(car.Entity))
				{
					Entity prefab = em.GetComponentData<PrefabRef>(car.Entity).m_Prefab;
					if (em.Exists(prefab) && em.HasComponent<ObjectGeometryData>(prefab))
					{
						Bounds3 bounds = em.GetComponentData<ObjectGeometryData>(prefab).m_Bounds;
						if (math.all(math.isfinite(bounds.min)) && math.all(math.isfinite(bounds.max)) && math.all(bounds.max - bounds.min > 0.05f))
						{
							halfExtents = System.Numerics.Vector3.Min(N((bounds.max - bounds.min) * 0.5f), new System.Numerics.Vector3(8f, 6f, 18f));
							value = N((bounds.max + bounds.min) * 0.5f);
						}
					}
				}
				System.Numerics.Quaternion value2 = new System.Numerics.Quaternion(componentData.m_Rotation.value.x, componentData.m_Rotation.value.y, componentData.m_Rotation.value.z, componentData.m_Rotation.value.w);
				value2 = ((!(value2.LengthSquared() < 0.1f)) ? System.Numerics.Quaternion.Normalize(value2) : System.Numerics.Quaternion.Identity);
				car.Box = new OrientedBox
				{
					EntityId = car.Id,
					Part = HitPart.Obstacle,
					Center = N(componentData.m_Position) + System.Numerics.Vector3.Transform(value, value2),
					HalfExtents = halfExtents,
					Rotation = value2
				};
				car.Velocity = (em.HasComponent<Moving>(car.Entity) ? N(em.GetComponentData<Moving>(car.Entity).m_Velocity) : System.Numerics.Vector3.Zero);
				if (!math.all(math.isfinite(U(car.Velocity))))
				{
					car.Velocity = System.Numerics.Vector3.Zero;
				}
				return true;
			}

			public static void ScanCar(Session s, GroundInvasionSystem self, Entity entity, double simulationTime)
			{
				System.Numerics.Vector3 value = N(s.Em.GetComponentData<Game.Objects.Transform>(entity).m_Position);
				float num = float.MaxValue;
				IReadOnlyList<GroundUnitMotion> units = self.waves.Units;
				for (int i = 0; i < units.Count; i++)
				{
					GroundUnitMotion groundUnitMotion = units[i];
					if (groundUnitMotion.Outcome == GroundUnitOutcome.Moving && groundUnitMotion.Vehicle.Health > 0f)
					{
						num = Math.Min(num, System.Numerics.Vector3.DistanceSquared(value, groundUnitMotion.Vehicle.Mount.HullPosition));
					}
				}
				if (!(num <= 422500f))
				{
					return;
				}
				if (!s.CarIds.TryGetValue(entity, out var value2))
				{
					if (s.NextCarId == int.MaxValue)
					{
						return;
					}
					if (s.CarIds.Count >= 1024)
					{
						if (s.CandidateWorst == null)
						{
							if (s.CandidateBudget <= 0)
							{
								return;
							}
							s.CandidateBudget--;
							foreach (CarRecord value3 in s.CarIds.Values)
							{
								if (s.CandidateWorst == null || value3.Distance > s.CandidateWorst.Distance)
								{
									s.CandidateWorst = value3;
								}
							}
						}
						if (s.CandidateWorst == null || num >= s.CandidateWorst.Distance)
						{
							return;
						}
						s.CarIds.Remove(s.CandidateWorst.Entity);
						s.CarsById.Remove(s.CandidateWorst.Id);
						s.CandidateWorst = null;
					}
					CarRecord carRecord = new CarRecord();
					carRecord.Entity = entity;
					carRecord.Id = s.NextCarId++;
					value2 = carRecord;
					s.CarIds.Add(entity, value2);
					s.CarsById.Add(value2.Id, value2);
				}
				if (value2 == s.CandidateWorst)
				{
					s.CandidateWorst = null;
				}
				value2.LastSeen = simulationTime;
				value2.Distance = num;
			}
		}

		internal static class GroundAssignmentNativeDriver
		{
			private sealed class Context
			{
				internal int Revision = int.MinValue;

				internal readonly List<System.Numerics.Vector3> Roads = new List<System.Numerics.Vector3>();
			}

			private static readonly ConditionalWeakTable<GroundWorldAdapter, Context> Contexts = new ConditionalWeakTable<GroundWorldAdapter, Context>();

			public static void Begin(GroundInvasionSystem self)
			{
				if (self.environment == null || self.combat == null || self.waves == null)
				{
					return;
				}
				GroundAssignmentRuntime.Begin(self.waves, self.combat.SimulationTime);
				if (!Contexts.TryGetValue(self.environment, out var value))
				{
					value = new Context();
					Contexts.Add(self.environment, value);
				}
				if (value.Revision != self.environment.Revision)
				{
					value.Revision = self.environment.Revision;
					value.Roads.Clear();
					int count = self.environment.Roads.Count;
					int num = Math.Max(1, (count + 255) / 256);
					for (int i = 0; i < count; i += num)
					{
						value.Roads.Add(self.environment.Roads.Point(i));
					}
					GroundCorridorRuntime.SetRoads(self.waves, value.Roads);
				}
				GroundCorridorRuntime.Initial(self.waves, self.combat.SimulationTime);
			}
		}

		internal static class GroundRaidNativeDriver
		{
			private sealed class Context
			{
				internal readonly GroundGameClock Clock = new GroundGameClock();

				internal SimulationSystem Simulation;

				internal InvasionWaveResult SeenResult;
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Context> Contexts = new ConditionalWeakTable<GroundInvasionSystem, Context>();

			public static void BeforeTick(GroundInvasionSystem self)
			{
				if (self.waves == null || self.environment == null)
				{
					return;
				}
				if (!Contexts.TryGetValue(self, out var value))
				{
					Context context = new Context();
					context.Simulation = self.World.GetOrCreateSystemManaged<SimulationSystem>();
					value = context;
					Contexts.Add(self, value);
				}
				if (value.Simulation != null)
				{
					value.Clock.Sample(value.Simulation.frameIndex, 262144);
					GroundRaidBounds groundRaidBounds = GroundWorldAdapter.GroundRaidMapDriver.Bounds(self.environment);
					if (groundRaidBounds != null)
					{
						GroundRaidRuntime.Enable(self.waves, groundRaidBounds, value.Clock.Hours);
					}
				}
			}

			public static bool SkipTargets(GroundInvasionSystem self)
			{
				if (self.waves == null || !GroundRaidRuntime.Retreating(self.waves))
				{
					return false;
				}
				foreach (GroundUnitMotion unit in self.waves.Units)
				{
					unit.Vehicle.Target = null;
					unit.Vehicle.Trigger = false;
					unit.HoldPosition = false;
				}
				return true;
			}

			public static void AfterTick(GroundInvasionSystem self)
			{
				if (self.waves == null || !Contexts.TryGetValue(self, out var value))
				{
					return;
				}
				InvasionWaveResult lastResult = self.waves.LastResult;
				if (lastResult != null && value.SeenResult != lastResult)
				{
					value.SeenResult = lastResult;
					int num = GroundRaidRuntime.Exited(lastResult);
					if (num > 0)
					{
						self.lastResult = "Ground wave withdrew: " + num + " exited, " + lastResult.Destroyed + " destroyed.";
						self.message = self.lastResult;
					}
				}
			}
		}

		internal static class GroundSpawnNativeDriver
		{
			public static void Prepare(GroundInvasionSystem self)
			{
				if (self.waves != null && self.environment != null)
				{
					List<System.Numerics.Vector3> list = new List<System.Numerics.Vector3>();
					int count = self.environment.Roads.Count;
					int num = Math.Max(1, (count + 255) / 256);
					for (int i = 0; i < count; i += num)
					{
						list.Add(self.environment.Roads.Point(i));
					}
					GroundSpawnRuntime.Enable(self.waves, list);
				}
			}

			public static void Report(GroundInvasionSystem self)
			{
				if (self.waves != null)
				{
					GroundSpawnSession groundSpawnSession = GroundSpawnRuntime.Session(self.waves);
					if (groundSpawnSession != null && groundSpawnSession.Last != null && self.waves.State == InvasionWaveState.Active && !self.searching)
					{
						self.message = "Wave " + self.waveNumber + ": " + groundSpawnSession.Last.Summary;
						WarLog.Info("GROUND SPAWN: " + groundSpawnSession.Last.Summary);
					}
				}
			}
		}

		internal static class GroundWreckNativeDriver
		{
			private sealed class Wreck
			{
				internal GroundVehicleVisual Visual;

				internal UnityEngine.Vector3 Origin;

				internal float SmokeTimer;

				internal ExplosionSpriteVisuals.Effect Burst;

				internal readonly List<SmokeCircleVisuals.Puff> Puffs = new List<SmokeCircleVisuals.Puff>();

				internal void Dispose()
				{
					if (Burst != null)
					{
						ExplosionSpriteVisuals.Destroy(Burst);
					}
					foreach (SmokeCircleVisuals.Puff item in Puffs)
					{
						SmokeCircleVisuals.Destroy(item);
					}
					Puffs.Clear();
					Visual.Dispose();
				}
			}

			private sealed class Session
			{
				internal readonly GroundWreckPolicy Policy = new GroundWreckPolicy();

				internal readonly Dictionary<int, Wreck> Wrecks = new Dictionary<int, Wreck>();

				internal bool Resetting;

				internal void Remove(int id)
				{
					if (Wrecks.TryGetValue(id, out var value))
					{
						value.Dispose();
						Wrecks.Remove(id);
					}
				}
			}

			internal static class GroundReviewActivity
			{
				public static bool NeedsAdditionalWork(GroundInvasionSystem self)
				{
					if (GroundArmorSaveDriver.Burning(self))
					{
						return GroundTargetNativeDriver.GroundPlayerOrdersNative.NeedsWork(original: true, self);
					}
					if (Sessions.TryGetValue(self, out var value) && !value.Resetting && value.Wrecks.Count > 0)
					{
						return GroundTargetNativeDriver.GroundPlayerOrdersNative.NeedsWork(original: true, self);
					}
					bool autoResupply = DefenseLogisticsService.TryGetGlobal(self.EntityManager, out var _, out var logistics) && logistics.AutoResupplyEnabled != 0;
					bool original;
					foreach (GroundVehicle item in self.antiTanks)
					{
						if (!GroundActivityPolicy.NeedsUpdate(item, autoResupply))
						{
							continue;
						}
						original = true;
						goto IL_00c3;
					}
					return GroundTargetNativeDriver.GroundPlayerOrdersNative.NeedsWork(original: false, self);
					IL_00c3:
					return GroundTargetNativeDriver.GroundPlayerOrdersNative.NeedsWork(original, self);
				}
			}

			internal static class GroundArmorWreckDriver
			{
				public static void Adjust(GroundInvasionSystem self, int id)
				{
					GroundVehicle groundVehicle = ((self.combat == null) ? null : self.combat.FindVehicle(id));
					if (groundVehicle == null && self.waves != null)
					{
						foreach (GroundUnitMotion unit in self.waves.Units)
						{
							if (unit.Vehicle.Id == id)
							{
								groundVehicle = unit.Vehicle;
								break;
							}
						}
					}
					if (groundVehicle == null)
					{
						foreach (GroundVehicle item in self.antiTanks)
						{
							if (item.Id == id)
							{
								groundVehicle = item;
								break;
							}
						}
					}
					GroundArmorState groundArmorState = GroundArmorRuntime.State(groundVehicle);
					if (groundArmorState != null && !groundArmorState.Exploded && Get(self).Wrecks.TryGetValue(id, out var value) && value.Burst != null)
					{
						ExplosionSpriteVisuals.Destroy(value.Burst);
						value.Burst = null;
					}
				}
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Session> Sessions = new ConditionalWeakTable<GroundInvasionSystem, Session>();

			private static Session Get(GroundInvasionSystem self)
			{
				if (!Sessions.TryGetValue(self, out var value))
				{
					value = new Session();
					Sessions.Add(self, value);
				}
				return value;
			}

			public static void Retain(GroundInvasionSystem self, int id)
			{
				if (!self.visuals.TryGetValue(id, out var value) || value == null || value.Root == null)
				{
					GroundArmorWreckDriver.Adjust(self, id);
					return;
				}
				Session session = Get(self);
				if (session.Resetting)
				{
					GroundArmorWreckDriver.Adjust(self, id);
					return;
				}
				bool flag = false;
				if (self.waves != null)
				{
					foreach (GroundUnitMotion unit in self.waves.Units)
					{
						if (unit.Vehicle.Id == id && unit.Vehicle.Health <= 0f)
						{
							flag = true;
							break;
						}
					}
				}
				if (!flag)
				{
					foreach (GroundVehicle item in self.antiTanks)
					{
						if (item.Id == id && item.Health <= 0f)
						{
							flag = true;
							break;
						}
					}
				}
				if (!session.Policy.Add(id, flag, out var evicted))
				{
					GroundArmorWreckDriver.Adjust(self, id);
					return;
				}
				if (evicted > 0)
				{
					session.Remove(evicted);
				}
				Wreck wreck = new Wreck();
				wreck.Visual = value;
				wreck.Origin = value.Root.position + UnityEngine.Vector3.up * Mathf.Clamp(value.BoundsMax.y * 0.5f, 0.8f, 1.8f);
				Wreck wreck2 = wreck;
				session.Wrecks.Add(id, wreck2);
				self.visuals.Remove(id);
				try
				{
					value.UpdateMotion(0f, 0f, engineOn: false);
					value.SetPaused(value: true);
					ParticleSystem[] componentsInChildren = value.Root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
					for (int i = 0; i < componentsInChildren.Length; i++)
					{
						componentsInChildren[i].Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
					}
					Collider[] componentsInChildren2 = value.Root.GetComponentsInChildren<Collider>(includeInactive: true);
					for (int i = 0; i < componentsInChildren2.Length; i++)
					{
						componentsInChildren2[i].enabled = false;
					}
					Renderer[] componentsInChildren3 = value.Root.GetComponentsInChildren<Renderer>(includeInactive: true);
					foreach (Renderer renderer in componentsInChildren3)
					{
						MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
						renderer.GetPropertyBlock(materialPropertyBlock);
						Material sharedMaterial = renderer.sharedMaterial;
						if (sharedMaterial == null)
						{
							continue;
						}
						string[] array = new string[3] { "_BaseColor", "_Color", "_UnlitColor" };
						foreach (string name in array)
						{
							if (sharedMaterial.HasProperty(name))
							{
								materialPropertyBlock.SetColor(name, new UnityEngine.Color(0.2f, 0.16f, 0.12f, 1f));
							}
						}
						renderer.SetPropertyBlock(materialPropertyBlock);
					}
					wreck2.Burst = ExplosionSpriteVisuals.Create(wreck2.Origin, 5.5f, 0.85f, new UnityEngine.Color(1f, 0.85f, 0.65f, 1f), 1.4f, 0f, "missileimpact_1.png");
				}
				catch (Exception ex)
				{
					WarLog.Warn("GROUND WRECK EFFECT: " + ex.GetBaseException().Message);
				}
				GroundArmorWreckDriver.Adjust(self, id);
			}

			public static void Update(GroundInvasionSystem self, float dt)
			{
				if (!Sessions.TryGetValue(self, out var value) || value.Resetting)
				{
					return;
				}
				foreach (int item in value.Policy.Advance(dt, self.paused))
				{
					value.Remove(item);
				}
				if (self.paused || dt <= 0f)
				{
					return;
				}
				foreach (KeyValuePair<int, Wreck> item2 in value.Wrecks)
				{
					Wreck value2 = item2.Value;
					if (value2.Burst != null && !ExplosionSpriteVisuals.Update(value2.Burst, dt))
					{
						value2.Burst = null;
					}
					for (int num = value2.Puffs.Count - 1; num >= 0; num--)
					{
						if (!SmokeCircleVisuals.Update(value2.Puffs[num], dt))
						{
							value2.Puffs.RemoveAt(num);
						}
					}
					value2.SmokeTimer -= dt;
					if (value.Policy.EmitsSmoke(item2.Key) && value2.SmokeTimer <= 0f)
					{
						value2.SmokeTimer = 0.4f;
						SmokeCircleVisuals.Puff puff = SmokeCircleVisuals.Create(value2.Origin, 1.6f, 4f, new UnityEngine.Vector3(0.12f, 1.4f, 0.08f), new UnityEngine.Color(0.16f, 0.15f, 0.14f, 0.5f), 2f, 8f);
						if (puff != null)
						{
							value2.Puffs.Add(puff);
						}
					}
				}
			}

			public static void Reset(GroundInvasionSystem self)
			{
				Session session = Get(self);
				session.Resetting = true;
				foreach (Wreck value in session.Wrecks.Values)
				{
					value.Dispose();
				}
				session.Wrecks.Clear();
				session.Policy.Clear();
			}

			public static void ResetFinished(GroundInvasionSystem self)
			{
				Sessions.Remove(self);
			}
		}

		internal static class GroundATAmmoNativeDriver
		{
			private sealed class Context
			{
				internal GroundInvasionSystem Owner;

				internal Func<int, bool> Purchase;

				internal bool Buy(int missing)
				{
					long amount = WarRuntimeSettings.ApplyResupplyCost((long)missing * 600L);
					bool flag = WarEconomyService.TrySpendMilitaryFunds(Owner.EntityManager, amount, "resupply:ground-at", out var _);
					if (flag)
					{
						DefenseStatisticsLedger.RecordResupplySpend(amount);
					}
					return flag;
				}
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Context> Contexts = new ConditionalWeakTable<GroundInvasionSystem, Context>();

			public static GroundVehicle Register(GroundVehicle gun, GroundInvasionSystem self)
			{
				if (self.visuals.TryGetValue(gun.Id, out var value))
				{
					GroundATAmmoRuntime.Register(gun, value.ModelName);
				}
				return gun;
			}

			public static void BeforeTick(GroundInvasionSystem self, float dt)
			{
				if (self.paused || self.combat == null)
				{
					return;
				}
				if (!Contexts.TryGetValue(self, out var value))
				{
					Context context = new Context();
					context.Owner = self;
					value = context;
					value.Purchase = value.Buy;
					Contexts.Add(self, value);
				}
				bool flag = DefenseLogisticsService.TryGetGlobal(self.EntityManager, out var state, out var logistics);
				bool autoResupply = flag && logistics.AutoResupplyEnabled != 0;
				float num = WarRuntimeSettings.CommandReloadRate;
				if (float.IsNaN(num) || float.IsInfinity(num))
				{
					num = 1f;
				}
				num = Math.Max(0f, num);
				foreach (GroundVehicle item in self.antiTanks)
				{
					if (GroundATAmmoRuntime.Tick(item, dt, paused: false, autoResupply, num, flag ? value.Purchase : null) && DefenseLogisticsService.TryGetGlobal(self.EntityManager, out state, out logistics))
					{
						logistics.CompletedResupplies++;
						DefenseLogisticsService.TrySetGlobal(self.EntityManager, state, logistics);
						UiTelemetryRevision.MarkDefense();
					}
				}
			}

			public static void Save(GroundInvasionSystem self)
			{
				GroundArmorSaveDriver.Save(self);
				if (!self.CityReady || !self.defensesHydrated)
				{
					return;
				}
				WarGroundATAmmoSave componentData = default;
				foreach (GroundVehicle item in self.antiTanks)
				{
					if (item.Health > 0f && GroundATAmmoRuntime.State(item) != null && componentData.Count < 12)
					{
						componentData.Set(componentData.Count++, GroundATAmmoRuntime.Snapshot(item));
					}
				}
				if (self.EntityManager.HasComponent<WarGroundATAmmoSave>(self.sessionCity))
				{
					self.EntityManager.SetComponentData(self.sessionCity, componentData);
				}
				else
				{
					self.EntityManager.AddComponentData(self.sessionCity, componentData);
				}
			}

			public static void Restore(GroundInvasionSystem self, GroundVehicle gun)
			{
				if (gun == null || GroundATAmmoRuntime.State(gun) == null || !self.EntityManager.HasComponent<WarGroundATAmmoSave>(self.sessionCity))
				{
					return;
				}
				WarGroundATAmmoSave componentData = self.EntityManager.GetComponentData<WarGroundATAmmoSave>(self.sessionCity);
				System.Numerics.Vector3 hullPosition = gun.Mount.HullPosition;
				for (int i = 0; i < Math.Min(componentData.Count, 12); i++)
				{
					GroundATAmmoSnapshot snapshot = componentData.Get(i);
					if (snapshot.Kind == GroundATAmmoRuntime.State(gun).Kind && !(Math.Abs(snapshot.X - hullPosition.X) > 0.01f) && !(Math.Abs(snapshot.Y - hullPosition.Y) > 0.01f) && !(Math.Abs(snapshot.Z - hullPosition.Z) > 0.01f))
					{
						GroundATAmmoRuntime.Restore(gun, snapshot);
						break;
					}
				}
			}

			public static GroundVehicle Restored(GroundVehicle gun, GroundInvasionSystem self)
			{
				Restore(self, gun);
				return gun;
			}

			public static GroundStatus Status(GroundStatus status, GroundInvasionSystem self)
			{
				if (status.defenders == null)
				{
					return GroundArmorSaveDriver.Status(status, self);
				}
				GroundUnitStatus[] defenders = status.defenders;
				foreach (GroundUnitStatus groundUnitStatus in defenders)
				{
					foreach (GroundVehicle item in self.antiTanks)
					{
						if (groundUnitStatus.id == item.Id && item.Health > 0f && GroundATAmmoRuntime.State(item) != null)
						{
							groundUnitStatus.state = groundUnitStatus.state + " | " + GroundATAmmoRuntime.Status(item);
						}
					}
				}
				return GroundArmorSaveDriver.Status(status, self);
			}

			public static void RequestAll(WarDebugUISystem ui)
			{
				GroundInvasionSystem existingSystemManaged = ui.World.GetExistingSystemManaged<GroundInvasionSystem>();
				if (existingSystemManaged == null)
				{
					return;
				}
				foreach (GroundVehicle item in existingSystemManaged.antiTanks)
				{
					GroundATAmmoState groundATAmmoState = GroundATAmmoRuntime.State(item);
					if (groundATAmmoState != null && item.Health > 0f && !groundATAmmoState.Supplying)
					{
						groundATAmmoState.Manual = true;
						groundATAmmoState.NextCheck = 0f;
					}
				}
				existingSystemManaged.message = "AT resupply requested; military funds and the existing resupply cost setting apply.";
			}

			public static void Reset(GroundInvasionSystem self)
			{
				Contexts.Remove(self);
			}
		}

		internal static class GroundPersistenceNativeDriver
		{
			private sealed class Session
			{
				internal readonly GroundPersistGate Gate = new GroundPersistGate();

				internal double NextLog = 30.0;
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Session> Sessions = new ConditionalWeakTable<GroundInvasionSystem, Session>();

			private static Session Get(GroundInvasionSystem self)
			{
				if (!Sessions.TryGetValue(self, out var value))
				{
					value = new Session();
					Sessions.Add(self, value);
				}
				return value;
			}

			public static bool Skip(GroundInvasionSystem self)
			{
				if (!self.CityReady || !self.defensesHydrated || self.combat == null)
				{
					return true;
				}
				ulong hash = 14695981039346656037uL;
				ulong hash2 = 14695981039346656037uL;
				int num = 0;
				foreach (GroundVehicle item in self.antiTanks)
				{
					if (!(item.Health <= 0f))
					{
						num++;
						System.Numerics.Vector3 hullPosition = item.Mount.HullPosition;
						System.Numerics.Quaternion hullRotation = item.Mount.HullRotation;
						GroundPersistHash.Add(ref hash, item.Id);
						GroundPersistHash.Float(ref hash, hullPosition.X);
						GroundPersistHash.Float(ref hash, hullPosition.Y);
						GroundPersistHash.Float(ref hash, hullPosition.Z);
						GroundPersistHash.Float(ref hash, hullRotation.X);
						GroundPersistHash.Float(ref hash, hullRotation.Y);
						GroundPersistHash.Float(ref hash, hullRotation.Z);
						GroundPersistHash.Float(ref hash, hullRotation.W);
						GroundPersistHash.Float(ref hash, item.Health);
						GroundPersistHash.Add(ref hash, item.MobilityDisabled ? 1 : 0);
						GroundPersistHash.Float(ref hash2, item.Weapon.ReloadRemaining);
						GroundATAmmoState groundATAmmoState = GroundATAmmoRuntime.State(item);
						if (groundATAmmoState != null)
						{
							GroundMissileRack rack = GroundWeaponRuntime.State(item).Rack;
							GroundPersistHash.Add(ref hash, groundATAmmoState.Kind);
							GroundPersistHash.Add(ref hash, rack.Ready);
							GroundPersistHash.Add(ref hash, rack.Reserve);
							GroundPersistHash.Add(ref hash, groundATAmmoState.Pending);
							GroundPersistHash.Add(ref hash, groundATAmmoState.Paid ? 1 : 0);
							GroundPersistHash.Float(ref hash2, rack.ReloadRemaining);
							GroundPersistHash.Float(ref hash2, rack.GapRemaining);
							GroundPersistHash.Float(ref hash2, groundATAmmoState.SupplyRemaining);
						}
					}
				}
				GroundPersistHash.Add(ref hash, num);
				return !Get(self).Gate.ShouldWrite(hash, hash2, self.combat.SimulationTime, force: false);
			}

			public static void Committed(GroundInvasionSystem self)
			{
				Get(self).Gate.Commit();
			}

			private static string Timing(string label, GroundPerformanceSample p)
			{
				return label + "=" + p.Calls + " calls/" + p.Milliseconds.ToString("F2", CultureInfo.InvariantCulture) + "ms total/" + p.PeakMilliseconds.ToString("F2", CultureInfo.InvariantCulture) + "ms peak";
			}

			public static void Tick(GroundInvasionSystem self)
			{
				GroundArmoredModelDriver.Tick(self);
				GroundArmorFireVisuals.Update(self);
				GroundArmorSaveDriver.Tick(self);
				if (self.combat != null && self.waves != null)
				{
					Session session = Get(self);
					double simulationTime = self.combat.SimulationTime;
					if (!(simulationTime < session.NextLog) && (self.waves.State == InvasionWaveState.Active || self.antiTanks.Count != 0))
					{
						session.NextLog = simulationTime + 30.0;
						WarLog.Info("GROUND PERFORMANCE: " + Timing("routes", GroundPerformanceRuntime.Sample(0)) + "; " + Timing("combat sweeps", GroundPerformanceRuntime.Sample(1)) + "; " + Timing("model load submissions", GroundPerformanceRuntime.Sample(2)) + "; defense save writes=" + session.Gate.Writes + ", skipped=" + session.Gate.Skips + ". Host timings, not GPU/FPS measurements.");
					}
				}
			}

			public static void Reset(GroundInvasionSystem self)
			{
				Sessions.Remove(self);
				GroundPerformanceRuntime.Reset();
			}
		}

		internal static class GroundArmoredModelDriver
		{
			public static float Radius(float original, int kind)
			{
				if (kind != 3)
				{
					return GroundPlayerArmorCatalog.Radius(original, kind);
				}
				return GroundPlayerArmorCatalog.Radius(3.6f, kind);
			}

			public static GroundVehicle Register(GroundVehicle v, GroundInvasionSystem self)
			{
				if (!self.visuals.TryGetValue(v.Id, out var value))
				{
					return v;
				}
				GroundArmorRuntime.Register(v, value.ModelName);
				if (v.Team == GroundTeam.Defender)
				{
					float z;
					if (value.ModelName == "M1134ATGM")
					{
						z = 3.25f;
					}
					else
					{
						z = ((value.ModelName == "M1167TOW") ? 2.2f : 0.8f);
					}
					float x;
					if (value.ModelName == "M1134ATGM")
					{
						x = 1.34f;
					}
					else
					{
						x = ((value.ModelName == "M1167TOW") ? 1.04f : 0.6f);
					}
					float y;
					if (value.ModelName == "M1134ATGM")
					{
						y = 0.8f;
					}
					else
					{
						y = ((value.ModelName == "M1167TOW") ? 0.72f : 0.6f);
					}
					v.Hitboxes.Clear();
					v.Hitboxes.Add(new VehicleHitbox
					{
						Part = HitPart.Hull,
						LocalCenter = new System.Numerics.Vector3(0f, (value.ModelName == "M1134ATGM") ? 1.2f : 1.28f, 0f),
						HalfExtents = new System.Numerics.Vector3(x, y, z)
					});
				}
				if (GroundArmorRuntime.State(v).Profile.Wheeled)
				{
					JObject jObject = GroundOptimizationDriver.ReadModelMetadata(Path.Combine(self.assetRoot, value.ModelName, "model.json"));
					if (jObject["wheelHitboxes"] is JArray jArray)
					{
						foreach (JToken item in jArray)
						{
							v.Hitboxes.Add(new VehicleHitbox
							{
								Part = HitPart.Track,
								LocalCenter = Vector(item["center"]),
								HalfExtents = Vector(item["halfExtents"])
							});
						}
					}
					else
					{
						HashSet<string> hashSet = new HashSet<string>();
						foreach (JToken item2 in (JArray)jObject["meshes"])
						{
							if ((string?)item2["animation"] == "wheel" && hashSet.Add((string?)item2["name"]))
							{
								float num = (float)item2["radius"];
								if (num > 0.05f)
								{
									v.Hitboxes.Add(new VehicleHitbox
									{
										Part = HitPart.Track,
										LocalCenter = Vector(item2["pivot"]),
										HalfExtents = new System.Numerics.Vector3(0.2f, num, num)
									});
								}
							}
						}
					}
				}
				return v;
			}

			private static System.Numerics.Vector3 Vector(JToken v)
			{
				return new System.Numerics.Vector3((float)v["x"], (float)v["y"], (float)v["z"]);
			}

			public static void Request(GroundInvasionSystem self, int kind)
			{
				if (kind != 0 && !self.CanDeployDefense(kind, out var reason))
				{
					self.message = reason;
					return;
				}
				if (!self.CityReady)
				{
					self.message = "Waiting for city ground defenses.";
					return;
				}
				self.World.GetOrCreateSystemManaged<GroundDefensePlacementTool>().Begin(kind);
				self.message = ((kind == 0) ? "Select an anti-tank defense to remove. No refund." : "Choose clear, level ground. Rotate with R. Click to purchase and place.");
			}

			public static GroundDefenseRecord Record(GroundInvasionSystem self, GroundVehicle v)
			{
				System.Numerics.Vector3 hullPosition = v.Mount.HullPosition;
				// Fix55: the battalion number rides in the rotation's length (every build normalizes it on load).
				System.Numerics.Quaternion hullRotation = System.Numerics.Quaternion.Normalize(v.Mount.HullRotation) * GroundBattalionGroups.Scale(self, v.Id);
				return new GroundDefenseRecord
				{
					Kind = GroundATModelRules.Kind(self.visuals[v.Id].ModelName),
					Position = new float3(hullPosition.X, hullPosition.Y, hullPosition.Z),
					Rotation = new quaternion(hullRotation.X, hullRotation.Y, hullRotation.Z, hullRotation.W),
					Health = v.Health,
					Reload = v.Weapon.ReloadRemaining,
					MobilityDisabled = v.MobilityDisabled
				};
			}

			public static bool Valid(GroundDefenseRecord r)
			{
				if (GroundPlayerArmorCatalog.SavedKind(r.Kind) && math.all(math.isfinite(r.Position)) && math.all(math.isfinite(r.Rotation.value)) && math.lengthsq(r.Rotation.value) > 0.01f && math.isfinite(r.Health) && r.Health > 0f && r.Health <= 100f && math.isfinite(r.Reload))
				{
					return r.Reload >= 0f;
				}
				return false;
			}

			public static void Tick(GroundInvasionSystem self)
			{
				foreach (KeyValuePair<int, GroundVehicleVisual> item in self.visuals)
				{
					GroundVehicle groundVehicle = ((self.combat == null) ? null : self.combat.FindVehicle(item.Key));
					if (groundVehicle != null)
					{
						GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(groundVehicle);
						if (groundWeaponState != null && groundWeaponState.Rack != null)
						{
							GroundVehicleVisual.GroundATVisualDriver.Sync(item.Value, GroundMissileRack.GroundATRackStateBridge.Mask(groundWeaponState.Rack));
						}
					}
				}
			}

			public static void RegisterDefense()
			{
				DefenseRegistry.Register(new DefenseProfile
				{
					Id = "m1134_atgm",
					DisplayName = "M1134 Stryker ATGM",
					ClassName = "Twin TOW anti-tank vehicle",
					Tag = "GROUND_AT",
					Type = DefenseProfileType.Missile,
					Tier = 3,
					SourceModId = "WarSkylinesII",
					WeaponIds = new string[0],
					PurchaseCost = 145000L,
					AcquisitionCostHard = 435000L,
					AcquisitionPrerequisites = new string[1] { "m1167_tow" },
					Description = "Placed Stryker with two ready guided missiles and twelve carried rounds. Sequential guidance, rack reload and paid resupply. Prioritizes hostile tanks and APCs."
				});
			}
		}

		internal static class GroundArmorFireVisuals
		{
			private sealed class Fire
			{
				internal GameObject Root;

				internal ParticleSystem Flame;

				internal ParticleSystem Smoke;
			}

			private sealed class Session
			{
				internal readonly Dictionary<int, Fire> Fires = new Dictionary<int, Fire>();

				internal Material Material;

				internal Texture2D Texture;

				internal double LastTime = -1.0;
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Session> Sessions = new ConditionalWeakTable<GroundInvasionSystem, Session>();

			private static ParticleSystem Emitter(UnityEngine.Transform parent, Material material, bool flame)
			{
				GameObject gameObject = new GameObject(flame ? "Fuel fire" : "Fuel smoke");
				gameObject.hideFlags = HideFlags.DontSave;
				gameObject.transform.SetParent(parent, worldPositionStays: false);
				ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = particleSystem.main;
				main.loop = true;
				main.playOnAwake = false;
				main.maxParticles = 48;
				main.duration = 3f;
				main.startLifetime = (flame ? 0.55f : 2.2f);
				main.startSize = (flame ? 0.65f : 1.2f);
				main.startSpeed = (flame ? 1.3f : 1.6f);
				main.simulationSpace = ParticleSystemSimulationSpace.Local;
				main.startColor = (flame ? new UnityEngine.Color(1f, 0.32f, 0.025f, 0.8f) : new UnityEngine.Color(0.12f, 0.12f, 0.12f, 0.45f));
				ParticleSystem.ShapeModule shape = particleSystem.shape;
				shape.enabled = true;
				shape.shapeType = ParticleSystemShapeType.Cone;
				shape.radius = 0.2f;
				shape.angle = 12f;
				gameObject.transform.localRotation = UnityEngine.Quaternion.Euler(-90f, 0f, 0f);
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.enabled = true;
				emission.rateOverTime = (flame ? 18 : 9);
				ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
				sizeOverLifetime.enabled = true;
				sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, flame ? 0.7f : 0.5f, 1f, flame ? 0.1f : 2f));
				ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
				colorOverLifetime.enabled = true;
				Gradient gradient = new Gradient();
				gradient.SetKeys(new GradientColorKey[2]
				{
					new GradientColorKey(UnityEngine.Color.white, 0f),
					new GradientColorKey(flame ? new UnityEngine.Color(0.35f, 0.06f, 0f) : UnityEngine.Color.white, 1f)
				}, new GradientAlphaKey[3]
				{
					new GradientAlphaKey(0f, 0f),
					new GradientAlphaKey(1f, 0.15f),
					new GradientAlphaKey(0f, 1f)
				});
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
				// Fix62: the puff texture is a 16-frame strip; show one whole puff (frame 0) per particle instead of
				// squeezing all 16 frames into each quad. Fading still comes from the colour gradient above.
				ParticleSystem.TextureSheetAnimationModule textureSheetAnimation = particleSystem.textureSheetAnimation;
				textureSheetAnimation.enabled = true;
				textureSheetAnimation.numTilesX = GroundRuntimeMaterials.PuffFrames;
				textureSheetAnimation.numTilesY = 1;
				textureSheetAnimation.animation = ParticleSystemAnimationType.WholeSheet;
				textureSheetAnimation.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
				textureSheetAnimation.cycleCount = 1;
				ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem.rotationOverLifetime;
				main.startRotation = new ParticleSystem.MinMaxCurve(0f, (float)Math.PI * 2f);
				rotationOverLifetime.enabled = true;
				rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
				ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
				component.sharedMaterial = material;
				component.shadowCastingMode = ShadowCastingMode.Off;
				component.receiveShadows = false;
				component.renderMode = ParticleSystemRenderMode.Billboard;
				particleSystem.Pause(withChildren: true);
				return particleSystem;
			}

			public static void Update(GroundInvasionSystem self)
			{
				if (self.combat == null || self.paused)
				{
					return;
				}
				if (!Sessions.TryGetValue(self, out var value))
				{
					value = new Session();
					Sessions.Add(self, value);
				}
				double simulationTime = self.combat.SimulationTime;
				float num = ((value.LastTime < 0.0) ? 0f : ((float)Math.Max(0.0, Math.Min(1.0, simulationTime - value.LastTime))));
				value.LastTime = simulationTime;
				if (num == 0f)
				{
					return;
				}
				try
				{
					HashSet<int> hashSet = GroundOptimizationDriver.FireLive(self);
					foreach (KeyValuePair<int, GroundVehicleVisual> item in self.visuals)
					{
						GroundVehicle groundVehicle = self.combat.FindVehicle(item.Key);
						GroundArmorState groundArmorState = GroundArmorRuntime.State(groundVehicle);
						if (groundArmorState == null || !groundArmorState.Burning || groundVehicle.Health <= 0f || item.Value.Root == null)
						{
							continue;
						}
						hashSet.Add(groundVehicle.Id);
						if (!value.Fires.TryGetValue(groundVehicle.Id, out var value2))
						{
							if (value.Fires.Count >= 24)
							{
								continue;
							}
							if (value.Material == null)
							{
								value.Texture = GroundRuntimeMaterials.PuffTexture();
								value.Material = GroundRuntimeMaterials.Transparent(GroundRuntimeMaterials.EffectShader(), value.Texture, UnityEngine.Color.white, "Armor fire and smoke");
							}
							GameObject gameObject = new GameObject("WSII component fire " + groundVehicle.Id);
							gameObject.hideFlags = HideFlags.DontSave;
							gameObject.transform.SetParent(item.Value.Root, worldPositionStays: false);
							gameObject.transform.localPosition = new UnityEngine.Vector3(0f, 1.1f, -1f);
							Fire fire = new Fire();
							fire.Root = gameObject;
							fire.Flame = Emitter(gameObject.transform, value.Material, flame: true);
							fire.Smoke = Emitter(gameObject.transform, value.Material, flame: false);
							value2 = fire;
							value.Fires.Add(groundVehicle.Id, value2);
						}
						value2.Flame.Simulate(num, withChildren: false, restart: false, fixedTimeStep: false);
						value2.Smoke.Simulate(num, withChildren: false, restart: false, fixedTimeStep: false);
					}
					List<int> list = GroundOptimizationDriver.FireRemovals(self);
					foreach (KeyValuePair<int, Fire> item2 in value.Fires)
					{
						if (!hashSet.Contains(item2.Key))
						{
							if (item2.Value.Root != null)
							{
								UnityEngine.Object.Destroy(item2.Value.Root);
							}
							list.Add(item2.Key);
						}
					}
					foreach (int item3 in list)
					{
						value.Fires.Remove(item3);
					}
				}
				catch (Exception ex)
				{
					WarLog.Warn("ARMOR FIRE VISUAL: " + ex.GetBaseException().Message);
				}
			}

			public static void Reset(GroundInvasionSystem self)
			{
				if (!Sessions.TryGetValue(self, out var value))
				{
					return;
				}
				foreach (Fire value2 in value.Fires.Values)
				{
					if (value2.Root != null)
					{
						UnityEngine.Object.Destroy(value2.Root);
					}
				}
				if (value.Material != null)
				{
					UnityEngine.Object.Destroy(value.Material);
				}
				if (value.Texture != null)
				{
					UnityEngine.Object.Destroy(value.Texture);
				}
				Sessions.Remove(self);
			}
		}

		internal static class GroundArmorSaveDriver
		{
			private sealed class Context
			{
				internal double Next;

				internal double LastTime = -1.0;

				internal string Hash;
			}

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Context> Contexts = new ConditionalWeakTable<GroundInvasionSystem, Context>();

			public static void Save(GroundInvasionSystem self)
			{
				GroundOptimizationDriver.Save(self);
			}

			public static void Tick(GroundInvasionSystem self)
			{
				if (self.combat != null && !self.paused && self.CityReady)
				{
					if (!Contexts.TryGetValue(self, out var value))
					{
						value = new Context();
						Contexts.Add(self, value);
					}
					double simulationTime = self.combat.SimulationTime;
					if (simulationTime < value.LastTime)
					{
						value.Next = 0.0;
					}
					value.LastTime = simulationTime;
					if (!(simulationTime < value.Next))
					{
						value.Next = simulationTime + 1.0;
						Save(self);
					}
				}
			}

			public static void Restore(GroundInvasionSystem self, GroundDefenseRecord record)
			{
				if (!self.ArmorRestoreContextReady() || !self.EntityManager.HasComponent<WarGroundArmorSave>(self.sessionCity))
				{
					return;
				}
				WarGroundArmorSave componentData = self.EntityManager.GetComponentData<WarGroundArmorSave>(self.sessionCity);
				foreach (GroundVehicle item in self.antiTanks)
				{
					System.Numerics.Vector3 hullPosition = item.Mount.HullPosition;
					if (Math.Abs(hullPosition.X - record.Position.x) > 0.025f || Math.Abs(hullPosition.Y - record.Position.y) > 0.025f || Math.Abs(hullPosition.Z - record.Position.z) > 0.025f)
					{
						continue;
					}
					for (int i = 0; i < Math.Min(12, componentData.Count); i++)
					{
						if (componentData.Get(i).Restore(item))
						{
							return;
						}
					}
				}
			}

			public static void Reset(GroundInvasionSystem self)
			{
				Save(self);
				Contexts.Remove(self);
			}

			public static bool Burning(GroundInvasionSystem self)
			{
				foreach (GroundVehicle item in self.antiTanks)
				{
					GroundArmorState groundArmorState = GroundArmorRuntime.State(item);
					if (item.Health > 0f && groundArmorState != null && groundArmorState.Burning)
					{
						return true;
					}
				}
				return false;
			}

			public static GroundStatus Status(GroundStatus status, GroundInvasionSystem self)
			{
				int num = ((self.sessionCity != Entity.Null && self.EntityManager.Exists(self.sessionCity) && self.EntityManager.HasComponent<WarSavePreferences>(self.sessionCity)) ? self.EntityManager.GetComponentData<WarSavePreferences>(self.sessionCity).AcquisitionMask : 0);
				status.m1134Unlocked = (num & 0x8000000) != 0;
				status.canPlaceM1134 = GroundOptimizationDriver.CanDeployUi(self, 3, out status.m1134Reason);
				if (status.defenders != null)
				{
					GroundUnitStatus[] defenders = status.defenders;
					foreach (GroundUnitStatus groundUnitStatus in defenders)
					{
						foreach (GroundVehicle item in self.antiTanks)
						{
							if (groundUnitStatus.id != item.Id)
							{
								continue;
							}
							GroundArmorState groundArmorState = GroundArmorRuntime.State(item);
							if (groundArmorState != null)
							{
								if (groundArmorState.Burning)
								{
									groundUnitStatus.state = groundUnitStatus.state + "; " + (groundArmorState.AmmoIgnited ? "ammunition fire" : "fuel fire");
								}
								else if (GroundHullSystem.Brief(item).Length > 0)
								{
									groundUnitStatus.state = groundUnitStatus.state + "; " + GroundHullSystem.Brief(item);
								}
								else if (groundArmorState.Last != null)
								{
									groundUnitStatus.state = groundUnitStatus.state + "; " + groundArmorState.Last.Outcome;
								}
							}
						}
					}
				}
				return status;
			}
		}

		internal static class GroundOptimizationDriver
		{
			public sealed class Metadata
			{
				public long Length;

				public long Time;

				public JObject Json;
			}

			public sealed class Availability
			{
				public long Until;

				public bool Exists;
			}

			public sealed class Buffers
			{
				public readonly HashSet<int> Live = new HashSet<int>();

				public readonly List<int> Remove = new List<int>();
			}

			private static readonly Dictionary<string, Metadata> Models = new Dictionary<string, Metadata>(StringComparer.OrdinalIgnoreCase);

			private static readonly Dictionary<string, Availability> Files = new Dictionary<string, Availability>(StringComparer.OrdinalIgnoreCase);

			private static readonly ConditionalWeakTable<GroundInvasionSystem, Buffers> Scratch = new ConditionalWeakTable<GroundInvasionSystem, Buffers>();

			[ThreadStatic]
			private static bool UiProbe;

			public static JObject ReadModelMetadata(string path)
			{
				path = Path.GetFullPath(path);
				FileInfo fileInfo = new FileInfo(path);
				long length = fileInfo.Length;
				long ticks = fileInfo.LastWriteTimeUtc.Ticks;
				if (Models.TryGetValue(path, out var value) && value.Length == length && value.Time == ticks)
				{
					return value.Json;
				}
				JObject jObject = JObject.Parse(File.ReadAllText(path));
				if (Models.Count >= 64)
				{
					Models.Clear();
				}
				Dictionary<string, Metadata> models = Models;
				string key = path;
				Metadata metadata = new Metadata();
				metadata.Length = length;
				metadata.Time = ticks;
				metadata.Json = jObject;
				models[key] = metadata;
				return jObject;
			}

			public static void ClearMetadata(GroundInvasionSystem unused)
			{
				Models.Clear();
				Files.Clear();
			}

			public static bool FileExists(string path)
			{
				if (!UiProbe)
				{
					return File.Exists(path);
				}
				path = Path.GetFullPath(path);
				long timestamp = Stopwatch.GetTimestamp();
				if (Files.TryGetValue(path, out var value) && timestamp < value.Until)
				{
					return value.Exists;
				}
				bool flag = File.Exists(path);
				if (Files.Count >= 64)
				{
					Files.Clear();
				}
				Dictionary<string, Availability> files = Files;
				string key = path;
				Availability availability = new Availability();
				availability.Until = timestamp + Stopwatch.Frequency;
				availability.Exists = flag;
				files[key] = availability;
				return flag;
			}

			public static bool CanDeployUi(GroundInvasionSystem host, int kind, out string reason)
			{
				bool uiProbe = UiProbe;
				UiProbe = true;
				try
				{
					return host.CanDeployDefense(kind, out reason);
				}
				finally
				{
					UiProbe = uiProbe;
				}
			}

			public static void Sync(GroundVehicleVisual visual, int mask)
			{
				if (!GroundVehicleVisual.GroundATVisualDriver.Bindings.TryGetValue(visual, out var value) || (value.HasAppliedMask && value.LastAppliedMask == mask))
				{
					return;
				}
				for (int i = 0; i < 2; i++)
				{
					foreach (UnityEngine.Transform item in value.Parts[i])
					{
						if (item != null)
						{
							SetActiveIfChanged(item.gameObject, (mask & (1 << i)) != 0);
						}
					}
				}
				value.LastAppliedMask = mask;
				value.HasAppliedMask = true;
			}

			public static void SetActiveIfChanged(GameObject go, bool active)
			{
				if (go.activeSelf != active)
				{
					go.SetActive(active);
				}
			}

			public static HashSet<int> FireLive(GroundInvasionSystem host)
			{
				Buffers orCreateValue = Scratch.GetOrCreateValue(host);
				orCreateValue.Live.Clear();
				return orCreateValue.Live;
			}

			public static List<int> FireRemovals(GroundInvasionSystem host)
			{
				Buffers orCreateValue = Scratch.GetOrCreateValue(host);
				orCreateValue.Remove.Clear();
				return orCreateValue.Remove;
			}

			public static void RefreshShared(GroundWorldAdapter world, GroundInvasionSystem host)
			{
				world.RefreshObjects();
				host.refreshCountdown = 5f;
				host.nextPlacementRefresh = UnityEngine.Time.realtimeSinceStartup + 5f;
			}

			public static bool SameSnapshot(GroundArmorSnapshot a, GroundArmorSnapshot b)
			{
				if (a.Kind == b.Kind && a.Hits == b.Hits && a.RackMask == b.RackMask && a.X == b.X && a.Y == b.Y && a.Z == b.Z && a.RunningGear == b.RunningGear && a.Engine == b.Engine && a.Fuel == b.Fuel && a.Ammunition == b.Ammunition && a.FireRemaining == b.FireRemaining && a.FireAge == b.FireAge && a.FuelIgnited == b.FuelIgnited)
				{
					return a.AmmoIgnited == b.AmmoIgnited;
				}
				return false;
			}

			public static void Save(GroundInvasionSystem host)
			{
				if (!host.CityReady || !host.defensesHydrated)
				{
					return;
				}
				bool flag = host.EntityManager.HasComponent<WarGroundArmorSave>(host.sessionCity);
				WarGroundArmorSave warGroundArmorSave = (flag ? host.EntityManager.GetComponentData<WarGroundArmorSave>(host.sessionCity) : default(WarGroundArmorSave));
				WarGroundArmorSave componentData = default;
				bool flag2 = !flag;
				foreach (GroundVehicle item in host.antiTanks)
				{
					if (!(item.Health <= 0f) && GroundArmorRuntime.State(item) != null && componentData.Count < 12)
					{
						// Fix54: BMP-3/Bradley component damage is not in the armor blob; older builds reject kinds above 6
						// there, so leaving them out keeps saves loadable after a rollback (health is in the defense record).
						if (GroundATModelRules.Kind(GroundArmorRuntime.State(item).Profile.Model) > 6)
						{
							continue;
						}
						GroundArmorSnapshot groundArmorSnapshot = GroundArmorSnapshot.Capture(item);
						if (!groundArmorSnapshot.Valid)
						{
							throw new InvalidDataException("Armor record");
						}
						int count = componentData.Count;
						componentData.Set(count, groundArmorSnapshot);
						componentData.Count++;
						if (count >= warGroundArmorSave.Count || !SameSnapshot(groundArmorSnapshot, warGroundArmorSave.Get(count)))
						{
							flag2 = true;
						}
					}
				}
				if (flag2 || componentData.Count != warGroundArmorSave.Count)
				{
					if (flag)
					{
						host.EntityManager.SetComponentData(host.sessionCity, componentData);
					}
					else
					{
						host.EntityManager.AddComponentData(host.sessionCity, componentData);
					}
				}
			}
		}

		private readonly List<GroundVehicle> antiTanks = new List<GroundVehicle>();

		private readonly AntiTankDirector antiTankDirector = new AntiTankDirector();

		private int nextDefenseId = 5000000;

		private bool animatedModels = true;

		private bool defensesHydrated;

		private float nextPlacementRefresh;

		private CitySystem citySystem;

		private Entity sessionCity;

		private EntityQuery stateQuery;

		private GroundWorldAdapter environment;

		private GroundSimulation combat;

		private InvasionWaveController waves;

		private UnityGroundPresenter presenter;

		private GameObject presentationRoot;

		private readonly Dictionary<int, GroundVehicleVisual> visuals = new Dictionary<int, GroundVehicleVisual>();

		private readonly Dictionary<int, GroundSpawnMarker> spawnMarkers = new Dictionary<int, GroundSpawnMarker>();

		private readonly Dictionary<int, string> names = new Dictionary<int, string>();

		private readonly Queue<PendingImpact> impacts = new Queue<PendingImpact>();

		private readonly Dictionary<int, bool> roundHeavy = new Dictionary<int, bool>();

		private readonly Dictionary<int, bool> roundInvader = new Dictionary<int, bool>();

		private readonly Dictionary<int, Tuple<int, double>> rejectedTargets = new Dictionary<int, Tuple<int, double>>();

		private readonly SimpleCollisionWorld friendlyBlockers = new SimpleCollisionWorld
		{
			GroundHeight = null
		};

		private string assetRoot;

		private string message = "Ready. Start a wave or enable automatic invasions.";

		private string lastResult = "";

		private int waveNumber;

		private int breaches;

		private int defensesLost;

		private int wavesCompleted;

		private int spawnAttempt;

		private int heavySlot;

		private int lightSlot;

		private int focusSlot;

		private bool automatic;

		private bool paused;

		private bool startRequested;

		private bool clearRequested;

		private bool searching;

		private bool assetsReady;

		private float refreshCountdown;

		private float retryCountdown;

		private float targetCountdown;

		private double pendingTime;

		private const float Step = 1f / 60f;

		private const int MaxStepsPerUpdate = 16;

		private static readonly string[] HeavyModels = new string[2] { "T90A", "M1A2Abrams" };

		private static readonly string[] LightModels = new string[3] { "BMP3", "M2A3Bradley", "BTR82A" };

		internal string PlacementMessage { get; set; } = "";

		internal bool CityReady
		{
			get
			{
				if (sessionCity != Entity.Null && EntityManager.Exists(sessionCity) && combat != null)
				{
					return defensesHydrated;
				}
				return false;
			}
		}

		private IGroundVehicleVisualBackend TryLoadNativeVehicleVisual(string directory, UnityEngine.Transform parent, Material materialTemplate)
		{
			return NativeGroundVehicleVisualBackend.TryCreate(World, directory, parent);
		}

		internal static string ModelForKind(int kind)
		{
			GroundBattalionEntry battalion = GroundBattalionCatalog.Get(kind);
			if (battalion != null)
			{
				return battalion.LeadModel;
			}
			string text = GroundPlayerArmorCatalog.Model(kind);
			if (text != null)
			{
				return text;
			}
			return kind switch
			{
				3 => "M1134ATGM", 
				1 => "StationaryTOW", 
				_ => "M1167TOW", 
			};
		}

		internal static string ProfileForKind(int kind)
		{
			string text = GroundPlayerArmorCatalog.Profile(kind);
			if (text != null)
			{
				return text;
			}
			return kind switch
			{
				3 => "m1134_atgm", 
				1 => "stationary_tow", 
				_ => "m1167_tow", 
			};
		}

		// Fix57: placement ownership; ground-research kinds also need their own research bit.
		internal static bool GroundResearchOwned(WarSavePreferences preferences, int kind)
		{
			int mask = preferences.AcquisitionMask & int.MaxValue;
			GroundResearchEntry entry = GroundResearch.ForKind(kind);
			if (entry != null)
			{
				return (mask & entry.RequiredAcquisition) == entry.RequiredAcquisition && GroundResearch.Owned(kind, preferences.GroundResearchMask);
			}
			return (mask & BitForKind(kind)) != 0;
		}

		internal static int BitForKind(int kind)
		{
			int num = GroundPlayerArmorCatalog.KindBit(kind);
			if (num != 0)
			{
				return num;
			}
			return kind switch
			{
				3 => 134217728, 
				2 => 67108864, 
				1 => 33554432, 
				_ => 0, 
			};
		}

		internal int DefenseCount(int kind)
		{
			return antiTanks.FindAll((GroundVehicle gun) => gun.Health > 0f && visuals[gun.Id].ModelName == ModelForKind(kind)).Count;
		}

		internal string DefenseAssetDirectory(int kind)
		{
			return Path.Combine(assetRoot ?? "", ModelForKind(kind));
		}

		internal void SetAnimatedModels(bool value)
		{
			animatedModels = value;
			message = "Vehicle renderer changed for the next wave.";
		}

		internal void RequestDefense(int kind)
		{
			if (!GroundCommandsNative.Request(this, kind))
			{
				GroundArmoredModelDriver.Request(this, kind);
			}
		}

		internal bool CanDeployDefense(int kind, out string reason)
		{
			reason = "";
			if (GroundBattalionCatalog.Get(kind) != null)
			{
				return GroundBattalionNative.CanDeploy(this, kind, out reason);
			}
			// Fix57: the BMP-3 and Bradley have their own research and can be placed on their own.
			GroundResearchEntry groundResearch = GroundResearch.ForKind(kind);
			if (GroundPlayerArmorCatalog.BattalionOnly(kind) && groundResearch == null)
			{
				reason = "This vehicle is deployed as part of a battery.";
				return false;
			}
			if ((groundResearch == null && (kind < 1 || kind > 6)) || !CityReady)
			{
				reason = "Ground defenses are not ready for this city.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			if (!EntityManager.HasComponent<WarSavePreferences>(sessionCity) || !GroundResearchOwned(EntityManager.GetComponentData<WarSavePreferences>(sessionCity), kind))
			{
				reason = "Research " + DisplayName(ModelForKind(kind)) + " in Acquisitions first.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			if (antiTanks.Count >= 12)
			{
				reason = "Maximum 12 ground units reached.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			if (!GroundOptimizationDriver.FileExists(Path.Combine(DefenseAssetDirectory(kind), "model.json")))
			{
				reason = "Ground-unit model package is missing.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			if (!DefenseRegistry.TryGet(ProfileForKind(kind), out var profile) || !WarEconomyService.TryGet(EntityManager, out var state, out var economy))
			{
				reason = "Military budget is not ready.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			if (economy.Mode != WarEconomyMode.Unlimited && state.MilitaryFunds < profile.PurchaseCost)
			{
				reason = "Insufficient military funds: " + profile.PurchaseCost.ToString("N0") + " required.";
				return GroundPlayerArmorNative.Limit(allowed: false, this, kind, ref reason);
			}
			return GroundPlayerArmorNative.Limit(allowed: true, this, kind, ref reason);
		}

		internal bool ValidateDefenseSite(int kind, System.Numerics.Vector3 target, out System.Numerics.Vector3 position, out string reason, bool forceRefresh = false)
		{
			position = target;
			if (GroundBattalionCatalog.Get(kind) != null)
			{
				return GroundBattalionNative.Validate(this, kind, target, out position, out reason, forceRefresh);
			}
			if (!CanDeployDefense(kind, out reason))
			{
				return false;
			}
			if (!environment.BeginFrame())
			{
				reason = environment.Failure;
				return false;
			}
			try
			{
				if (forceRefresh || UnityEngine.Time.realtimeSinceStartup >= nextPlacementRefresh)
				{
					GroundOptimizationDriver.RefreshShared(environment, this);
					nextPlacementRefresh = UnityEngine.Time.realtimeSinceStartup + 5f;
				}
				float num = ((kind == 1) ? 1.5f : GroundArmoredModelDriver.Radius(3f, kind));
				if (!environment.TrySample(target, num, out var sample))
				{
					reason = "Point at clear ground inside the map.";
					return false;
				}
				if (sample.IsWater || sample.IsBuilding || sample.SlopeDegrees > 15f)
				{
					reason = "Blocked, underwater, or too steep. Choose clear ground (15 degrees maximum).";
					return false;
				}
				if (environment.Roads.TrySurface(target, 0f, out var _, out var _))
				{
					reason = "Keep ground units beside roads, not on traffic lanes.";
					return false;
				}
				if (waves != null)
				{
					foreach (GroundUnitMotion unit in waves.Units)
					{
						if (unit.Outcome == GroundUnitOutcome.Moving && System.Numerics.Vector3.Distance(target, unit.Vehicle.Mount.HullPosition) < num + 6f)
						{
							reason = "An invasion vehicle occupies this location.";
							return false;
						}
					}
				}
				position.Y = sample.Height;
				reason = "Valid site. Click to purchase and place.";
				return true;
			}
			finally
			{
				environment.EndFrame();
			}
		}

		internal bool CommitDefense(int kind, System.Numerics.Vector3 target, System.Numerics.Quaternion rotation)
		{
			if (GroundBattalionCatalog.Get(kind) != null)
			{
				return GroundBattalionNative.Commit(this, kind, target, rotation);
			}
			if (GroundPlayerArmorCatalog.Get(kind) != null)
			{
				return GroundPlayerArmorNative.Commit(this, kind, target, rotation);
			}
			if (!ValidateDefenseSite(kind, target, out var position, out var reason, forceRefresh: true))
			{
				PlacementMessage = reason;
				return false;
			}
			GroundVehicle groundVehicle = null;
			long num = 0L;
			try
			{
				groundVehicle = CreateAntiTank(ModelForKind(kind), position, rotation);
				if (!DefenseRegistry.TryGet(ProfileForKind(kind), out var profile) || !WarEconomyService.TrySpendMilitaryFunds(EntityManager, profile.PurchaseCost, "Ground defense", out var _))
				{
					RemoveAntiTank(groundVehicle);
					PlacementMessage = "Funds changed. Nothing was purchased.";
					return false;
				}
				num = (WarEconomyService.IsUnlimited(EntityManager) ? 0 : profile.PurchaseCost);
				PersistDefenses();
				PersistGroundFunds();
				message = DisplayName(ModelForKind(kind)) + " placed and saved with this city.";
				UiTelemetryRevision.MarkDefense();
				return true;
			}
			catch (Exception ex)
			{
				if (groundVehicle != null)
				{
					RemoveAntiTank(groundVehicle);
				}
				if (num > 0)
				{
					WarEconomyService.CreditMilitaryFunds(EntityManager, num, "Failed ground placement");
					PersistGroundFunds();
				}
				PersistDefenses();
				WarLog.Error("GROUND AT PLACEMENT FAILED: " + ex);
				PlacementMessage = "Placement failed; see WarSkylinesII.log.";
				return false;
			}
		}

		private void PersistGroundFunds()
		{
			if (EntityManager.HasComponent<WarSavePreferences>(sessionCity) && WarEconomyService.TryGet(EntityManager, out var state, out var _))
			{
				WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(sessionCity);
				componentData.MilitaryFunds = state.MilitaryFunds;
				EntityManager.SetComponentData(sessionCity, componentData);
			}
			WarEconomySystem.RequestRefresh();
			UiTelemetryRevision.MarkPersistence();
		}

		internal int FindDefenseAt(System.Numerics.Vector3 position)
		{
			int result = 0;
			float num = 36f;
			foreach (GroundVehicle item in antiTanks)
			{
				System.Numerics.Vector3 vector = position - item.Mount.HullPosition;
				vector.Y = 0f;
				float num2 = vector.LengthSquared();
				if (num2 < num)
				{
					num = num2;
					result = item.Id;
				}
			}
			return result;
		}

		internal bool RemoveDefenseAt(System.Numerics.Vector3 position)
		{
			if (!CityReady)
			{
				return false;
			}
			int id = FindDefenseAt(position);
			GroundVehicle groundVehicle = antiTanks.Find((GroundVehicle x) => x.Id == id);
			if (groundVehicle == null)
			{
				PlacementMessage = "Point within 6 m of an ground unit.";
				return false;
			}
			RemoveAntiTank(groundVehicle);
			PersistDefenses();
			message = "Anti-tank defense removed. No refund.";
			UiTelemetryRevision.MarkDefense();
			return true;
		}

		private void RemoveAntiTank(GroundVehicle gun)
		{
			combat.RemoveVehicle(gun.Id);
			RemoveVisual(gun.Id);
			antiTanks.Remove(gun);
			environment.Invalidate();
		}

		private GroundVehicle CreateAntiTank(string model, System.Numerics.Vector3 position, System.Numerics.Quaternion rotation)
		{
			int id = nextDefenseId++;
			GroundVehicleVisual groundVehicleVisual = GroundVehicleVisual.Load(Path.Combine(assetRoot, model), presentationRoot.transform, null, preferNative: false);
			GroundVehicle v;
			try
			{
				WeaponDefinition weaponDefinition = new WeaponDefinition
				{
					ReloadSeconds = ((model == "StationaryTOW") ? 10f : 12f),
					RecoilDistance = 0f,
					TurretTurnSpeedDegrees = 55f,
					ElevationSpeedDegrees = 35f,
					MinElevationDegrees = -12f,
					MaxElevationDegrees = 40f,
					FlashSeconds = 0.08f,
					SmokeSeconds = 1.2f
				};
				weaponDefinition.Projectile = new ProjectileDefinition
				{
					MuzzleSpeed = 85f,
					GravityScale = 0f,
					MaxRange = 450f,
					MaxLifetime = 7f,
					Radius = 0.06f,
					Damage = 1.4f,
					GuidanceDegreesPerSecond = 40f
				};
				GroundVehicle groundVehicle = new GroundVehicle(id, new MountPose
				{
					HullPosition = position,
					HullRotation = rotation,
					TurretPivotOffset = N(groundVehicleVisual.TurretPivotOffset),
					GunPivotOffset = N(groundVehicleVisual.GunPivotOffset),
					MuzzleOffset = N(groundVehicleVisual.MuzzleOffset)
				}, weaponDefinition, GroundPlayerArmorCatalog.ModelArmor(model))
				{
					Team = GroundTeam.Defender
				};
				System.Numerics.Vector3 vector = N(groundVehicleVisual.BoundsMin);
				System.Numerics.Vector3 vector2 = N(groundVehicleVisual.BoundsMax);
				groundVehicle.Hitboxes.Add(new VehicleHitbox
				{
					Part = HitPart.Hull,
					LocalCenter = (vector + vector2) * 0.5f,
					HalfExtents = System.Numerics.Vector3.Max((vector2 - vector) * 0.5f, new System.Numerics.Vector3(0.2f))
				});
				combat.AddVehicle(groundVehicle);
				visuals.Add(id, groundVehicleVisual);
				names[id] = DisplayName(model);
				antiTanks.Add(groundVehicle);
				presenter.BindVisual(id, groundVehicleVisual);
				groundVehicleVisual.ApplyPose(V(position), Q(rotation), null, 0f, 0f, engineOn: false);
				environment.Invalidate();
				v = groundVehicle;
			}
			catch
			{
				presenter.Unbind(id);
				antiTanks.RemoveAll((GroundVehicle x) => x.Id == id);
				visuals.Remove(id);
				names.Remove(id);
				groundVehicleVisual.Dispose();
				combat.RemoveVehicle(id);
				throw;
			}
			return GroundPlayerArmorNative.Fit(GroundArmoredModelDriver.Register(GroundATAmmoNativeDriver.Register(GroundTargetNativeDriver.GroundWeaponNativeDriver.Register(v, this), this), this), this);
		}

		private GroundDefenseRecord Record(GroundVehicle gun)
		{
			return GroundArmoredModelDriver.Record(this, gun);
		}

		private void RestoreDefense(GroundDefenseRecord r)
		{
			if (!r.IsValid)
			{
				GroundArmorSaveDriver.Restore(this, r);
				return;
			}
			float4 value = math.normalize(r.Rotation).value;
			GroundVehicle groundVehicle = GroundATAmmoNativeDriver.Restored(CreateAntiTank(ModelForKind(r.Kind), new System.Numerics.Vector3(r.Position.x, r.Position.y, r.Position.z), new System.Numerics.Quaternion(value.x, value.y, value.z, value.w)), this);
			GroundBattalionGroups.Restored(this, groundVehicle.Id, GroundBattalionGroups.Decode(math.length(r.Rotation.value)));
			groundVehicle.RestoreCondition(r.Health, r.MobilityDisabled);
			groundVehicle.Weapon.RestoreReload(r.Reload);
			GroundArmorSaveDriver.Restore(this, r);
		}

		private void LoadDefenses()
		{
			defensesHydrated = false;
			if (!EntityManager.HasComponent<WarGroundDefenseSave>(sessionCity))
			{
				EntityManager.AddComponentData<WarGroundDefenseSave>(sessionCity, default);
			}
			WarGroundDefenseSave componentData = EntityManager.GetComponentData<WarGroundDefenseSave>(sessionCity);
			try
			{
				for (int i = 0; i < Math.Min(componentData.Count, 12); i++)
				{
					RestoreDefense(componentData.Get(i));
				}
				defensesHydrated = true;
			}
			catch (Exception ex)
			{
				foreach (GroundVehicle item in new List<GroundVehicle>(antiTanks))
				{
					RemoveAntiTank(item);
				}
				message = "Saved anti-tank models could not load. Saved positions retained; reinstall the complete package and reload.";
				WarLog.Error("GROUND AT SAVE RESTORE FAILED (save retained): " + ex);
			}
		}

		private void PersistDefenses()
		{
			if (GroundPersistenceNativeDriver.Skip(this))
			{
				return;
			}
			if (!CityReady)
			{
				GroundATAmmoNativeDriver.Save(this);
				GroundPersistenceNativeDriver.Committed(this);
				return;
			}
			WarGroundDefenseSave componentData = default;
			foreach (GroundVehicle item in antiTanks)
			{
				if (item.Health > 0f && componentData.Count < 12)
				{
					componentData.Set(componentData.Count++, Record(item));
				}
			}
			EntityManager.SetComponentData(sessionCity, componentData);
			GroundATAmmoNativeDriver.Save(this);
			GroundPersistenceNativeDriver.Committed(this);
		}

		private void UpdateAntiTanks(float dt)
		{
			for (int num = antiTanks.Count - 1; num >= 0; num--)
			{
				GroundVehicle groundVehicle = antiTanks[num];
				GroundVehicleVisual value;
				if (groundVehicle.Health <= 0f)
				{
					RemoveAntiTank(groundVehicle);
					defensesLost++;
					UiTelemetryRevision.MarkDefense();
				}
				else if (visuals.TryGetValue(groundVehicle.Id, out value))
				{
					value.ApplyPose(V(groundVehicle.Mount.HullPosition), Q(groundVehicle.Mount.HullRotation), groundVehicle.Frame, GroundPlayerAttackController.VisualSpeed(groundVehicle), dt, GroundPlayerAttackController.EngineOn(groundVehicle));
				}
			}
			PersistDefenses();
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			GroundVehicleVisual.NativeLoader = TryLoadNativeVehicleVisual;
			citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			stateQuery = GetEntityQuery(ComponentType.ReadOnly<WarState>());
			string executablePath = null;
			string assemblyLocation = null;
			try
			{
				if (GameManager.instance.modManager.TryGetExecutableAsset(Assembly.GetExecutingAssembly(), out var asset))
				{
					executablePath = asset.path;
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("GROUND PACKAGE PATH: mod-manager lookup unavailable. " + ex.Message);
			}
			try
			{
				assemblyLocation = Assembly.GetExecutingAssembly().Location;
			}
			catch (Exception)
			{
			}
			assetRoot = GroundContentPaths.Resolve(executablePath, assemblyLocation, Path.Combine(Application.persistentDataPath, "Mods", "WarSkylinesII"));
		}

		internal void RequestWave()
		{
			if (waves == null || waves.State != InvasionWaveState.Active)
			{
				startRequested = true;
				paused = false;
			}
		}

		internal void SetAutomatic(bool enabled)
		{
			GroundIncrementalNative.AutomaticChanged(this, enabled);
			automatic = enabled;
			if (enabled)
			{
				startRequested = true;
				return;
			}
			startRequested = false;
			searching = false;
		}

		internal void SetPaused(bool value)
		{
			paused = value;
			SetVisualPause(value);
		}

		internal void ClearWave()
		{
			GroundIncrementalNative.CancelRequested(this);
			clearRequested = true;
			automatic = false;
			startRequested = false;
			searching = false;
		}

		internal void FocusWave()
		{
			if (waves == null)
			{
				return;
			}
			int num = 0;
			foreach (GroundUnitMotion unit in waves.Units)
			{
				if (unit.Outcome == GroundUnitOutcome.Moving)
				{
					num++;
				}
			}
			if (num <= 0)
			{
				focusSlot = 0;
				message = "No active ground vehicles to focus.";
				return;
			}
			if (focusSlot < 0 || focusSlot >= num)
			{
				focusSlot = 0;
			}
			int num2 = 0;
			foreach (GroundUnitMotion unit2 in waves.Units)
			{
				if (unit2.Outcome == GroundUnitOutcome.Moving && num2++ == focusSlot)
				{
					if (CameraController.TryGet(out var cameraController) && cameraController != null)
					{
						cameraController.pivot = V(unit2.Vehicle.Mount.HullPosition);
						names.TryGetValue(unit2.Vehicle.Id, out var value);
						message = "Focused " + (value ?? "ground vehicle") + " #" + unit2.Vehicle.Id + ". Click again for the next vehicle.";
						focusSlot = (focusSlot + 1) % num;
					}
					break;
				}
			}
		}

		internal void ObserveCityAndPause(bool gamePaused)
		{
			Entity entity = ((citySystem != null) ? citySystem.City : Entity.Null);
			if (sessionCity != Entity.Null && (entity != sessionCity || entity == Entity.Null || !EntityManager.Exists(entity)))
			{
				ResetSession();
			}
			if (sessionCity == Entity.Null && entity != Entity.Null && EntityManager.Exists(entity) && !stateQuery.IsEmptyIgnoreFilter)
			{
				sessionCity = entity;
				InitializeSession();
			}
			if (clearRequested && waves != null)
			{
				ResetBattle();
				clearRequested = false;
				message = "Ground wave cleared.";
			}
			SetVisualPause(paused | gamePaused);
		}

		[Preserve]
		protected override void OnUpdate()
		{
			GroundIncrementalNative.ApplyCancellation(this);
			GroundWaveSaveNative.TryRestore(this);
			Entity entity = ((citySystem != null) ? citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity) || stateQuery.IsEmptyIgnoreFilter)
			{
				if (sessionCity != Entity.Null)
				{
					ResetSession();
				}
				return;
			}
			if (entity != sessionCity)
			{
				ResetSession();
				sessionCity = entity;
				InitializeSession();
			}
			if (clearRequested)
			{
				ResetBattle();
				clearRequested = false;
				message = "Ground wave cleared.";
			}
			GroundCommandsNative.Hotkeys(this);
			float num = GroundTimeDriver.Scale(World.Time.DeltaTime, this);
			if (paused || num <= 0f)
			{
				SetVisualPause(value: true);
				return;
			}
			SetVisualPause(value: false);
			UpdateSpawnMarkers(Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.1f));
			if (!defensesHydrated || waves == null || (!automatic && !startRequested && !searching && waves.State == InvasionWaveState.Ready && combat.ActiveProjectileCount == 0 && retryCountdown <= 0f && !(antiTanks.Exists((GroundVehicle gun) => gun.Weapon.ReloadRemaining > 0f) | GroundWreckNativeDriver.GroundReviewActivity.NeedsAdditionalWork(this))))
			{
				return;
			}
			if (!environment.BeginFrame())
			{
				message = environment.Failure;
				return;
			}
			try
			{
				pendingTime += num;
				int num2 = 0;
				while (pendingTime + 1E-09 >= 0.01666666753590107 && num2++ < 16)
				{
					Tick(1f / 60f);
					pendingTime -= 0.01666666753590107;
				}
				if (pendingTime < 0.0)
				{
					pendingTime = 0.0;
				}
			}
			catch (Exception ex)
			{
				WarLog.Error("GROUND UPDATE FAILED: " + ex);
				automatic = false;
				paused = true;
				searching = false;
				startRequested = false;
				message = "Ground simulation paused after an error. Clear the wave to retry; see WarSkylinesII.log.";
			}
			finally
			{
				environment.EndFrame();
			}
		}

		private void InitializeSession()
		{
			environment = new GroundWorldAdapter(World);
			environment.GroundDefenses = antiTanks;
			presentationRoot = new GameObject("WSII Ground Invasion");
			presenter = presentationRoot.AddComponent<UnityGroundPresenter>();
			ResetBattle();
			assetsReady = !string.IsNullOrEmpty(assetRoot);
			string[] heavyModels = HeavyModels;
			foreach (string path in heavyModels)
			{
				assetsReady = assetsReady && File.Exists(Path.Combine(assetRoot, path, "model.json"));
			}
			heavyModels = LightModels;
			foreach (string path2 in heavyModels)
			{
				assetsReady = assetsReady && File.Exists(Path.Combine(assetRoot, path2, "model.json"));
			}
			message = (assetsReady ? "Ready. Start a wave or enable automatic invasions." : "Ground model package is missing. Install the complete ground build.");
			LoadDefenses();
			WarLog.Info("GROUND INVASION READY: 2 heavy + 3 light; physical rounds; model root=" + assetRoot);
			GroundWaveSaveNative.SessionStarted(this);
		}

		private void ResetBattle()
		{
			GroundTargetNativeDriver.GroundPlayerOrdersNative.Stop(this);
			GroundCommandsNative.Reset(this);
			GroundIncrementalNative.Stop(this);
			GroundTargetNativeDriver.GroundArtilleryCombatNative.Stop(this);
			GroundWaveSaveNative.Reset(this);
			antiTanks.RemoveAll((GroundVehicle gun) => gun.Health <= 0f);
			antiTankDirector.Clear();
			if (waves != null)
			{
				waves.CancelWave();
			}
			foreach (int id in new List<int>(visuals.Keys))
			{
				if (!antiTanks.Exists((GroundVehicle gun) => gun.Id == id))
				{
					RemoveVisual(id);
				}
			}
			impacts.Clear();
			roundHeavy.Clear();
			roundInvader.Clear();
			if (presenter != null)
			{
				foreach (GroundVehicle item in antiTanks)
				{
					presenter.Unbind(item.Id);
				}
				UnityEngine.Object.Destroy(presenter);
				presenter = presentationRoot.AddComponent<UnityGroundPresenter>();
			}
			combat = new GroundSimulation(environment, this);
			combat.MaxActiveProjectiles = 128;
			InvasionWaveSettings invasionWaveSettings = new InvasionWaveSettings
			{
				WaveTimeoutSeconds = 360f,
				CooldownSeconds = 90f,
				MaximumSpawnCandidates = 64,
				SpawnSearchRadius = 85f
			};
			invasionWaveSettings.LightMovement.Speed = 9f;
			invasionWaveSettings.HeavyMovement.Speed = 7f;
			invasionWaveSettings.Navigation.CellSize = 8f;
			invasionWaveSettings.Navigation.MaximumExpandedNodes = 5000;
			invasionWaveSettings.Navigation.MaximumGridSpan = 192;
			waves = new InvasionWaveController(combat, environment, CreateVehicle, InvasionWaveController.GroundBattleIdentity.Continue(invasionWaveSettings, waves));
			waves.VehicleSpawned += OnSpawned;
			waves.VehicleRemoved += (GroundVehicle vehicle, GroundUnitOutcome outcome) =>
			{
				if (outcome == GroundUnitOutcome.Arrived)
				{
					breaches++;
				}
				RemoveVisual(vehicle.Id);
			};
			waves.WaveFinished += (InvasionWaveResult result) =>
			{
				wavesCompleted++;
				lastResult = result.Outcome.ToString() + " — " + result.Arrived + " reached the city, " + result.Destroyed + " destroyed, " + result.Blocked + " blocked.";
				message = lastResult;
			};
			pendingTime = 0.0;
			refreshCountdown = 0f;
			retryCountdown = 0f;
			targetCountdown = 0f;
			searching = false;
			spawnAttempt = 0;
			heavySlot = 0;
			lightSlot = 0;
			focusSlot = 0;
			foreach (GroundVehicle item2 in antiTanks)
			{
				item2.Target = null;
				item2.Trigger = false;
				combat.AddVehicle(GroundWeaponSessionReset.Rebind(item2));
				presenter.BindVisual(item2.Id, visuals[item2.Id]);
			}
			PersistDefenses();
		}

		private void Tick(float dt)
		{
			GroundIncrementalNative.Pump(this, dt);
			GroundWaveSaveNative.Capture(this, dt);
			GroundATAmmoNativeDriver.BeforeTick(this, dt);
			GroundRaidNativeDriver.BeforeTick(this);
			refreshCountdown -= dt;
			retryCountdown = Math.Max(0f, retryCountdown - dt);
			if (refreshCountdown <= 0f)
			{
				GroundOptimizationDriver.RefreshShared(environment, this);
				refreshCountdown = 5f;
			}
			if ((startRequested || automatic) && waves.State == InvasionWaveState.Ready && !searching && retryCountdown <= 0f)
			{
				searching = true;
				spawnAttempt = 0;
				startRequested = false;
			}
			if (searching && retryCountdown <= 0f)
			{
				TrySpawnApproach();
				if (searching)
				{
					retryCountdown = 0.5f;
				}
			}
			targetCountdown -= dt;
			if (targetCountdown <= 0f)
			{
				UpdateTargets();
				string text = EngagementWatchdog.Poll(combat, waves);
				if (text != null)
				{
					WarLog.Warn(text);
				}
				GroundTargetNativeDriver.GroundPlayerOrdersNative.Defenders(antiTankDirector, combat, antiTanks, waves.Units, 0.25f, this);
				targetCountdown = 0.25f;
			}
			waves.Advance(dt);
			foreach (GroundUnitMotion unit in waves.Units)
			{
				if (unit.Outcome == GroundUnitOutcome.Moving)
				{
					FitToTerrain(unit.Vehicle);
				}
			}
			GroundTargetNativeDriver.GroundPlayerOrdersNative.Step(this, dt);
			combat.Advance(dt, 8);
			ProcessImpacts();
			UpdateAntiTanks(dt);
			foreach (GroundUnitMotion unit2 in waves.Units)
			{
				if (unit2.Outcome == GroundUnitOutcome.Moving && visuals.TryGetValue(unit2.Vehicle.Id, out var value))
				{
					GroundVehicle vehicle = unit2.Vehicle;
					value.ApplyPose(V(vehicle.Mount.HullPosition), Q(vehicle.Mount.HullRotation), vehicle.Frame, unit2.Speed, dt, vehicle.Health > 0f);
				}
			}
			GroundRaidNativeDriver.AfterTick(this);
			GroundWreckNativeDriver.Update(this, dt);
			GroundPersistenceNativeDriver.Tick(this);
			GroundNavigationObserver.Observe(this);
		}

		private void TrySpawnApproach()
		{
			GroundIncrementalNative.Start(this);
		}

		private System.Numerics.Vector3 ApproachAnchor(System.Numerics.Vector3 direction)
		{
			System.Numerics.Vector3 result = environment.CityCenter;
			float num = float.NegativeInfinity;
			System.Numerics.Vector3 vector = new System.Numerics.Vector3(direction.Z, 0f, 0f - direction.X);
			foreach (GroundWorldAdapter.Site citySite in environment.CitySites)
			{
				System.Numerics.Vector3 vector2 = citySite.Position - environment.CityCenter;
				vector2.Y = 0f;
				float num2 = System.Numerics.Vector3.Dot(vector2, direction) - 2f * Math.Abs(System.Numerics.Vector3.Dot(vector2, vector));
				if (num2 > num)
				{
					num = num2;
					result = citySite.Position;
				}
			}
			return result;
		}

		private bool NearCity(System.Numerics.Vector3 point)
		{
			foreach (GroundWorldAdapter.Site citySite in environment.CitySites)
			{
				System.Numerics.Vector3 vector = citySite.Position - point;
				vector.Y = 0f;
				if (vector.LengthSquared() <= 14400f)
				{
					return true;
				}
			}
			return false;
		}

		private GroundVehicle CreateVehicle(int id, ArmorClass armor)
		{
			string text = GroundArtilleryNative.Model((armor == ArmorClass.Heavy) ? HeavyModels[heavySlot++ % HeavyModels.Length] : LightModels[lightSlot++ % LightModels.Length], this);
			GroundVehicleVisual groundVehicleVisual = GroundVehicleVisual.Load(Path.Combine(assetRoot, text), presentationRoot.transform, null, !animatedModels);
			visuals.Add(id, groundVehicleVisual);
			names[id] = DisplayName(text);
			WeaponDefinition weaponDefinition = new WeaponDefinition
			{
				ReloadSeconds = ((armor == ArmorClass.Heavy) ? 6f : 1.5f),
				TurretTurnSpeedDegrees = ((armor == ArmorClass.Heavy) ? 32f : 65f),
				ElevationSpeedDegrees = 30f,
				MinElevationDegrees = -8f,
				MaxElevationDegrees = 35f,
				RecoilDistance = ((armor == ArmorClass.Heavy) ? 0.28f : 0.09f),
				FlashSeconds = 0.06f,
				SmokeSeconds = 0.8f
			};
			weaponDefinition.Projectile.MuzzleSpeed = ((armor == ArmorClass.Heavy) ? 180f : 130f);
			weaponDefinition.Projectile.MaxRange = ((armor == ArmorClass.Heavy) ? 500f : 260f);
			weaponDefinition.Projectile.MaxLifetime = 8f;
			weaponDefinition.Projectile.LinearDrag = 0.01f;
			weaponDefinition.Projectile.Damage = ((armor == ArmorClass.Heavy) ? 1f : 0.3f);
			MountPose mount = new MountPose
			{
				HullRotation = System.Numerics.Quaternion.Identity,
				TurretPivotOffset = N(groundVehicleVisual.TurretPivotOffset),
				GunPivotOffset = N(groundVehicleVisual.GunPivotOffset),
				MuzzleOffset = N(groundVehicleVisual.MuzzleOffset)
			};
			GroundVehicle groundVehicle = new GroundVehicle(id, mount, weaponDefinition, armor)
			{
				Team = GroundTeam.Invader
			};
			float z = ((armor == ArmorClass.Heavy) ? 3.6f : 3.3f);
			groundVehicle.Hitboxes.Add(new VehicleHitbox
			{
				Part = HitPart.Hull,
				LocalCenter = new System.Numerics.Vector3(0f, 1.15f, 0f),
				HalfExtents = new System.Numerics.Vector3((armor == ArmorClass.Heavy) ? 1.55f : 1.35f, 0.8f, z)
			});
			groundVehicle.Hitboxes.Add(new VehicleHitbox
			{
				Part = HitPart.Turret,
				Space = HitboxSpace.Turret,
				LocalCenter = new System.Numerics.Vector3(0f, 0.3f, -0.3f),
				HalfExtents = new System.Numerics.Vector3((armor == ArmorClass.Heavy) ? 1.65f : 1f, 0.55f, (armor == ArmorClass.Heavy) ? 1.9f : 1.2f)
			});
			if (text != "BTR82A")
			{
				for (int i = -1; i <= 1; i += 2)
				{
					groundVehicle.Hitboxes.Add(new VehicleHitbox
					{
						Part = HitPart.Track,
						LocalCenter = new System.Numerics.Vector3((float)i * ((armor == ArmorClass.Heavy) ? 1.6f : 1.4f), 0.5f, 0f),
						HalfExtents = new System.Numerics.Vector3(0.3f, 0.45f, z)
					});
				}
			}
			return GroundArmoredModelDriver.Register(GroundTargetNativeDriver.GroundWeaponNativeDriver.Register(groundVehicle, this), this);
		}

		private void OnSpawned(GroundVehicle vehicle)
		{
			GroundVehicleVisual groundVehicleVisual = visuals[vehicle.Id];
			groundVehicleVisual.Root.position = V(vehicle.Mount.HullPosition);
			groundVehicleVisual.Root.rotation = Q(vehicle.Mount.HullRotation);
			presenter.BindVisual(vehicle.Id, groundVehicleVisual);
			try
			{
				GroundSpawnMarker value = GroundSpawnMarker.Create(groundVehicleVisual.Root, groundVehicleVisual.BoundsMin, groundVehicleVisual.BoundsMax);
				spawnMarkers[vehicle.Id] = value;
				names.TryGetValue(vehicle.Id, out var value2);
				WarLog.Info("GROUND SPAWN MARKER LIVE: vehicle=" + (value2 ?? groundVehicleVisual.ModelName) + " #" + vehicle.Id + " red outline + flare for 15 seconds.");
			}
			catch (Exception ex)
			{
				WarLog.Warn("GROUND SPAWN MARKER UNAVAILABLE for #" + vehicle.Id + ": " + ex.GetBaseException().Message);
			}
		}

		private void UpdateSpawnMarkers(float dt)
		{
			if (dt <= 0f || spawnMarkers.Count == 0)
			{
				return;
			}
			List<int> list = null;
			foreach (KeyValuePair<int, GroundSpawnMarker> item in spawnMarkers)
			{
				GroundSpawnMarker value = item.Value;
				if (value == null || value.Finished)
				{
					if (list == null)
					{
						list = new List<int>();
					}
					list.Add(item.Key);
					continue;
				}
				value.Advance(dt);
				if (value.Finished)
				{
					if (list == null)
					{
						list = new List<int>();
					}
					list.Add(item.Key);
				}
			}
			if (list == null)
			{
				return;
			}
			foreach (int item2 in list)
			{
				if (spawnMarkers.TryGetValue(item2, out var value2))
				{
					value2?.Dispose();
				}
				spawnMarkers.Remove(item2);
			}
		}

		private void UpdateTargets()
		{
			if (!GroundTargetNativeDriver.GroundArtilleryCombatNative.Update(this) && !GroundRaidNativeDriver.SkipTargets(this))
			{
				GroundAssignmentNativeDriver.Begin(this);
				GroundTargetNativeDriver.UpdateTargets(this);
				GroundTargetNativeDriver.GroundWeaponNativeDriver.UpdateTargets(this);
				GroundTargetNativeDriver.GroundApproachNativeDriver.UpdateTargets(this);
			}
		}

		private void FitToTerrain(GroundVehicle vehicle)
		{
			GroundWorldAdapter.GroundSurfaceDriver.Fit(environment, vehicle);
		}

		private void ProcessImpacts()
		{
			GroundTargetNativeDriver.ProcessImpacts(this);
		}

		internal GroundStatus GetStatus()
		{
			GroundStatus groundStatus = new GroundStatus
			{
				ready = (sessionCity != Entity.Null),
				automatic = automatic,
				paused = paused,
				active = (waves != null && waves.State == InvasionWaveState.Active),
				searching = searching,
				assetsReady = assetsReady,
				animatedModels = animatedModels,
				roadNodes = ((environment != null) ? environment.Roads.Count : 0),
				wave = waveNumber,
				units = ((waves != null) ? waves.ActiveUnitCount : 0),
				projectiles = ((combat != null) ? combat.ActiveProjectileCount : 0),
				breaches = breaches,
				defensesLost = defensesLost,
				wavesCompleted = wavesCompleted,
				nextWave = ((waves == null) ? 0f : Math.Max(waves.CooldownRemaining, retryCountdown)),
				message = message,
				lastResult = lastResult
			};
			List<GroundUnitStatus> list = new List<GroundUnitStatus>();
			if (waves != null)
			{
				foreach (GroundUnitMotion unit in waves.Units)
				{
					if (unit.Outcome == GroundUnitOutcome.Moving)
					{
						names.TryGetValue(unit.Vehicle.Id, out var value);
						list.Add(new GroundUnitStatus
						{
							id = unit.Vehicle.Id,
							name = (value ?? "Vehicle"),
							health = unit.Vehicle.Health,
							speed = unit.Speed,
							state = (unit.Vehicle.MobilityDisabled ? "Track disabled" : (unit.HoldPosition ? "Engaging defenses" : unit.MotionState))
						});
					}
				}
			}
			groundStatus.vehicles = list.ToArray();
			list.Clear();
			foreach (GroundVehicle item in antiTanks)
			{
				names.TryGetValue(item.Id, out var value2);
				list.Add(new GroundUnitStatus
				{
					id = item.Id,
					name = value2,
					health = item.Health,
					state = ((item.Target == null) ? "Watching" : ((item.Frame != null && item.Frame.ReloadRemainingSeconds > 0f) ? "Reloading" : "Tracking")),
					detail = GroundHullSystem.Brief(item)
				});
			}
			groundStatus.defenders = list.ToArray();
			int num = ((sessionCity != Entity.Null && EntityManager.Exists(sessionCity) && EntityManager.HasComponent<WarSavePreferences>(sessionCity)) ? EntityManager.GetComponentData<WarSavePreferences>(sessionCity).AcquisitionMask : 0);
			bool hasPreferences = sessionCity != Entity.Null && EntityManager.Exists(sessionCity) && EntityManager.HasComponent<WarSavePreferences>(sessionCity);
			WarSavePreferences cityPreferences = (hasPreferences ? EntityManager.GetComponentData<WarSavePreferences>(sessionCity) : default(WarSavePreferences));
			int groundMask = (hasPreferences ? cityPreferences.GroundResearchMask : 0);
			GroundResearch.CityMask = groundMask;
			groundStatus.groundResearchMask = groundMask;
			int[] armorKinds = new int[5] { 4, 9, 10, 5, 6 };
			GroundKindStatus[] kindStatus = new GroundKindStatus[armorKinds.Length];
			for (int k = 0; k < armorKinds.Length; k++)
			{
				string why;
				bool place = GroundOptimizationDriver.CanDeployUi(this, armorKinds[k], out why);
				kindStatus[k] = new GroundKindStatus
				{
					kind = armorKinds[k],
					owned = hasPreferences && GroundResearchOwned(cityPreferences, armorKinds[k]),
					place = place,
					reason = why ?? ""
				};
			}
			groundStatus.armorKinds = kindStatus;
			groundStatus.towUnlocked = (num & BitForKind(1)) != 0;
			groundStatus.m1167Unlocked = (num & BitForKind(2)) != 0;
			groundStatus.canPlaceTOW = GroundOptimizationDriver.CanDeployUi(this, 1, out groundStatus.towReason);
			groundStatus.canPlaceM1167 = GroundOptimizationDriver.CanDeployUi(this, 2, out groundStatus.m1167Reason);
			GroundDefensePlacementTool existingSystemManaged = World.GetExistingSystemManaged<GroundDefensePlacementTool>();
			groundStatus.placing = existingSystemManaged?.Active ?? false;
			groundStatus.placementKind = existingSystemManaged?.Kind ?? (-1);
			groundStatus.placementYaw = existingSystemManaged?.Yaw ?? 0f;
			groundStatus.placementMessage = PlacementMessage;
			return GroundATAmmoNativeDriver.Status(groundStatus, this);
		}

		private void RemoveVisual(int id)
		{
			GroundWreckNativeDriver.Retain(this, id);
			if (presenter != null)
			{
				presenter.Unbind(id);
			}
			if (spawnMarkers.TryGetValue(id, out var value))
			{
				value?.Dispose();
				spawnMarkers.Remove(id);
			}
			if (visuals.TryGetValue(id, out var value2))
			{
				value2.Dispose();
				visuals.Remove(id);
			}
			names.Remove(id);
			rejectedTargets.Remove(id);
		}

		private void SetVisualPause(bool value)
		{
			if (presenter != null)
			{
				presenter.SetPaused(value);
			}
			foreach (GroundVehicleVisual value2 in visuals.Values)
			{
				value2.SetPaused(value);
			}
		}

		private void ResetSession()
		{
			GroundTargetNativeDriver.GroundPlayerOrdersNative.Stop(this);
			GroundCommandsNative.Reset(this);
			GroundIncrementalNative.Stop(this);
			GroundTargetNativeDriver.GroundArtilleryCombatNative.Stop(this);
			GroundWaveSaveNative.Reset(this);
			GroundOptimizationDriver.ClearMetadata(this);
			GroundArmorSaveDriver.Reset(this);
			GroundArmorFireVisuals.Reset(this);
			GroundPersistenceNativeDriver.Reset(this);
			GroundATAmmoNativeDriver.Reset(this);
			GroundWreckNativeDriver.Reset(this);
			World.GetExistingSystemManaged<GroundDefensePlacementTool>()?.Cancel();
			if (waves != null)
			{
				waves.CancelWave();
			}
			foreach (int item in new List<int>(visuals.Keys))
			{
				RemoveVisual(item);
			}
			if (presentationRoot != null)
			{
				UnityEngine.Object.Destroy(presentationRoot);
			}
			if (environment != null)
			{
				environment.Dispose();
			}
			presentationRoot = null;
			presenter = null;
			environment = null;
			combat = null;
			waves = null;
			sessionCity = Entity.Null;
			foreach (GroundSpawnMarker value in spawnMarkers.Values)
			{
				value?.Dispose();
			}
			spawnMarkers.Clear();
			names.Clear();
			impacts.Clear();
			roundHeavy.Clear();
			roundInvader.Clear();
			rejectedTargets.Clear();
			automatic = false;
			paused = false;
			searching = false;
			startRequested = false;
			clearRequested = false;
			antiTanks.Clear();
			antiTankDirector.Clear();
			nextDefenseId = 5000000;
			defensesHydrated = false;
			PlacementMessage = "";
			nextPlacementRefresh = 0f;
			waveNumber = 0;
			breaches = 0;
			defensesLost = 0;
			wavesCompleted = 0;
			focusSlot = 0;
			pendingTime = 0.0;
			assetsReady = false;
			message = "Ready. Start a wave or enable automatic invasions.";
			lastResult = "";
			GroundWreckNativeDriver.ResetFinished(this);
		}

		[Preserve]
		protected override void OnDestroy()
		{
			GroundTargetNativeDriver.GroundPlayerOrdersNative.Stop(this);
			GroundCommandsNative.Reset(this);
			Func<string, UnityEngine.Transform, Material, IGroundVehicleVisualBackend> nativeLoader = GroundVehicleVisual.NativeLoader;
			if (nativeLoader != null && nativeLoader.Target == this)
			{
				GroundVehicleVisual.NativeLoader = null;
			}
			ResetSession();
			base.OnDestroy();
		}

		public void VehiclePose(int id, WeaponFrame frame)
		{
			if (presenter != null)
			{
				presenter.VehiclePose(id, frame);
			}
		}

		public void Fired(ShotEvent shot)
		{
			GroundVehicle groundVehicle = combat.FindVehicle(shot.OwnerId);
			roundHeavy[shot.ProjectileId] = groundVehicle != null && groundVehicle.Armor == ArmorClass.Heavy;
			roundInvader[shot.ProjectileId] = groundVehicle != null && groundVehicle.Team == GroundTeam.Invader;
			if (presenter != null)
			{
				presenter.Fired(shot);
			}
			// Fix53: gun recoil rocks the drawn hull (presentation only).
			if (visuals.TryGetValue(shot.OwnerId, out var firedVisual) && firedVisual != null)
			{
				try
				{
					firedVisual.Kick(new UnityEngine.Vector3(shot.Direction.X, shot.Direction.Y, shot.Direction.Z), UnityGroundPresenter.RecoilImpulse(GroundWeaponRuntime.Shot(shot)));
				}
				catch (Exception ex)
				{
					WarLog.Warn("GROUND RECOIL KICK: " + ex.GetBaseException().Message);
				}
			}
		}

		public void ProjectileMoved(ProjectileSnapshot projectile)
		{
			if (presenter != null)
			{
				presenter.ProjectileMoved(projectile);
			}
		}

		public void ProjectileRemoved(int id)
		{
			roundHeavy.Remove(id);
			roundInvader.Remove(id);
			if (presenter != null)
			{
				presenter.ProjectileRemoved(id);
			}
		}

		public void Impacted(ImpactEvent impact)
		{
			roundHeavy.TryGetValue(impact.ProjectileId, out var value);
			roundInvader.TryGetValue(impact.ProjectileId, out var value2);
			if (impacts.Count < 128)
			{
				Queue<PendingImpact> queue = impacts;
				PendingImpact pendingImpact = new PendingImpact();
				pendingImpact.Impact = impact;
				pendingImpact.Heavy = value;
				pendingImpact.Invader = value2;
				queue.Enqueue(pendingImpact);
			}
			if (presenter != null)
			{
				presenter.Impacted(impact);
			}
		}

		private static System.Numerics.Vector3 N(UnityEngine.Vector3 p)
		{
			return new System.Numerics.Vector3(p.x, p.y, p.z);
		}

		private static UnityEngine.Vector3 V(System.Numerics.Vector3 p)
		{
			return new UnityEngine.Vector3(p.X, p.Y, p.Z);
		}

		private static UnityEngine.Quaternion Q(System.Numerics.Quaternion q)
		{
			return new UnityEngine.Quaternion(q.X, q.Y, q.Z, q.W);
		}

		private static string DisplayName(string model)
		{
			if (model == "M1134ATGM")
			{
				return "M1134 Stryker ATGM";
			}
			return model switch
			{
				"StationaryTOW" => "Stationary TOW", 
				"M1167TOW" => "M1167 TOW", 
				"M1A2Abrams" => "M1A2 Abrams", 
				"T90A" => "T-90A", 
				"BMP3" => "BMP-3", 
				"BTR82A" => "BTR-82A", 
				"M2A3Bradley" => "M2A3 Bradley", 
				"2S19MstaS" => "2S19 Msta-S", 
				"2S43Malva" => "2S43 Malva", 
				"PzH2000" => "PzH 2000", 
				_ => model, 
			};
		}

		[Preserve]
		public GroundInvasionSystem()
		{
		}

		internal bool ArmorRestoreContextReady()
		{
			if (sessionCity != Entity.Null && EntityManager.Exists(sessionCity) && combat != null)
			{
				return true;
			}
			return false;
		}
	}
}
