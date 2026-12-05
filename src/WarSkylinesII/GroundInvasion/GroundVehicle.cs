using System;
using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundVehicle
	{
		public int Id { get; private set; }

		public MountPose Mount { get; private set; }

		public WeaponDefinition Definition { get; private set; }

		public WeaponController Weapon { get; private set; }

		public ArmorClass Armor { get; private set; }

		public float Health { get; private set; }

		public bool MobilityDisabled { get; private set; }

		public WeaponFrame Frame { get; internal set; }

		public TargetKinematics Target { get; set; }

		public bool Trigger { get; set; }

		public GroundTeam Team { get; set; }

		public List<VehicleHitbox> Hitboxes { get; private set; }

		public GroundVehicle(int id, MountPose mount, WeaponDefinition definition, ArmorClass armor)
		{
			if (id <= 0)
			{
				throw new ArgumentOutOfRangeException("id");
			}
			if (mount == null)
			{
				throw new ArgumentNullException("mount");
			}
			if (definition == null)
			{
				throw new ArgumentNullException("definition");
			}
			definition.Validate();
			Id = id;
			Mount = mount;
			Definition = definition;
			Armor = armor;
			Health = 100f;
			Weapon = new WeaponController(definition);
			Hitboxes = new List<VehicleHitbox>();
		}

		public void RestoreCondition(float health, bool mobilityDisabled)
		{
			if (float.IsNaN(health) || float.IsInfinity(health))
			{
				throw new ArgumentOutOfRangeException("health");
			}
			Health = Math.Max(0f, Math.Min(100f, health));
			MobilityDisabled = mobilityDisabled;
		}

		internal float ApplyHit(HitResult hit, float strength)
		{
			float num;
			if (Armor != ArmorClass.Heavy)
			{
				num = ((hit.Face == HitFace.Front) ? 50f : 100f);
			}
			else
			{
				num = ((hit.Face == HitFace.Front) ? 20f : 50f);
			}
			float health = Health;
			Health = Math.Max(0f, Health - num * strength);
			if (Health < health && hit.Part == HitPart.Track)
			{
				MobilityDisabled = true;
			}
			return health - Health;
		}
	}
}
