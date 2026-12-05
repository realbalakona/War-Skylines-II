using System.Runtime.CompilerServices;
using Colossal.UI.Binding;
using Game.Simulation;
using Game.UI;
using UnityEngine;
using UnityEngine.Scripting;

namespace WarSkylinesII.GroundIntegration
{
	[CompilerGenerated]
	public sealed class GroundInvasionUISystem : UISystemBase
	{
		private GroundInvasionSystem ground;

		private SimulationSystem simulation;

		private GetterValueBinding<string> binding;

		private string json = "{\"ready\":false}";

		private float nextPublish;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			ground = World.GetOrCreateSystemManaged<GroundInvasionSystem>();
			simulation = World.GetOrCreateSystemManaged<SimulationSystem>();
			binding = new GetterValueBinding<string>("WarSkylinesII", "GroundState", () => json);
			AddBinding(binding);
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundStartWave", (int _) =>
			{
				ground.RequestWave();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundAutomatic", (int v) =>
			{
				ground.SetAutomatic(v != 0);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundPause", (int v) =>
			{
				ground.SetPaused(v != 0);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundClear", (int _) =>
			{
				ground.ClearWave();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundFocus", (int _) =>
			{
				ground.FocusWave();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundDefense", (int v) =>
			{
				ground.RequestDefense(v);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundAnimated", (int v) =>
			{
				ground.SetAnimatedModels(v != 0);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundPlacementRotate", (int v) =>
			{
				World.GetOrCreateSystemManaged<GroundDefensePlacementTool>().Rotate(v);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "GroundPlacementCancel", (int _) =>
			{
				World.GetOrCreateSystemManaged<GroundDefensePlacementTool>().Cancel();
			}));
		}

		[Preserve]
		protected override void OnUpdate()
		{
			ground.ObserveCityAndPause(simulation.selectedSpeed <= 0f);
			if (!(UnityEngine.Time.realtimeSinceStartup < nextPublish))
			{
				nextPublish = UnityEngine.Time.realtimeSinceStartup + 0.25f;
				string text = GroundInvasionSystem.GroundCommandsNative.Json(JsonUtility.ToJson(ground.GetStatus()), ground);
				if (text != json)
				{
					json = text;
					binding.Update();
				}
			}
		}

		[Preserve]
		public GroundInvasionUISystem()
		{
		}
	}
}
