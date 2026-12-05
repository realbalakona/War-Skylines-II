using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using WarSkylinesII.GroundIntegration;

namespace GroundInvasion.Unity
{
	public sealed partial class GroundVehicleVisual : IDisposable
	{
		[Serializable]
		internal sealed class ModelData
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

			public UnityEngine.Vector3 exhaustPosition;

			public UnityEngine.Vector3 exhaustDirection;

			public PartData[] meshes;
		}

		[Serializable]
		internal sealed class PartData
		{
			public string name;

			public string parent;

			public string animation;

			public UnityEngine.Vector3 pivot;

			public float radius;

			public UnityEngine.Vector3[] trackPath;

			public int lod;

			public int vertexCount;

			public int indexCount;
		}

		internal sealed class Asset
		{
			internal ModelData Data;

			internal Mesh[] Meshes;

			internal Material Material;

			internal Texture2D[] Textures;

			internal int References;
		}

		private sealed class Wheel
		{
			internal Transform Pivot;

			internal float Radius;
		}

		private sealed class Track
		{
			internal Mesh Mesh;

			internal Renderer Renderer;

			internal UnityEngine.Vector3[] Path;

			internal UnityEngine.Vector3[] Vertices;

			internal UnityEngine.Vector3[] Normals;

			internal float[] Distances;

			internal float[] Phase;

			internal float[] Across;

			internal float[] Along;

			internal float[] Outward;

			internal float[] NormalX;

			internal float[] NormalT;

			internal float[] NormalN;

			internal float[] TangentX;

			internal float[] TangentT;

			internal float[] TangentN;

			internal UnityEngine.Vector4[] Tangents;

			internal float Perimeter;
		}

		internal static class GroundATVisualDriver
		{
			private sealed class ExtendedAsset
			{
				internal Material[] Materials;

				internal readonly List<Texture2D> Textures = new List<Texture2D>();

				internal JArray Parts;
			}

			internal sealed class Slots
			{
				internal readonly List<Transform>[] Parts = new List<Transform>[2]
				{
					new List<Transform>(),
					new List<Transform>()
				};

				internal bool HasAppliedMask;

				internal int LastAppliedMask;
			}

			private static readonly ConditionalWeakTable<Asset, ExtendedAsset> Assets = new ConditionalWeakTable<Asset, ExtendedAsset>();

			internal static readonly ConditionalWeakTable<GroundVehicleVisual, Slots> Bindings = new ConditionalWeakTable<GroundVehicleVisual, Slots>();

			private static Texture2D Load(string directory, string file, bool linear, ExtendedAsset owner)
			{
				if (string.IsNullOrEmpty(file) || Path.GetFileName(file) != file)
				{
					throw new InvalidDataException("Texture must be a local model file.");
				}
				byte[] array = File.ReadAllBytes(Path.Combine(directory, file));
				if (array.Length > 134217728)
				{
					throw new InvalidDataException("Texture too large.");
				}
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
				{
					name = file,
					wrapMode = TextureWrapMode.Clamp,
					anisoLevel = 4
				};
				owner.Textures.Add(texture2D);
				if (!texture2D.LoadImage(array, markNonReadable: false) || texture2D.width > 4096 || texture2D.height > 4096)
				{
					throw new InvalidDataException("Invalid model texture.");
				}
				texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
				return texture2D;
			}

			private static ExtendedAsset Get(GroundVehicleVisual visual)
			{
				if (Assets.TryGetValue(visual.asset, out var value))
				{
					return value;
				}
				JObject jObject = GroundInvasionSystem.GroundOptimizationDriver.ReadModelMetadata(Path.Combine(visual.cacheKey, "model.json"));
				if (!(jObject["runtimeMaterials"] is JArray jArray))
				{
					return null;
				}
				if (jArray.Count < 1 || jArray.Count > 8)
				{
					throw new InvalidDataException("Runtime material budget.");
				}
				ExtendedAsset extendedAsset = new ExtendedAsset
				{
					Materials = new Material[jArray.Count],
					Parts = (JArray)jObject["meshes"]
				};
				extendedAsset.Materials[0] = visual.asset.Material;
				try
				{
					for (int i = 1; i < jArray.Count; i++)
					{
						Material material = new Material(visual.asset.Material)
						{
							name = (string?)jArray[i]["name"],
							enableInstancing = true
						};
						extendedAsset.Materials[i] = material;
						Texture2D texture = Load(visual.cacheKey, (string?)jArray[i]["BaseColor"], linear: false, extendedAsset);
						Texture2D texture2 = Load(visual.cacheKey, (string?)jArray[i]["Normal"], linear: true, extendedAsset);
						Texture2D texture3 = Load(visual.cacheKey, (string?)jArray[i]["MaskMap"], linear: true, extendedAsset);
						string[] array = new string[3] { "_BaseColorMap", "_BaseMap", "_MainTex" };
						foreach (string name in array)
						{
							SetTexture(material, name, texture);
						}
						array = new string[2] { "_NormalMap", "_BumpMap" };
						foreach (string name2 in array)
						{
							SetTexture(material, name2, texture2);
						}
						array = new string[3] { "_MaskMap", "_MetallicGlossMap", "_OcclusionMap" };
						foreach (string name3 in array)
						{
							SetTexture(material, name3, texture3);
						}
					}
					for (int k = 0; k < extendedAsset.Materials.Length; k++)
					{
						Material material2 = extendedAsset.Materials[k];
						if ((bool?)jArray[k]["doubleSided"] == true && material2.HasProperty("_DoubleSidedEnable"))
						{
							material2.SetFloat("_DoubleSidedEnable", 1f);
							material2.EnableKeyword("_DOUBLESIDED_ON");
							if (material2.HasProperty("_CullMode"))
							{
								material2.SetFloat("_CullMode", 0f);
							}
							if (material2.HasProperty("_CullModeForward"))
							{
								material2.SetFloat("_CullModeForward", 0f);
							}
						}
					}
					Assets.Add(visual.asset, extendedAsset);
					return extendedAsset;
				}
				catch
				{
					Destroy(extendedAsset);
					throw;
				}
			}

