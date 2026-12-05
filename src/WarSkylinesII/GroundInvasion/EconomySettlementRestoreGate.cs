using System.IO;

namespace GroundInvasion
{
	public sealed class EconomySettlementRestoreGate
	{
		public bool Restored { get; private set; }

		public bool TryRestore(EconomySettlementSnapshot snapshot, out long pending, out int applications)
		{
			pending = 0L;
			applications = 0;
			if (Restored)
			{
				return false;
			}
			if (!snapshot.Valid)
			{
				throw new InvalidDataException("Invalid military settlement restore.");
			}
			pending = snapshot.Pending;
			applications = snapshot.Applications;
			Restored = true;
			return true;
		}
	}
}
