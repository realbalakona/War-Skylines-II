namespace GroundInvasion
{
	public sealed class GroundArmorProfile
	{
		public string Model;

		public float Front;

		public float Side;

		public float Rear;

		public float Roof;

		public float Floor;

		public float TurretFactor;

		public bool Wheeled;

		public bool EngineForward;

		public static GroundArmorProfile Create(string model, ArmorClass armor)
		{
			GroundArmorProfile groundArmorProfile = new GroundArmorProfile
			{
				Model = model,
				Front = 28f,
				Side = 18f,
				Rear = 15f,
				Roof = 10f,
				Floor = 8f,
				TurretFactor = 1f
			};
			switch (model)
			{
			case "M1A2Abrams":
				groundArmorProfile.Front = 820f;
				groundArmorProfile.Side = 230f;
				groundArmorProfile.Rear = 100f;
				groundArmorProfile.Roof = 65f;
				groundArmorProfile.Floor = 45f;
				groundArmorProfile.TurretFactor = 1.2f;
				break;
			case "T90A":
				groundArmorProfile.Front = 760f;
				groundArmorProfile.Side = 210f;
				groundArmorProfile.Rear = 95f;
				groundArmorProfile.Roof = 55f;
				groundArmorProfile.Floor = 40f;
				groundArmorProfile.TurretFactor = 1.15f;
				break;
			case "M2A3Bradley":
				groundArmorProfile.Front = 100f;
				groundArmorProfile.Side = 60f;
				groundArmorProfile.Rear = 35f;
				groundArmorProfile.Roof = 28f;
				groundArmorProfile.Floor = 20f;
				groundArmorProfile.EngineForward = true;
				break;
			case "BMP3":
				groundArmorProfile.Front = 70f;
				groundArmorProfile.Side = 30f;
				groundArmorProfile.Rear = 25f;
				groundArmorProfile.Roof = 20f;
				groundArmorProfile.Floor = 15f;
				break;
			case "BTR82A":
				groundArmorProfile.Front = 32f;
				groundArmorProfile.Side = 18f;
				groundArmorProfile.Rear = 16f;
				groundArmorProfile.Roof = 12f;
				groundArmorProfile.Floor = 10f;
				groundArmorProfile.Wheeled = true;
				break;
			case "M1134ATGM":
				groundArmorProfile.Front = 65f;
				groundArmorProfile.Side = 42f;
				groundArmorProfile.Rear = 30f;
				groundArmorProfile.Roof = 22f;
				groundArmorProfile.Floor = 18f;
				groundArmorProfile.Wheeled = true;
				groundArmorProfile.EngineForward = true;
				break;
			case "M1167TOW":
				groundArmorProfile.Front = 14f;
				groundArmorProfile.Side = 10f;
				groundArmorProfile.Rear = 10f;
				groundArmorProfile.Roof = 8f;
				groundArmorProfile.Floor = 6f;
				groundArmorProfile.Wheeled = true;
				groundArmorProfile.EngineForward = true;
				break;
			case "StationaryTOW":
				groundArmorProfile.Front = (groundArmorProfile.Side = (groundArmorProfile.Rear = (groundArmorProfile.Roof = (groundArmorProfile.Floor = 2f))));
				break;
			default:
				if (armor == ArmorClass.Heavy)
				{
					groundArmorProfile.Front = 780f;
					groundArmorProfile.Side = 210f;
					groundArmorProfile.Rear = 100f;
					groundArmorProfile.Roof = 55f;
					groundArmorProfile.Floor = 40f;
				}
				break;
			}
			return groundArmorProfile;
		}

		public float Plate(HitFace face, HitPart part, float localHeight)
		{
			float num = face switch
			{
				HitFace.Bottom => Floor, 
				HitFace.Top => Roof, 
				HitFace.Rear => Rear, 
				HitFace.Front => Front, 
				_ => Side, 
			};
			if (part == HitPart.Turret)
			{
				num *= TurretFactor;
			}
			if (face == HitFace.Front && part == HitPart.Hull && localHeight < -0.3f)
			{
				num *= 0.78f;
			}
			return num;
		}
	}
}
