using System;
using Colossal.Serialization.Entities;
using Unity.Entities;
using WarSkylinesII.Core;

namespace WarSkylinesII.UI
{
	public struct WarAudioPreferences : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Master;

		public int Combat;

		public int Interface;

		public int Engines;

		public static WarAudioPreferences Default => new WarAudioPreferences
		{
			Master = 100,
			Combat = 100,
			Interface = 100,
			Engines = 100
		};

		public void Serialize<T>(T w) where T : IWriter
		{
			int master = Master;
			w.Write(master);
			int combat = Combat;
			w.Write(combat);
			int value = Interface;
			w.Write(value);
			int engines = Engines;
			w.Write(engines);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			ref int master = ref Master;
			r.Read(out master);
			ref int combat = ref Combat;
			r.Read(out combat);
			ref int value = ref Interface;
			r.Read(out value);
			ref int engines = ref Engines;
			r.Read(out engines);
			Master = Clamp(Master);
			Combat = Clamp(Combat);
			Interface = Clamp(Interface);
			Engines = Clamp(Engines);
		}

		internal static int Clamp(int v)
		{
			return Math.Max(0, Math.Min(100, v));
		}

		internal void Apply()
		{
			WarRuntimeSettings.AudioMaster = (float)Clamp(Master) / 100f;
			WarRuntimeSettings.AudioCombat = (float)Clamp(Combat) / 100f;
			WarRuntimeSettings.AudioInterface = (float)Clamp(Interface) / 100f;
			WarRuntimeSettings.AudioEngines = (float)Clamp(Engines) / 100f;
		}
	}
}
