namespace WarSkylinesII.Strategic
{
	internal sealed class WorldNewsPauseController
	{
		private float previousSpeed;

		internal bool OwnsPause { get; private set; }

		internal float Open(float speed, bool autoPause)
		{
			if (!autoPause || speed <= 0f)
			{
				return speed;
			}
			previousSpeed = speed;
			OwnsPause = true;
			return 0f;
		}

		internal void Observe(float speed)
		{
			if (OwnsPause && speed != 0f)
			{
				Reset();
			}
		}

		internal float Close(float speed)
		{
			float result = ((OwnsPause && speed == 0f) ? previousSpeed : speed);
			Reset();
			return result;
		}

		internal void Reset()
		{
			OwnsPause = false;
			previousSpeed = 0f;
		}
	}
}