			public static void Configure(GroundVehicleVisual visual)
			{
				ExtendedAsset extendedAsset = Get(visual);
				if (extendedAsset == null)
				{
					return;
				}
				Slots slots = new Slots();
				MeshRenderer[] componentsInChildren = visual.Root.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
				for (int i = 0; i < visual.asset.Data.meshes.Length; i++)
				{
					PartData partData = visual.asset.Data.meshes[i];
					string text = "LOD" + partData.lod + "_" + partData.name;
					MeshRenderer meshRenderer = null;
					MeshRenderer[] array = componentsInChildren;
					foreach (MeshRenderer meshRenderer2 in array)
					{
						if (meshRenderer2.name == text)
						{
							meshRenderer = meshRenderer2;
							break;
						}
					}
					if (meshRenderer == null)
					{
						throw new InvalidDataException("Missing runtime part " + text);
					}
					int valueOrDefault = ((int?)extendedAsset.Parts[i]["material"]).GetValueOrDefault();
					if (valueOrDefault < 0 || valueOrDefault >= extendedAsset.Materials.Length)
					{
						throw new InvalidDataException("Invalid part material.");
					}
					meshRenderer.sharedMaterial = extendedAsset.Materials[valueOrDefault];
					string text2 = (string?)extendedAsset.Parts[i]["parent"];
					Transform transform = meshRenderer.transform;
					Transform parent;
					if (text2 == "gun")
					{
						parent = visual.GunPivot;
					}
					else
					{
						parent = ((text2 == "turret") ? visual.TurretPivot : visual.Root);
					}
					transform.SetParent(parent, worldPositionStays: false);
					meshRenderer.transform.localPosition = UnityEngine.Vector3.zero;
					meshRenderer.transform.localRotation = UnityEngine.Quaternion.identity;
					int num = ((int?)extendedAsset.Parts[i]["loadedSlot"]) ?? (-1);
					if (num >= 0 && num < 2)
					{
						slots.Parts[num].Add(meshRenderer.transform);
					}
				}
				Bindings.Add(visual, slots);
				LODGroup component = visual.Root.GetComponent<LODGroup>();
				if (component != null)
				{
					component.RecalculateBounds();
				}
			}

			public static void Sync(GroundVehicleVisual visual, int loadedMask)
			{
				GroundInvasionSystem.GroundOptimizationDriver.Sync(visual, loadedMask);
			}

			private static void Destroy(ExtendedAsset asset)
			{
				if (asset.Materials != null)
				{
					for (int i = 1; i < asset.Materials.Length; i++)
					{
						if (asset.Materials[i] != null)
						{
							UnityEngine.Object.Destroy(asset.Materials[i]);
						}
					}
				}
				foreach (Texture2D texture in asset.Textures)
				{
					if (texture != null)
					{
						UnityEngine.Object.Destroy(texture);
					}
				}
			}

			public static void Release(Asset key)
			{
				if (key != null && Assets.TryGetValue(key, out var value))
				{
					Destroy(value);
					Assets.Remove(key);
				}
			}
		}

		private static readonly Dictionary<string, Asset> Cache = new Dictionary<string, Asset>(StringComparer.OrdinalIgnoreCase);

		private readonly List<Wheel> wheels = new List<Wheel>();

		private readonly List<Track> tracks = new List<Track>();

		private readonly List<Mesh> ownedMeshes = new List<Mesh>();

		private readonly List<Renderer> renderers = new List<Renderer>();

		private string cacheKey;

		private Asset asset;

		private Transform recoilPivot;

		private IGroundVehicleVisualBackend nativeBackend;

