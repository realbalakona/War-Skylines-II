namespace GroundInvasion
{
	public sealed class InvasionWaveResult
	{
		public InvasionWaveOutcome Outcome { get; internal set; }

		public int Spawned { get; internal set; }

		public int Arrived { get; internal set; }

		public int Destroyed { get; internal set; }

		public int Blocked { get; internal set; }

		public int TimedOut { get; internal set; }

		public int Cancelled { get; internal set; }

		public float DurationSeconds { get; internal set; }
	}
}
