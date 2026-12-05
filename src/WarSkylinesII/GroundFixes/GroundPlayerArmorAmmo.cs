using GroundInvasion;
using static GroundInvasion.GroundATAmmoRuntime;

namespace GroundInvasion
{
    static partial class GroundATAmmoRuntime
    {
        // Embedded in GroundATAmmoRuntime; preserve the T-90's existing finite guided-round pool and resupply path.
        internal static class GroundPlayerArmorAmmo
        {
            public static GroundVehicle Register(GroundVehicle v, string model)
            {
                if (v == null || v.Team != GroundTeam.Defender || model != "T90A")
                    return null;
                if (GroundATAmmoRuntime.State(v) == null)
                    GroundATAmmoRuntime.States.Add(v, new GroundATAmmoState { Kind = 5, Capacity = 4 });
                return v;
            }
        }
    }
}