		private Transform root;

		private Transform turretPivot;

		private Transform gunPivot;

		private Transform[] recoilingParts;

		private ParticleSystem exhaust;

		private Material exhaustMaterial;

		private Texture2D exhaustTexture;

		private double distance;

		private double accumulatedTurn;

		private bool haveMotionPose;

		private UnityEngine.Vector3 previousForward;

		private bool disposed;

		private bool paused;

		public static Func<string, Transform, Material, IGroundVehicleVisualBackend> NativeLoader { get; set; }

		public Transform Root
		{
			get
			{
				if (nativeBackend == null)
				{
					return root;
				}
				return nativeBackend.Root;
			}
			private set
			{
				root = value;
			}
		}

		public Transform TurretPivot
		{
			get
			{
				if (nativeBackend == null)
				{
					return turretPivot;
				}
				return nativeBackend.TurretPivot;
			}
			private set
			{
				turretPivot = value;
			}
		}

		public Transform GunPivot
		{
			get
			{
				if (nativeBackend == null)
				{
					return gunPivot;
				}
				return nativeBackend.GunPivot;
			}
			private set
			{
				gunPivot = value;
			}
		}

		public Transform[] RecoilingParts
		{
			get
			{
				if (nativeBackend == null)
				{
					return recoilingParts;
				}
				return nativeBackend.RecoilingParts;
			}
			private set
			{
				recoilingParts = value;
			}
		}

