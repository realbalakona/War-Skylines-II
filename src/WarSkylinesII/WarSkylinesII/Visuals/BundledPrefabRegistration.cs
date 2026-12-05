using System;
using System.Collections.Generic;
using Colossal;
using Colossal.IO.AssetDatabase;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Entities;

namespace WarSkylinesII.Visuals
{
	internal static class BundledPrefabRegistration
	{
		private static bool subscribed;

		private static readonly string[,] Assets = new string[40, 2]
		{
			{ "fab500umpkws2", "539fa7a17924e05240827f062861b7ed" },
			{ "kh101ws2", "e91c56185ea0f5f80508dc713eb530cf" },
			{ "2k22tunguskaws2", "f115ff13497e1ed370ae1d3e460bced3" },
			{ "96K6Pantsir", "a4261e09e858ecb33925858265dbd0a9" },
			{ "A-10 Warthog (copy) (copy)", "bbec3bf2a65b53ce4018001cb43b652b" },
			{ "M1A2Abrams", "af8ae33f38625709d83c8990e4b6229c" },
			{ "T90A", "99921136317919721f1ce2666fb988f1" },
			{ "2S19MstaS", "51e1c8da3b6c028119e4ffbf6836f609" },
			{ "2S43Malva", "0a9cd0aa7180f2f526f9c471ad4c2630" },
			{ "BMP3", "759aa9a9ac1a3db6a945c49b6678743e" },
			{ "BTR82A", "24e995738e2c149d1a7ae9120e2cdf7c" },
			{ "M2A3Bradley", "49b0075662a7cffdb1e8511981ce769a" },
			{ "PzH2000", "de43beaa1088b98792d264329595b03a" },
			{ "avengerws2", "37e35e2297151407661f578dda80bbbf" },
			{ "barak8ws2", "45dc5f0ba96256d00e172c0efa08a954" },
			{ "cramws2", "993c37d34c3199080082746dabce5be0" },
			{ "gepardnewws2", "a289bb9fb28d6100334ed9bab8f95dac" },
			{ "gepardws2", "269f6be88aef4fbb2ce16b4b75ae0f5f" },
			{ "giraffeambws2", "8220714eac233d4caf34ca502759e1a7" },
			{ "iristslmws2", "599a89e89d6d134c26d200f5d5036e0c" },
			{ "irondomews2", "0ad21217d5f4e1bf80b186dabfc362ae" },
			{ "k30bihows2", "e3903ada07dae29063e4757516ac1ccb" },
			{ "mim104missile", "3042c07db1d793eed150063ec607cb00" },
			{ "msamws2", "3619f0acb224aafe915a5297e482242e" },
			{ "nasams3ws2", "712fc441b209c743cd3039d5c218973e" },
			{ "patriotm901ws2", "829d90302a7cfb4e0ddcc43c29adf8a8" },
			{ "pgz90ws2", "b2d0c0a0e425a6fb9b6d378d7719182f" },
			{ "radarstationaryws2", "f3659d0b8dc889dcffdfdcd7dabb9e0a" },
			{ "Rafalews2", "e59ab4dc00b7b28ec802f155ca4efd8f" },
			{ "rgm90halbardws2", "af1e9ceb0ce5f401649cc97957ae7b53" },
			{ "shahed136ws2", "96a61119b59000eada3ebf7c3d1e4db0" },
			{ "shahed238ws2", "3e75c158d766188bfde9a42a2ce7cc09" },
			{ "shikaws2", "ded2780bce8a25aec8037f5c6802fd2a" },
			{ "skyknightws2", "1be2e131d46c1088ef9fb3fe1cec5712" },
			{ "skyranger30ws2", "d22b7608ba3faff7e9e96473f97739b5" },
			{ "skysonicws2", "861975a32b5b5f51ffc21835ebade963" },
			{ "thaadws2", "af94730bd63c6531b61825a647f2e41c" },
			{ "trml4dws2", "1b5273095dd1e99ba06b913fcca10f5e" },
			{ "type93ws2", "8e276ca4def3d2ca5ade0e9199520b8b" },
			{ "zu23ws2", "12986eb5dc9cd0d6ef56b86500feecc8" }
		};

		internal static void Start()
		{
			if (!subscribed)
			{
				subscribed = true;
				GameManager.instance.onGamePreload += BeforeLoad;
				Register("mod-load");
			}
		}

		internal static void Stop()
		{
			if (subscribed)
			{
				GameManager.instance.onGamePreload -= BeforeLoad;
				subscribed = false;
			}
		}

		private static void BeforeLoad(Purpose purpose, GameMode mode)
		{
			Register("before-deserialize");
		}

		private static void Register(string phase)
		{
			try
			{
				World defaultGameObjectInjectionWorld = World.DefaultGameObjectInjectionWorld;
				if (defaultGameObjectInjectionWorld == null || !defaultGameObjectInjectionWorld.IsCreated)
				{
					return;
				}
				PrefabSystem orCreateSystemManaged = defaultGameObjectInjectionWorld.GetOrCreateSystemManaged<PrefabSystem>();
				Dictionary<string, PrefabAsset> dictionary = null;
				int num = 0;
				int num2 = 0;
				int num3 = 0;
				for (int i = 0; i < Assets.GetLength(0); i++)
				{
					string text = Assets[i, 0];
					PrefabAsset asset = null;
					if (!string.IsNullOrEmpty(Assets[i, 1]))
					{
						AssetDatabase.global.TryGetAsset(Colossal.Hash128.Parse(Assets[i, 1]), out asset);
					}
					if (asset == null)
					{
						if (dictionary == null)
						{
							dictionary = new Dictionary<string, PrefabAsset>(StringComparer.OrdinalIgnoreCase);
							foreach (PrefabAsset asset2 in AssetDatabase.global.GetAssets<PrefabAsset>())
							{
								if (!asset2.isBuiltin)
								{
									dictionary[asset2.name] = asset2;
								}
							}
						}
						dictionary.TryGetValue(text, out asset);
					}
					if (asset == null)
					{
						num3++;
						WarLog.Warn("BUNDLED PREFAB ASSET MISSING: " + text + " cid=" + Assets[i, 1] + " phase=" + phase);
						continue;
					}
					try
					{
						PrefabBase prefabBase = asset.Load<PrefabBase>(Array.Empty<IAssetDatabase>());
						if (prefabBase == null)
						{
							num3++;
							continue;
						}
						ExternalStaticPrefabUtility.RememberBundledPrefab(orCreateSystemManaged, prefabBase);
						if (orCreateSystemManaged.TryGetEntity(prefabBase, out var entity) && defaultGameObjectInjectionWorld.EntityManager.Exists(entity))
						{
							num++;
						}
						else if (orCreateSystemManaged.AddPrefab(prefabBase))
						{
							num2++;
							WarLog.Info("BUNDLED PREFAB REGISTERED: " + text + " asset=" + asset.uri);
						}
						else
						{
							num3++;
							WarLog.Warn("BUNDLED PREFAB REGISTRATION REFUSED: " + text + " asset=" + asset.uri);
						}
					}
					catch (Exception ex)
					{
						num3++;
						WarLog.Warn("BUNDLED PREFAB LOAD FAILED: " + text + " " + ex.Message);
					}
				}
				WarLog.Info("BUNDLED PREFAB REGISTRATION: phase=" + phase + " ready=" + num + " added=" + num2 + " missing=" + num3 + ". Registration only runs at load boundaries.");
			}
			catch (Exception ex2)
			{
				WarLog.Warn("BUNDLED PREFAB REGISTRATION FAILED: " + ex2);
			}
		}
	}
}
