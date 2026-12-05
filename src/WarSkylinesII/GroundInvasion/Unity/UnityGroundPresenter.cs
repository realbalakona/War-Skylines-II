using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using WarSkylinesII;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace GroundInvasion.Unity
{
	public sealed partial class UnityGroundPresenter : MonoBehaviour, IGroundPresentation
	{
		private sealed class Binding
		{
			internal Transform Turret;

			internal Transform Gun;

			internal Transform[] RecoilingParts;

			internal UnityEngine.Vector3[] RestPositions;

			internal ParticleSystem Smoke;

			internal ParticleSystem Flash;
		}

		internal static class GroundWeaponPresentation
		{
			private sealed class State
			{
				internal readonly HashSet<int> Projectiles = new HashSet<int>();

				// Fix58: finished shell/bullet objects kept for reuse instead of being created and destroyed per shot.
				internal readonly Stack<GameObject> Pool = new Stack<GameObject>();

				internal readonly List<AudioSource> Voices = new List<AudioSource>();

				internal int NextVoice;
			}

			public static string AudioDirectory;

			private static readonly ConditionalWeakTable<UnityGroundPresenter, State> States = new ConditionalWeakTable<UnityGroundPresenter, State>();

			private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

			private static readonly HashSet<string> Missing = new HashSet<string>();

			private static Mesh shell;

			private static Mesh missile;

			private static Material missileMaterial;

			private static State Get(UnityGroundPresenter p)
			{
				if (!States.TryGetValue(p, out var value))
				{
					value = new State();
					States.Add(p, value);
				}
				return value;
			}

			private static UnityEngine.Vector3 V(System.Numerics.Vector3 v)
			{
				return new UnityEngine.Vector3(v.X, v.Y, v.Z);
			}

			private static Mesh Shape(bool guided)
			{
				if (guided && missile != null)
				{
					return missile;
				}
				if (!guided && shell != null)
				{
					return shell;
				}
				List<UnityEngine.Vector3> list = new List<UnityEngine.Vector3>();
				List<int> list2 = new List<int>();
				for (int i = 0; i < 2; i++)
				{
					for (int j = 0; j < 10; j++)
					{
						float f = (float)j * MathF.PI * 2f / 10f;
						list.Add(new UnityEngine.Vector3(Mathf.Cos(f), Mathf.Sin(f), (i == 0) ? (-0.5f) : 0.25f));
					}
				}
				list.Add(new UnityEngine.Vector3(0f, 0f, 0.5f));
				list.Add(new UnityEngine.Vector3(0f, 0f, -0.5f));
				for (int k = 0; k < 10; k++)
				{
					int num = (k + 1) % 10;
					list2.AddRange(new int[12]
					{
						k,
						num,
						10 + num,
						k,
						10 + num,
						10 + k,
						10 + k,
						10 + num,
						20,
						21,
						num,
						k
					});
				}
				if (guided)
				{
					for (int l = 0; l < 4; l++)
					{
						float f2 = (float)l * MathF.PI * 0.5f;
						UnityEngine.Vector3 vector = new UnityEngine.Vector3(Mathf.Cos(f2), Mathf.Sin(f2), 0f);
						int count = list.Count;
						list.Add(vector * 0.8f + UnityEngine.Vector3.back * 0.4f);
						list.Add(vector * 2.1f + UnityEngine.Vector3.back * 0.4f);
						list.Add(vector * 2.1f + UnityEngine.Vector3.back * 0.18f);
						list.Add(vector * 0.8f + UnityEngine.Vector3.back * 0.07f);
						list2.AddRange(new int[12]
						{
							count,
							count + 1,
							count + 2,
							count,
							count + 2,
							count + 3,
							count + 2,
							count + 1,
							count,
							count + 3,
							count + 2,
							count
						});
					}
				}
				Mesh mesh = new Mesh
				{
					name = (guided ? "WSII low-cost guided round" : "WSII cannon round")
				};
				mesh.SetVertices(list);
				mesh.SetTriangles(list2, 0);
				mesh.RecalculateNormals();
				mesh.RecalculateBounds();
				if (guided)
				{
					missile = mesh;
				}
				else
				{
					shell = mesh;
				}
				return mesh;
			}

			private static Material MissileMaterial(Material fallback)
			{
				if (missileMaterial != null)
				{
					return missileMaterial;
				}
				Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
				if (shader == null)
				{
					return fallback;
				}
				missileMaterial = new Material(shader)
				{
					name = "WSII guided-round olive"
				};
				Color value = new Color(0.22f, 0.25f, 0.13f, 1f);
				string[] array = new string[3] { "_UnlitColor", "_BaseColor", "_Color" };
				foreach (string name in array)
				{
					if (missileMaterial.HasProperty(name))
					{
						missileMaterial.SetColor(name, value);
					}
				}
				return missileMaterial;
			}

			private static void Sound(UnityGroundPresenter p, GroundShotRecord record, ShotEvent shot)
			{
				if (string.IsNullOrEmpty(AudioDirectory))
				{
					return;
				}
				string text = GroundArtilleryWeapons.AudioFile(record.Model + "_" + record.Kind.ToString() + ".wav", record);
				if (!Clips.TryGetValue(text, out var value))
				{
					if (Missing.Contains(text))
					{
						return;
					}
					string path = Path.Combine(AudioDirectory, text);
					try
					{
						using (FileStream stream = File.OpenRead(path))
						{
							value = WarAudioService.LoadPcmWave(stream, "WSII " + text);
						}
						Clips.Add(text, value);
					}
					catch
					{
						Missing.Add(text);
						WarLog.Warn("GROUND WEAPON AUDIO UNAVAILABLE: " + text);
						return;
					}
				}
				State state = Get(p);
				AudioSource audioSource = null;
				foreach (AudioSource voice in state.Voices)
				{
					if (voice != null && !voice.isPlaying)
					{
						audioSource = voice;
						break;
					}
				}
				if (audioSource == null && state.Voices.Count < 20)
				{
					GameObject gameObject = new GameObject("WSII ground weapon voice");
					gameObject.transform.SetParent(p.transform, worldPositionStays: false);
					audioSource = gameObject.AddComponent<AudioSource>();
					audioSource.playOnAwake = false;
					state.Voices.Add(audioSource);
				}
				if (audioSource == null)
				{
					audioSource = state.Voices[state.NextVoice++ % state.Voices.Count];
					audioSource.Stop();
				}
				if (!(audioSource == null))
				{
					audioSource.transform.position = V(shot.Position);
					audioSource.clip = value;
					audioSource.spatialBlend = 1f;
					audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
					audioSource.minDistance = ((record.Kind == GroundWeaponKind.MachineGun) ? 12 : 35);
					audioSource.maxDistance = ((record.Kind == GroundWeaponKind.MachineGun) ? 500 : 1800);
					audioSource.dopplerLevel = 0f;
					audioSource.volume = GroundArtilleryWeapons.AudioVolume(Mathf.Clamp01(WarRuntimeSettings.AudioMaster * WarRuntimeSettings.AudioCombat * ((record.Kind == GroundWeaponKind.MachineGun) ? 0.16f : ((record.Kind == GroundWeaponKind.GuidedMissile) ? 0.5f : 0.65f))), record);
					audioSource.Play();
				}
			}

			public static bool TryFired(UnityGroundPresenter p, ShotEvent shot)
			{
				GroundShotRecord groundShotRecord = GroundWeaponRuntime.Shot(shot);
				if (groundShotRecord == null)
				{
					return false;
				}
				if (p.paused)
				{
					return true;
				}
				try
				{
					Sound(p, groundShotRecord, shot);
					if (!p.PrepareMaterials())
					{
						return true;
					}
					bool flag = GroundArtilleryWeapons.PresentationKind(groundShotRecord.Kind) == GroundWeaponKind.GuidedMissile;
					bool flag2 = GroundArtilleryWeapons.PresentationKind(groundShotRecord.Kind) == GroundWeaponKind.MachineGun;
					bool flag3 = GroundArtilleryWeapons.PresentationKind(groundShotRecord.Kind) == GroundWeaponKind.TankShell || GroundArtilleryWeapons.PresentationKind(groundShotRecord.Kind) == GroundWeaponKind.LightShell;
					if (p.bindings.TryGetValue(shot.OwnerId, out var value))
					{
						if (value.Flash != null && shot.FlashSeconds > 0f)
						{
							value.Flash.Emit(new ParticleSystem.EmitParams
							{
								position = V(shot.Position),
								velocity = V(shot.Direction) * 2f,
								startLifetime = shot.FlashSeconds,
								startSize = (flag2 ? 0.13f : (flag ? 0.35f : (flag3 ? 0.9f : 0.3f))),
								startColor = new Color(1f, 0.8f, 0.4f, 1f)
							}, 2);
						}
						if (value.Smoke != null && shot.SmokeSeconds > 0f)
						{
							ParticleSystem smoke = value.Smoke;
							ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
							{
								position = V(shot.Position),
								velocity = V(shot.Direction) * ((!flag) ? 1 : 2) + UnityEngine.Vector3.up * 0.6f,
								startLifetime = shot.SmokeSeconds,
								startSize = (flag3 ? 0.3f : 0.12f),
								startColor = new Color(0.65f, 0.65f, 0.65f, 0.4f)
							};
							int count;
							if (flag)
							{
								count = 9;
							}
							else
							{
								count = (flag3 ? 7 : 2);
							}
							smoke.Emit(emitParams, count);
						}
					}
					if (p.tracers.Count >= p.MaxVisibleProjectiles)
					{
						return true;
					}
					GameObject gameObject = flag ? null : Reuse(p);
					if (gameObject == null)
					{
						gameObject = new GameObject("WSII " + groundShotRecord.Kind.ToString() + " " + shot.ProjectileId);
						gameObject.hideFlags = HideFlags.HideAndDontSave;
						gameObject.AddComponent<MeshFilter>();
						gameObject.AddComponent<MeshRenderer>();
					}
					gameObject.transform.position = V(shot.Position);
					gameObject.transform.rotation = UnityEngine.Quaternion.LookRotation(V(shot.Direction));
					gameObject.GetComponent<MeshFilter>().sharedMesh = Shape(flag);
					MeshRenderer meshRenderer = gameObject.GetComponent<MeshRenderer>();
					meshRenderer.enabled = true;
					meshRenderer.sharedMaterial = (flag ? MissileMaterial(p.tracerMaterial) : p.tracerMaterial);
					meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
					meshRenderer.receiveShadows = false;
					Transform transform = gameObject.transform;
					UnityEngine.Vector3 localScale;
					if (flag)
					{
						localScale = new UnityEngine.Vector3(0.075f, 0.075f, 1.15f);
					}
					else
					{
						localScale = (flag2 ? new UnityEngine.Vector3(0.009f, 0.009f, 0.15f) : new UnityEngine.Vector3(0.025f, 0.025f, 0.3f));
					}
					transform.localScale = localScale;
					if (flag)
					{
						TrailRenderer trailRenderer = gameObject.AddComponent<TrailRenderer>();
						trailRenderer.sharedMaterial = p.smokeMaterial;
						trailRenderer.time = 0.35f;
						trailRenderer.startWidth = 0.06f;
						trailRenderer.endWidth = 0.015f;
						trailRenderer.startColor = new Color(0.65f, 0.65f, 0.65f, 0.35f);
						trailRenderer.endColor = new Color(0.65f, 0.65f, 0.65f, 0f);
						trailRenderer.minVertexDistance = 0.2f;
						trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
						trailRenderer.receiveShadows = false;
					}
					p.tracers.Add(shot.ProjectileId, gameObject);
					Get(p).Projectiles.Add(shot.ProjectileId);
				}
				catch (Exception ex)
				{
					WarLog.Warn("GROUND WEAPON PRESENTATION: " + ex.GetBaseException().Message);
				}
				return true;
			}

			public static void Moved(UnityGroundPresenter p, ProjectileSnapshot snapshot)
			{
				if (!p.paused && Get(p).Projectiles.Contains(snapshot.Id) && p.tracers.TryGetValue(snapshot.Id, out var value) && value != null)
				{
					UnityEngine.Vector3 forward = V(snapshot.Velocity);
					if (forward.sqrMagnitude > 0.001f)
					{
						value.transform.rotation = UnityEngine.Quaternion.LookRotation(forward);
					}
				}
			}

			public static bool Removed(UnityGroundPresenter p, int id)
			{
				return Get(p).Projectiles.Remove(id);
			}

			public const int MaxPooled = 128;

			private static GameObject Reuse(UnityGroundPresenter p)
			{
				Stack<GameObject> pool = Get(p).Pool;
				while (pool.Count > 0)
				{
					GameObject gameObject = pool.Pop();
					if (gameObject != null)
					{
						gameObject.SetActive(value: true);
						return gameObject;
					}
				}
				return null;
			}

			// Puts a finished plain projectile back in the pool; anything carrying a trail is destroyed as before.
			public static void Recycle(UnityGroundPresenter p, GameObject gameObject)
			{
				if (gameObject == null)
				{
					return;
				}
				Stack<GameObject> pool = Get(p).Pool;
				if (pool.Count >= MaxPooled || gameObject.GetComponent<TrailRenderer>() != null || gameObject.GetComponent<MeshFilter>() == null || gameObject.GetComponent<MeshRenderer>() == null)
				{
					UnityEngine.Object.Destroy(gameObject);
					return;
				}
				gameObject.SetActive(value: false);
				pool.Push(gameObject);
			}

			public static void DestroyPool(UnityGroundPresenter p)
			{
				Stack<GameObject> pool = Get(p).Pool;
				while (pool.Count > 0)
				{
					GameObject gameObject = pool.Pop();
					if (gameObject != null)
					{
						UnityEngine.Object.Destroy(gameObject);
					}
				}
			}
		}

		private readonly Dictionary<int, Binding> bindings = new Dictionary<int, Binding>();

		private readonly Dictionary<int, GameObject> tracers = new Dictionary<int, GameObject>();

		private readonly List<ParticleSystem> impacts = new List<ParticleSystem>();

		private Material smokeMaterial;

		private Material flashMaterial;

		private Material tracerMaterial;

		private Texture2D puffTexture;

		private bool unavailable;

		private bool paused;

		public int MaxVisibleProjectiles = 256;

		public int MaxImpactEmitters = 32;

		public void Bind(int id, Transform turretYaw, Transform gunPitch, Transform[] recoilingParts)
		{
			if (id <= 0 || turretYaw == null || gunPitch == null || recoilingParts == null)
			{
				throw new ArgumentException("Bind needs a positive ID, turret/gun pivots and recoil parts.");
			}
			if (bindings.ContainsKey(id))
			{
				throw new ArgumentException("Vehicle is already bound.");
			}
			if (UnityEngine.Quaternion.Angle(turretYaw.localRotation, UnityEngine.Quaternion.identity) > 0.1f || UnityEngine.Quaternion.Angle(gunPitch.localRotation, UnityEngine.Quaternion.identity) > 0.1f)
			{
				throw new ArgumentException("Supply neutral runtime pivots with +Z forward and +Y up; wrap the imported mesh first.");
			}
			if (gunPitch.parent != turretYaw)
			{
				throw new ArgumentException("Gun pivot must be a direct child of turret yaw.");
			}
			if (!GroundVehicleVisual.UnitScale(turretYaw.lossyScale) || !GroundVehicleVisual.UnitScale(gunPitch.lossyScale))
			{
				throw new ArgumentException("Runtime pivots must have unit world scale.");
			}
			Binding binding = new Binding
			{
				Turret = turretYaw,
				Gun = gunPitch,
				RecoilingParts = (Transform[])recoilingParts.Clone(),
				RestPositions = new UnityEngine.Vector3[recoilingParts.Length]
			};
			for (int i = 0; i < recoilingParts.Length; i++)
			{
				Transform transform = recoilingParts[i];
				if (transform == null || transform == turretYaw || transform == gunPitch || !transform.IsChildOf(gunPitch))
				{
					throw new ArgumentException("Each recoil part must be below the gun pivot.");
				}
				for (int j = 0; j < i; j++)
				{
					if (transform == recoilingParts[j] || transform.IsChildOf(recoilingParts[j]) || recoilingParts[j].IsChildOf(transform))
					{
						throw new ArgumentException("Do not bind both a recoil parent and its descendant.");
					}
				}
				binding.RestPositions[i] = transform.localPosition;
			}
			if (PrepareMaterials())
			{
				binding.Smoke = CreateEmitter("Ground smoke " + id, smokeMaterial, flash: false, 128);
				binding.Flash = CreateEmitter("Ground flash " + id, flashMaterial, flash: true, 16);
			}
			bindings.Add(id, binding);
		}

		public void BindVisual(int id, GroundVehicleVisual visual)
		{
			if (visual == null)
			{
				throw new ArgumentNullException("visual");
			}
			Bind(id, visual.TurretPivot, visual.GunPivot, visual.RecoilingParts);
		}

		public void Unbind(int id)
		{
			if (!bindings.TryGetValue(id, out var value))
			{
				return;
			}
			if (value.Turret != null)
			{
				value.Turret.localRotation = UnityEngine.Quaternion.identity;
			}
			if (value.Gun != null)
			{
				value.Gun.localRotation = UnityEngine.Quaternion.identity;
			}
			for (int i = 0; i < value.RecoilingParts.Length; i++)
			{
				if (value.RecoilingParts[i] != null)
				{
					value.RecoilingParts[i].localPosition = value.RestPositions[i];
				}
			}
			if (value.Smoke != null)
			{
				UnityEngine.Object.Destroy(value.Smoke.gameObject);
			}
			if (value.Flash != null)
			{
				UnityEngine.Object.Destroy(value.Flash.gameObject);
			}
			bindings.Remove(id);
		}

		public void VehiclePose(int vehicleId, WeaponFrame frame)
		{
			GroundArtilleryEffects.DrainSmoke(this);
			GroundArtilleryEffects.DrainCombat(this);
			if (paused || frame == null || !bindings.TryGetValue(vehicleId, out var value) || value.Turret == null || value.Gun == null)
			{
				return;
			}
			value.Turret.localRotation = Q(frame.TurretLocalRotation);
			value.Gun.localRotation = Q(frame.GunLocalRotation);
			UnityEngine.Vector3 vector = value.Gun.TransformVector(V(frame.BarrelLocalOffset));
			for (int i = 0; i < value.RecoilingParts.Length; i++)
			{
				Transform transform = value.RecoilingParts[i];
				if (transform != null)
				{
					transform.localPosition = value.RestPositions[i] + ((transform.parent != null) ? transform.parent.InverseTransformVector(vector) : vector);
				}
			}
		}

		public void Fired(ShotEvent shot)
		{
			if (GroundWeaponPresentation.TryFired(this, shot))
			{
				GroundArtilleryEffects.Fired(this, shot);
				return;
			}
			if (paused)
			{
				GroundArtilleryEffects.Fired(this, shot);
				return;
			}
			if (bindings.TryGetValue(shot.OwnerId, out var value))
			{
				UnityEngine.Vector3 vector = V(shot.Position);
				UnityEngine.Vector3 normalized = V(shot.Direction).normalized;
				if (value.Flash != null && shot.FlashSeconds > 0f)
				{
					ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
					{
						position = vector + normalized * 0.06f,
						velocity = normalized * 3f,
						startLifetime = shot.FlashSeconds,
						startSize = 0.65f,
						startColor = Color.white
					};
					value.Flash.Emit(emitParams, 2);
				}
				if (value.Smoke != null && shot.SmokeSeconds > 0f)
				{
					for (int i = 0; i < 12; i++)
					{
						ParticleSystem.EmitParams emitParams2 = new ParticleSystem.EmitParams
						{
							position = vector,
							velocity = normalized * UnityEngine.Random.Range(1.4f, 4f) + UnityEngine.Vector3.up * UnityEngine.Random.Range(0.3f, 1.2f) + UnityEngine.Random.insideUnitSphere * 0.7f,
							startLifetime = shot.SmokeSeconds * UnityEngine.Random.Range(0.7f, 1f),
							startSize = UnityEngine.Random.Range(0.18f, 0.45f),
							startColor = Color.white
						};
						value.Smoke.Emit(emitParams2, 1);
					}
				}
			}
			if (tracers.Count >= MaxVisibleProjectiles || !PrepareMaterials())
			{
				GroundArtilleryEffects.Fired(this, shot);
				return;
			}
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = "Ground round " + shot.ProjectileId;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			Collider component = gameObject.GetComponent<Collider>();
			if (component != null)
			{
				component.enabled = false;
				UnityEngine.Object.Destroy(component);
			}
			gameObject.transform.position = V(shot.Position);
			gameObject.transform.localScale = UnityEngine.Vector3.one * 0.065f;
			Renderer component2 = gameObject.GetComponent<Renderer>();
			component2.sharedMaterial = tracerMaterial;
			component2.shadowCastingMode = ShadowCastingMode.Off;
			component2.receiveShadows = false;
			tracers.Add(shot.ProjectileId, gameObject);
			GroundArtilleryEffects.Fired(this, shot);
		}

		public void ProjectileMoved(ProjectileSnapshot projectile)
		{
			GroundWeaponPresentation.Moved(this, projectile);
			if (!paused && tracers.TryGetValue(projectile.Id, out var value) && value != null)
			{
				value.transform.position = V(projectile.Position);
			}
			GroundArtilleryEffects.Moved(this, projectile);
		}

		public void ProjectileRemoved(int projectileId)
		{
			bool pooled = GroundWeaponPresentation.Removed(this, projectileId);
			if (tracers.TryGetValue(projectileId, out var value))
			{
				// Fix53: an artillery tracer stays until its trail fades, so the streak reaches the target.
				if (value != null && !GroundArtilleryEffects.Linger(this, projectileId, value))
				{
					if (pooled)
					{
						GroundWeaponPresentation.Recycle(this, value);
					}
					else
					{
						UnityEngine.Object.Destroy(value);
					}
				}
				tracers.Remove(projectileId);
			}
		}

		public void Impacted(ImpactEvent impact)
		{
			if (!GroundArtilleryEffects.Impacted(this, impact) && !paused && PrepareMaterials())
			{
				PruneImpacts();
				if (impacts.Count < MaxImpactEmitters)
				{
					ParticleSystem particleSystem = CreateEmitter("Ground impact", smokeMaterial, flash: false, 24);
					ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
					{
						position = V(impact.Hit.Point),
						velocity = V(impact.Hit.Normal) * 2f + UnityEngine.Vector3.up,
						startLifetime = 0.7f,
						startSize = 0.45f,
						startColor = Color.white
					};
					particleSystem.Emit(emitParams, 8);
					impacts.Add(particleSystem);
				}
			}
		}

		public void SetPaused(bool value)
		{
			paused = value;
			foreach (Binding value2 in bindings.Values)
			{
				PauseEffect(value2.Smoke, value);
				PauseEffect(value2.Flash, value);
			}
			foreach (ParticleSystem impact in impacts)
			{
				PauseEffect(impact, value);
			}
			GroundArtilleryEffects.Paused(this, value);
		}

		private static void PauseEffect(ParticleSystem effect, bool value)
		{
			if (!(effect == null))
			{
				if (value && effect.IsAlive(withChildren: true))
				{
					effect.Pause(withChildren: true);
				}
				else if (!value && effect.isPaused)
				{
					effect.Play(withChildren: true);
				}
			}
		}

		private void LateUpdate()
		{
			if (!paused)
			{
				PruneImpacts();
			}
		}

		private void PruneImpacts()
		{
			for (int num = impacts.Count - 1; num >= 0; num--)
			{
				if (impacts[num] == null || !impacts[num].IsAlive(withChildren: true))
				{
					if (impacts[num] != null)
					{
						UnityEngine.Object.Destroy(impacts[num].gameObject);
					}
					impacts.RemoveAt(num);
				}
			}
		}

		private bool PrepareMaterials()
		{
			if (smokeMaterial != null)
			{
				return true;
			}
			if (unavailable)
			{
				return false;
			}
			Shader shader = GroundRuntimeMaterials.EffectShader();
			if (shader == null)
			{
				unavailable = true;
				Debug.LogWarning("GroundInvasion: no supported effect shader. Simulation remains active.");
				return false;
			}
			puffTexture = GroundRuntimeMaterials.PuffTexture();
			smokeMaterial = GroundRuntimeMaterials.Transparent(shader, puffTexture, new Color(0.6f, 0.58f, 0.52f, 0.45f), "Ground smoke");
			flashMaterial = GroundRuntimeMaterials.Transparent(shader, puffTexture, new Color(3f, 1.5f, 0.35f, 1f), "Ground flash");
			tracerMaterial = GroundRuntimeMaterials.Transparent(shader, Texture2D.whiteTexture, new Color(3f, 1.5f, 0.35f, 1f), "Ground tracer");
			return true;
		}

		private ParticleSystem CreateEmitter(string name, Material material, bool flash, int capacity)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = capacity;
			main.startLifetime = 1f;
			main.startSpeed = 0f;
			main.duration = 1f;
			// Fix59: every puff turned at random and slowly rolling, so the same texture never repeats visibly.
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f);
			ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem.rotationOverLifetime;
			rotationOverLifetime.enabled = true;
			rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, flash ? 1f : 0.4f, 1f, flash ? 0.2f : 2.8f));
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[2]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
			GroundRuntimeMaterials.ConfigurePuff(particleSystem);
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = material;
			component.renderMode = ParticleSystemRenderMode.Billboard;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			return particleSystem;
		}

		private void OnDestroy()
		{
			GroundArtilleryEffects.Destroyed(this);
			GroundWeaponPresentation.DestroyPool(this);
			foreach (GameObject value in tracers.Values)
			{
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
			}
			foreach (int item in new List<int>(bindings.Keys))
			{
				Unbind(item);
			}
			foreach (ParticleSystem impact in impacts)
			{
				if (impact != null)
				{
					UnityEngine.Object.Destroy(impact.gameObject);
				}
			}
			tracers.Clear();
			bindings.Clear();
			impacts.Clear();
			if (smokeMaterial != null)
			{
				UnityEngine.Object.Destroy(smokeMaterial);
			}
			if (flashMaterial != null)
			{
				UnityEngine.Object.Destroy(flashMaterial);
			}
			if (tracerMaterial != null)
			{
				UnityEngine.Object.Destroy(tracerMaterial);
			}
			if (puffTexture != null)
			{
				UnityEngine.Object.Destroy(puffTexture);
			}
		}

		private static UnityEngine.Vector3 V(System.Numerics.Vector3 v)
		{
			return new UnityEngine.Vector3(v.X, v.Y, v.Z);
		}

		private static UnityEngine.Quaternion Q(System.Numerics.Quaternion q)
		{
			return new UnityEngine.Quaternion(q.X, q.Y, q.Z, q.W);
		}
	}
}