		public UnityEngine.Vector3 TurretPivotOffset
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.turretPivot;
				}
				return nativeBackend.TurretPivotOffset;
			}
		}

		public UnityEngine.Vector3 GunPivotOffset
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.gunPivot;
				}
				return nativeBackend.GunPivotOffset;
			}
		}

		public UnityEngine.Vector3 MuzzleOffset
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.muzzleOffset;
				}
				return nativeBackend.MuzzleOffset;
			}
		}

		public string ModelName
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.name;
				}
				return nativeBackend.ModelName;
			}
		}

		public UnityEngine.Vector3 BoundsMin
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.boundsMin;
				}
				return nativeBackend.BoundsMin;
			}
		}

		public UnityEngine.Vector3 BoundsMax
		{
			get
			{
				if (nativeBackend == null)
				{
					return asset.Data.boundsMax;
				}
				return nativeBackend.BoundsMax;
			}
		}

		public static GroundVehicleVisual Load(string directory, Transform parent = null, Material materialTemplate = null, bool preferNative = true)
		{
			long started = GroundPerformanceRuntime.Start();
			if (string.IsNullOrEmpty(directory))
			{
				throw new ArgumentException("Runtime asset directory is required.", "directory");
			}
			if (parent != null && !UnitScale(parent.lossyScale))
			{
				throw new ArgumentException("Runtime parent must have unit world scale.");
			}
			string fullPath = Path.GetFullPath(directory);
			Func<string, Transform, Material, IGroundVehicleVisualBackend> nativeLoader = NativeLoader;
			GroundVehicleVisual visual;
			if (preferNative && nativeLoader != null)
			{
				try
				{
					IGroundVehicleVisualBackend groundVehicleVisualBackend = nativeLoader(fullPath, parent, materialTemplate);
					if (groundVehicleVisualBackend != null)
					{
						visual = new GroundVehicleVisual
						{
							nativeBackend = groundVehicleVisualBackend
						};
						goto IL_011c;
					}
				}
				catch (Exception ex)
				{
					Debug.LogWarning("GroundInvasion: native prefab renderer unavailable for " + Path.GetFileName(fullPath) + "; using runtime mesh fallback. " + ex.GetBaseException().Message);
				}
			}
			if (!Cache.TryGetValue(fullPath, out var value))
			{
				value = Revive(fullPath) ?? ReadAsset(fullPath, materialTemplate);
				Cache.Add(fullPath, value);
			}
			value.References++;
			GroundVehicleVisual groundVehicleVisual = new GroundVehicleVisual
			{
				cacheKey = fullPath,
				asset = value
			};
			try
			{
				groundVehicleVisual.CreateHierarchy(parent);
				visual = groundVehicleVisual;
			}
			catch
			{
				groundVehicleVisual.Dispose();
				throw;
			}
			goto IL_011c;
			IL_011c:
			return GroundModelLoadProfiler.Done(visual, started);
		}

		private static Asset ReadAsset(string directory, Material template)
		{
			string text = File.ReadAllText(Path.Combine(directory, "model.json"));
			if (text.Length > 2000000)
			{
				throw new InvalidDataException("Runtime model manifest is oversized.");
			}
			ModelData modelData;
			try
			{
				modelData = JsonConvert.DeserializeObject<ModelData>(text);
			}
			catch (JsonException innerException)
			{
				throw new InvalidDataException("Invalid runtime model manifest.", innerException);
			}
			if (modelData == null || modelData.schema != 1 || modelData.units != "metres" || modelData.forward != "+Z" || modelData.up != "+Y" || modelData.meshes == null || modelData.meshes.Length < 3 || modelData.meshes.Length > 256)
			{
				throw new InvalidDataException("Unsupported runtime model schema or coordinate convention.");
			}
			Asset asset = new Asset
			{
				Data = modelData,
				Meshes = new Mesh[modelData.meshes.Length],
				Textures = new Texture2D[3]
			};
			try
			{
				using (FileStream fileStream = File.OpenRead(Path.Combine(directory, "meshes.bin")))
				{
					using BinaryReader binaryReader = new BinaryReader(fileStream);
					if (binaryReader.ReadUInt32() != 827148615 || binaryReader.ReadInt32() != 1 || binaryReader.ReadInt32() != modelData.meshes.Length)
					{
						throw new InvalidDataException("Invalid runtime mesh header.");
					}
					int num = 0;
					for (int i = 0; i < modelData.meshes.Length; i++)
					{
						PartData partData = modelData.meshes[i];
						int num2 = binaryReader.ReadInt32();
						int num3 = binaryReader.ReadInt32();
						if (num2 < 3 || num2 > 60000 || num3 < 3 || num3 > 60000 || num3 % 3 != 0 || num2 != partData.vertexCount || num3 != partData.indexCount || partData.lod < 0 || partData.lod > 2 || !Finite(partData.pivot) || !Finite(partData.radius))
						{
							throw new InvalidDataException("Invalid mesh counts or metadata.");
						}
						num += num2;
						if (num > 150000)
						{
							throw new InvalidDataException("Runtime vertex budget exceeded.");
						}
						UnityEngine.Vector3[] array = new UnityEngine.Vector3[num2];
						UnityEngine.Vector3[] array2 = new UnityEngine.Vector3[num2];
						UnityEngine.Vector2[] array3 = new UnityEngine.Vector2[num2];
						int[] array4 = new int[num3];
						for (int j = 0; j < num2; j++)
						{
							array[j] = new UnityEngine.Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
							array2[j] = new UnityEngine.Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
							array3[j] = new UnityEngine.Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
							if (!Finite(array[j]) || !Finite(array2[j]) || !Finite(array3[j].x) || !Finite(array3[j].y))
							{
								throw new InvalidDataException("Nonfinite runtime vertex.");
							}
						}
						for (int k = 0; k < num3; k++)
						{
							array4[k] = binaryReader.ReadInt32();
							if (array4[k] < 0 || array4[k] >= num2)
							{
								throw new InvalidDataException("Invalid runtime index.");
							}
						}
						Mesh mesh = new Mesh();
						mesh.name = modelData.name + "_LOD" + partData.lod + "_" + partData.name;
						mesh.indexFormat = IndexFormat.UInt16;
						Mesh mesh2 = mesh;
						mesh2.vertices = array;
						mesh2.normals = array2;
						mesh2.uv = array3;
						mesh2.triangles = array4;
						mesh2.RecalculateBounds();
						mesh2.RecalculateTangents();
						asset.Meshes[i] = mesh2;
					}
					if (fileStream.Position != fileStream.Length)
					{
						throw new InvalidDataException("Trailing runtime mesh data.");
					}
				}
				string[] array5 = new string[3] { "BaseColor", "Normal", "MaskMap" };
				for (int l = 0; l < array5.Length; l++)
				{
					byte[] array6 = File.ReadAllBytes(Path.Combine(directory, array5[l] + ".png"));
					if (array6.Length > 134217728)
					{
						throw new InvalidDataException("Runtime texture is oversized.");
					}
					Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, l != 0)
					{
						name = modelData.name + "_" + array5[l],
						wrapMode = TextureWrapMode.Clamp,
						anisoLevel = 4
					};
					if (!texture2D.LoadImage(array6, markNonReadable: false))
					{
						UnityEngine.Object.Destroy(texture2D);
						throw new InvalidDataException("Could not decode " + array5[l]);
					}
					if (texture2D.width > 4096 || texture2D.height > 4096)
					{
						UnityEngine.Object.Destroy(texture2D);
						throw new InvalidDataException("Runtime texture exceeds 4K.");
					}
					texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
					asset.Textures[l] = texture2D;
				}
				Shader shader = ((template != null) ? template.shader : Shader.Find("HDRP/Lit"));
				if (shader == null)
				{
					shader = Shader.Find("Universal Render Pipeline/Lit");
				}
				if (shader == null)
				{
					shader = Shader.Find("Standard");
				}
				if (shader == null)
				{
					throw new InvalidOperationException("No compatible runtime mesh shader. Supply a game-compatible material template.");
				}
				asset.Material = ((template != null) ? new Material(template) : new Material(shader));
				asset.Material.name = modelData.name + "_RuntimeMaterial";
				asset.Material.enableInstancing = true;
				SetTexture(asset.Material, "_BaseColorMap", asset.Textures[0]);
				SetTexture(asset.Material, "_BaseMap", asset.Textures[0]);
				SetTexture(asset.Material, "_MainTex", asset.Textures[0]);
				SetTexture(asset.Material, "_NormalMap", asset.Textures[1]);
				SetTexture(asset.Material, "_BumpMap", asset.Textures[1]);
				SetTexture(asset.Material, "_MaskMap", asset.Textures[2]);
				SetTexture(asset.Material, "_MetallicGlossMap", asset.Textures[2]);
				SetTexture(asset.Material, "_OcclusionMap", asset.Textures[2]);
				if (asset.Material.HasProperty("_BaseColor"))
				{
					asset.Material.SetColor("_BaseColor", Color.white);
				}
				if (asset.Material.HasProperty("_Color"))
				{
					asset.Material.SetColor("_Color", Color.white);
				}
				asset.Material.EnableKeyword("_NORMALMAP");
				asset.Material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
				asset.Material.EnableKeyword("_MASKMAP");
				asset.Material.EnableKeyword("_METALLICGLOSSMAP");
				if (asset.Material.HasProperty("_NormalMapSpace"))
				{
					asset.Material.SetFloat("_NormalMapSpace", 0f);
				}
				return asset;
			}
			catch
			{
				DestroyAsset(asset);
				throw;
			}
		}

		private void CreateHierarchy(Transform parent)
		{
			Root = NewTransform(asset.Data.name + "_GroundRuntime", parent, UnityEngine.Vector3.zero);
			TurretPivot = NewTransform("TurretYaw_Runtime", Root, asset.Data.turretPivot);
			GunPivot = NewTransform("GunPitch_Runtime", TurretPivot, asset.Data.gunPivot);
			recoilPivot = NewTransform("BarrelRecoil_Runtime", GunPivot, UnityEngine.Vector3.zero);
			RecoilingParts = new Transform[1] { recoilPivot };
			Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
			List<Renderer>[] array = new List<Renderer>[3]
			{
				new List<Renderer>(),
				new List<Renderer>(),
				new List<Renderer>()
			};
			for (int i = 0; i < asset.Data.meshes.Length; i++)
			{
				PartData partData = asset.Data.meshes[i];
				Transform value = Root;
				if (partData.name == "turret")
				{
					value = TurretPivot;
				}
				else if (partData.name == "gun")
				{
					value = GunPivot;
				}
				else if (partData.name == "recoil")
				{
					value = recoilPivot;
				}
				else if (partData.animation == "wheel" && !dictionary.TryGetValue(partData.name, out value))
				{
					value = NewTransform(partData.name, Root, partData.pivot);
					dictionary.Add(partData.name, value);
					wheels.Add(new Wheel
					{
						Pivot = value,
						Radius = Mathf.Max(0.05f, partData.radius)
					});
				}
				Transform transform = NewTransform("LOD" + partData.lod + "_" + partData.name, value, UnityEngine.Vector3.zero);
				Mesh mesh = asset.Meshes[i];
				if (partData.animation == "trackshoe" && partData.lod < 2 && partData.trackPath != null && partData.trackPath.Length >= 4)
				{
					mesh = UnityEngine.Object.Instantiate(mesh);
					mesh.MarkDynamic();
					ownedMeshes.Add(mesh);
				}
				transform.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = transform.gameObject.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = asset.Material;
				meshRenderer.shadowCastingMode = ShadowCastingMode.On;
				meshRenderer.receiveShadows = true;
				array[partData.lod].Add(meshRenderer);
				renderers.Add(meshRenderer);
				if (partData.animation == "trackshoe" && partData.lod < 2 && partData.trackPath != null && partData.trackPath.Length >= 4)
				{
					tracks.Add(CreateTrack(mesh, meshRenderer, partData.trackPath));
				}
			}
			LODGroup lODGroup = Root.gameObject.AddComponent<LODGroup>();
			lODGroup.SetLODs(new LOD[3]
			{
				new LOD(0.24f, array[0].ToArray()),
				new LOD(0.09f, array[1].ToArray()),
				new LOD(0.012f, array[2].ToArray())
			});
			lODGroup.fadeMode = LODFadeMode.None;
			lODGroup.RecalculateBounds();
			CreateExhaust();
			GroundATVisualDriver.Configure(this);
		}

		private static Transform NewTransform(string name, Transform parent, UnityEngine.Vector3 position)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = HideFlags.DontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = position;
			gameObject.transform.localRotation = UnityEngine.Quaternion.identity;
			gameObject.transform.localScale = UnityEngine.Vector3.one;
			return gameObject.transform;
		}

		public void ApplyPose(UnityEngine.Vector3 worldPosition, UnityEngine.Quaternion worldRotation, WeaponFrame frame, float signedSpeedMps, float dt, bool engineOn = true)
		{
			if (disposed)
			{
				throw new ObjectDisposedException("GroundVehicleVisual");
			}
			if (paused)
			{
				return;
			}
			if (!Finite(worldPosition) || !Finite(worldRotation.x) || !Finite(worldRotation.y) || !Finite(worldRotation.z) || !Finite(worldRotation.w))
			{
				throw new ArgumentOutOfRangeException("pose");
			}
			// Fix53: drawn hull rides a damped suspension spring (presentation only).
			worldRotation = SuspensionPose(ref worldPosition, worldRotation, signedSpeedMps, dt);
			if (nativeBackend != null)
			{
				nativeBackend.ApplyPose(worldPosition, worldRotation, frame, signedSpeedMps, dt, engineOn);
				return;
			}
			Root.SetPositionAndRotation(worldPosition, worldRotation);
			if (frame != null)
			{
				TurretPivot.localRotation = Q(frame.TurretLocalRotation);
				GunPivot.localRotation = Q(frame.GunLocalRotation);
				recoilPivot.localPosition = V(frame.BarrelLocalOffset);
			}
			UpdateMotion(signedSpeedMps, dt, engineOn);
		}

		public void UpdateMotion(float signedSpeedMps, float dt, bool engineOn = true)
		{
			if (disposed || paused)
			{
				return;
			}
			if (!Finite(signedSpeedMps) || !Finite(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("motion");
			}
			if (nativeBackend != null)
			{
				nativeBackend.UpdateMotion(signedSpeedMps, dt, engineOn);
				return;
			}
			UnityEngine.Vector3 normalized = UnityEngine.Vector3.ProjectOnPlane(Root.forward, UnityEngine.Vector3.up).normalized;
			if (haveMotionPose && normalized.sqrMagnitude > 0.1f && previousForward.sqrMagnitude > 0.1f)
			{
				accumulatedTurn += UnityEngine.Vector3.SignedAngle(previousForward, normalized, UnityEngine.Vector3.up) * (MathF.PI / 180f);
			}
			previousForward = normalized;
			haveMotionPose = true;
			distance += (double)signedSpeedMps * (double)dt;
			foreach (Wheel wheel in wheels)
			{
				double num = distance - accumulatedTurn * (double)wheel.Pivot.localPosition.x;
				wheel.Pivot.localRotation = UnityEngine.Quaternion.AngleAxis((float)(num / (double)wheel.Radius * 57.295780181884766 % 360.0), UnityEngine.Vector3.right);
			}
			foreach (Track track in tracks)
			{
				if (track.Renderer != null && track.Renderer.isVisible)
				{
					AnimateTrack(track, distance - accumulatedTurn * (double)track.Path[0].x);
				}
			}
			if (!(exhaust != null))
			{
				return;
			}
			bool flag = false;
			foreach (Renderer renderer in renderers)
			{
				if (renderer != null && renderer.isVisible)
				{
					flag = true;
					break;
				}
			}
			ParticleSystem.EmissionModule emission = exhaust.emission;
			emission.rateOverTime = ((engineOn & flag) ? (1.4f + Mathf.Min(Mathf.Abs(signedSpeedMps), 15f) * 0.5f) : 0f);
			if ((engineOn & flag) && !exhaust.isPlaying)
			{
				exhaust.Play();
			}
			if ((!engineOn || !flag) && exhaust.isPlaying)
			{
				exhaust.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmitting);
			}
		}

		private static Track CreateTrack(Mesh mesh, Renderer renderer, UnityEngine.Vector3[] path)
		{
			int vertexCount = mesh.vertexCount;
			Track track = new Track
			{
				Mesh = mesh,
				Renderer = renderer,
				Path = path,
				Vertices = mesh.vertices,
				Normals = mesh.normals,
				Distances = new float[path.Length + 1],
				Phase = new float[vertexCount],
				Across = new float[vertexCount],
				Outward = new float[vertexCount],
				Along = new float[vertexCount],
				Tangents = mesh.tangents,
				TangentX = new float[vertexCount],
				TangentT = new float[vertexCount],
				TangentN = new float[vertexCount],
				NormalX = new float[vertexCount],
				NormalT = new float[vertexCount],
				NormalN = new float[vertexCount]
			};
			for (int i = 0; i < path.Length; i++)
			{
				track.Distances[i + 1] = track.Distances[i] + UnityEngine.Vector3.Distance(path[i], path[(i + 1) % path.Length]);
			}
			track.Perimeter = track.Distances[path.Length];
			for (int j = 0; j < vertexCount; j++)
			{
				UnityEngine.Vector3 vector = track.Vertices[j];
				float num = float.MaxValue;
				for (int k = 0; k < path.Length; k++)
				{
					UnityEngine.Vector3 vector2 = path[k];
					UnityEngine.Vector3 vector3 = path[(k + 1) % path.Length] - vector2;
					vector3.x = 0f;
					float num2 = Mathf.Clamp01(UnityEngine.Vector3.Dot(vector - vector2, vector3) / vector3.sqrMagnitude);
					UnityEngine.Vector3 vector4 = vector2 + vector3 * num2;
					float sqrMagnitude = new UnityEngine.Vector2(vector.y - vector4.y, vector.z - vector4.z).sqrMagnitude;
					if (!(sqrMagnitude >= num))
					{
						num = sqrMagnitude;
						UnityEngine.Vector3 normalized = vector3.normalized;
						UnityEngine.Vector3 rhs = UnityEngine.Vector3.Cross(UnityEngine.Vector3.right, normalized);
						track.Phase[j] = track.Distances[k] + vector3.magnitude * num2;
						track.Across[j] = vector.x - vector4.x;
						track.Outward[j] = UnityEngine.Vector3.Dot(vector - vector4, rhs);
						track.Along[j] = UnityEngine.Vector3.Dot(vector - vector4, normalized);
						UnityEngine.Vector3 lhs = new UnityEngine.Vector3(track.Tangents[j].x, track.Tangents[j].y, track.Tangents[j].z);
						track.TangentX[j] = lhs.x;
						track.TangentT[j] = UnityEngine.Vector3.Dot(lhs, normalized);
						track.TangentN[j] = UnityEngine.Vector3.Dot(lhs, rhs);
						track.NormalX[j] = track.Normals[j].x;
						track.NormalT[j] = UnityEngine.Vector3.Dot(track.Normals[j], normalized);
						track.NormalN[j] = UnityEngine.Vector3.Dot(track.Normals[j], rhs);
					}
				}
			}
			UnityEngine.Vector3 vector5 = path[0];
			UnityEngine.Vector3 vector6 = path[0];
			float num3 = 0f;
			float num4 = 0f;
			foreach (UnityEngine.Vector3 rhs2 in path)
			{
				vector5 = UnityEngine.Vector3.Min(vector5, rhs2);
				vector6 = UnityEngine.Vector3.Max(vector6, rhs2);
			}
			for (int m = 0; m < vertexCount; m++)
			{
				num3 = Mathf.Max(num3, Mathf.Abs(track.Across[m]));
				num4 = Mathf.Max(num4, Mathf.Abs(track.Outward[m]) + Mathf.Abs(track.Along[m]));
			}
			mesh.bounds = new Bounds((vector5 + vector6) * 0.5f, vector6 - vector5 + new UnityEngine.Vector3(num3 * 2f + 0.02f, num4 * 2f + 0.02f, num4 * 2f + 0.02f));
			return track;
		}

		private static void AnimateTrack(Track track, double distance)
		{
			float num = (float)(distance % (double)track.Perimeter);
			for (int i = 0; i < track.Vertices.Length; i++)
			{
				float num2 = Mathf.Repeat(track.Phase[i] - num, track.Perimeter);
				int j;
				for (j = 0; j + 1 < track.Path.Length && num2 > track.Distances[j + 1]; j++)
				{
				}
				UnityEngine.Vector3 vector = track.Path[j];
				UnityEngine.Vector3 vector2 = track.Path[(j + 1) % track.Path.Length];
				UnityEngine.Vector3 normalized = (vector2 - vector).normalized;
				UnityEngine.Vector3 vector3 = UnityEngine.Vector3.Cross(UnityEngine.Vector3.right, normalized);
				float t = (num2 - track.Distances[j]) / (track.Distances[j + 1] - track.Distances[j]);
				track.Vertices[i] = UnityEngine.Vector3.Lerp(vector, vector2, t) + UnityEngine.Vector3.right * track.Across[i] + vector3 * track.Outward[i] + normalized * track.Along[i];
				track.Normals[i] = (UnityEngine.Vector3.right * track.NormalX[i] + normalized * track.NormalT[i] + vector3 * track.NormalN[i]).normalized;
				UnityEngine.Vector3 normalized2 = (UnityEngine.Vector3.right * track.TangentX[i] + normalized * track.TangentT[i] + vector3 * track.TangentN[i]).normalized;
				track.Tangents[i] = new UnityEngine.Vector4(normalized2.x, normalized2.y, normalized2.z, track.Tangents[i].w);
			}
			track.Mesh.vertices = track.Vertices;
			track.Mesh.normals = track.Normals;
			track.Mesh.tangents = track.Tangents;
		}

		private void CreateExhaust()
		{
			Shader shader = GroundRuntimeMaterials.EffectShader();
			if (shader == null)
			{
				Debug.LogWarning("GroundInvasion: no supported exhaust shader.");
				return;
			}
			exhaustTexture = GroundRuntimeMaterials.PuffTexture();
			exhaustMaterial = GroundRuntimeMaterials.Transparent(shader, exhaustTexture, new Color(0.25f, 0.26f, 0.25f, 0.22f), "Ground exhaust");
			Transform transform = NewTransform("EngineExhaust_Runtime", Root, asset.Data.exhaustPosition);
			transform.localRotation = UnityEngine.Quaternion.LookRotation((asset.Data.exhaustDirection.sqrMagnitude > 0.001f) ? asset.Data.exhaustDirection : new UnityEngine.Vector3(0f, 0.35f, -1f));
			exhaust = transform.gameObject.AddComponent<ParticleSystem>();
			exhaust.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = exhaust.main;
			main.loop = true;
			main.playOnAwake = false;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = 64;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.24f);
			main.startColor = Color.white;
			ParticleSystem.EmissionModule emission = exhaust.emission;
			emission.rateOverTime = 0f;
			ParticleSystem.ShapeModule shape = exhaust.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 12f;
			shape.radius = 0.06f;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = exhaust.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.6f));
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = exhaust.colorOverLifetime;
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
			GroundRuntimeMaterials.ConfigurePuff(exhaust);
			ParticleSystemRenderer component = exhaust.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = exhaustMaterial;
			component.shadowCastingMode = ShadowCastingMode.Off;
		}

		public void SetPaused(bool value)
		{
			paused = value;
			if (nativeBackend != null)
			{
				nativeBackend.SetPaused(value);
			}
			else if (!(exhaust == null))
			{
				if (value && exhaust.IsAlive(withChildren: true))
				{
					exhaust.Pause(withChildren: true);
				}
				else if (!value && exhaust.isPaused)
				{
					exhaust.Play(withChildren: true);
				}
			}
		}

		public void Dispose()
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			if (nativeBackend != null)
			{
				nativeBackend.Dispose();
				nativeBackend = null;
				return;
			}
			if (Root != null)
			{
				UnityEngine.Object.Destroy(Root.gameObject);
			}
			foreach (Mesh ownedMesh in ownedMeshes)
			{
				if (ownedMesh != null)
				{
					UnityEngine.Object.Destroy(ownedMesh);
				}
			}
			if (exhaustMaterial != null)
			{
				UnityEngine.Object.Destroy(exhaustMaterial);
			}
			if (exhaustTexture != null)
			{
				UnityEngine.Object.Destroy(exhaustTexture);
			}
			if (asset != null && --asset.References <= 0)
			{
				Cache.Remove(cacheKey);
				Retain(cacheKey, asset);
			}
		}

		// Fix58: reading a model from disk (manifest, meshes, three PNG textures) can stall a frame for up to a
		// second. Placement previews and waves come and go, so the last few released models are kept ready.
		private const int RetainedModels = 8;

		private static readonly List<KeyValuePair<string, Asset>> Retained = new List<KeyValuePair<string, Asset>>();

		private static Asset Revive(string key)
		{
			for (int i = 0; i < Retained.Count; i++)
			{
				if (string.Equals(Retained[i].Key, key, StringComparison.OrdinalIgnoreCase))
				{
					Asset a = Retained[i].Value;
					Retained.RemoveAt(i);
					return a;
				}
			}
			return null;
		}

		private static void Retain(string key, Asset asset)
		{
			if (key == null || asset.Meshes == null)
			{
				DestroyAsset(asset);
				return;
			}
			Retained.Insert(0, new KeyValuePair<string, Asset>(key, asset));
			while (Retained.Count > RetainedModels)
			{
				Asset oldest = Retained[Retained.Count - 1].Value;
				Retained.RemoveAt(Retained.Count - 1);
				DestroyAsset(oldest);
			}
		}

		private static void DestroyAsset(Asset a)
		{
			GroundATVisualDriver.Release(a);
			if (a.Meshes != null)
			{
				Mesh[] meshes = a.Meshes;
				foreach (Mesh mesh in meshes)
				{
					if (mesh != null)
					{
						UnityEngine.Object.Destroy(mesh);
					}
				}
			}
			if (a.Material != null)
			{
				UnityEngine.Object.Destroy(a.Material);
			}
			if (a.Textures == null)
			{
				return;
			}
			Texture2D[] textures = a.Textures;
			foreach (Texture2D texture2D in textures)
			{
				if (texture2D != null)
				{
					UnityEngine.Object.Destroy(texture2D);
				}
			}
		}

		private static void SetTexture(Material material, string name, Texture texture)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, texture);
			}
		}

		internal static bool UnitScale(UnityEngine.Vector3 s)
		{
			return (s - UnityEngine.Vector3.one).sqrMagnitude < 1E-06f;
		}

		private static bool Finite(float v)
		{
			if (!float.IsNaN(v))
			{
				return !float.IsInfinity(v);
			}
			return false;
		}

		private static bool Finite(UnityEngine.Vector3 v)
		{
			if (Finite(v.x) && Finite(v.y))
			{
				return Finite(v.z);
			}
			return false;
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
