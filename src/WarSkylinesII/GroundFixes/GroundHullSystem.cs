using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
    // Fix57 combat model: armor zones with separate values against kinetic (KE) and shaped-charge (CE) rounds,
    // reactive armor tiles, range falloff, and an internal layout (crew, ammunition, fuel, engine, gun) that a
    // penetrating round and its spall pass through. Fires, cook-offs, crew losses and bail-outs follow from what
    // was hit instead of from a health pool. Health is kept as a 0-100 "combat condition" for the rest of the mod.
    public enum HullZone { TurretFront, Mantlet, TurretSide, TurretRear, TurretRoof, HullUpperFront, HullLowerFront, HullSideFront, HullSide, HullSideLower, HullRear, HullRoof, HullFloor }

    public enum HullComponentKind { Driver, Gunner, Commander, Loader, Troops, Ammunition, Fuel, Engine, Transmission, Breech, TurretDrive, Optics, Launcher }

    // How stored ammunition reacts when it ignites.
    public enum AmmoReaction { None, Catastrophic, Vented, Burns }

    public enum RoundClass { KineticEnergy, ShapedCharge, TandemCharge, TopAttack, HighExplosive, SmallArms }

    public sealed class HullComponentSpec
    {
        public HullComponentKind Kind;
        public bool InTurret;
        public Vector3 Position; // normalized to the hull (or turret) hitbox half extents: x right, y up, z forward
        public float Radius;     // metres
        public AmmoReaction Reaction;
        public float Volatility = 1f; // scales ammunition/fuel ignition chance
        public bool CrewCompartment = true; // false: engine bay or outside (fire there does not reach the crew at once)
        public string Name;
    }

    public sealed class HullZoneArmor
    {
        public float KE, CE;
        public float EraKE, EraCE; // extra protection while a reactive tile covers the spot
        public int EraTiles;
        public HullZoneArmor(float ke, float ce, float eraKe = 0, float eraCe = 0, int tiles = 0) { KE = ke; CE = ce; EraKE = eraKe; EraCE = eraCe; EraTiles = tiles; }
    }

    public sealed class HullDesign
    {
        public string Model;
        public readonly Dictionary<HullZone, HullZoneArmor> Zones = new Dictionary<HullZone, HullZoneArmor>();
        public readonly List<HullComponentSpec> Components = new List<HullComponentSpec>();
        public float FireSuppression;   // chance the automatic system puts out a crew-compartment fire
        public float EngineExtinguisher = .5f;
        public bool Tank;               // a tank crew abandons when reduced to one man
        public HullZoneArmor Zone(HullZone z)
        {
            HullZoneArmor a;
            if (Zones.TryGetValue(z, out a)) return a;
            switch (z)
            {
                case HullZone.Mantlet: return Zone(HullZone.TurretFront);
                case HullZone.HullSideFront: return Zone(HullZone.HullSide);
                case HullZone.HullSideLower: return Zone(HullZone.HullSide);
                case HullZone.HullLowerFront: return Zone(HullZone.HullUpperFront);
                case HullZone.TurretRoof: return Zone(HullZone.HullRoof);
                case HullZone.TurretRear: return Zone(HullZone.HullRear);
                case HullZone.TurretSide: return Zone(HullZone.HullSide);
                case HullZone.TurretFront: return Zone(HullZone.HullUpperFront);
                default: return new HullZoneArmor(10, 10);
            }
        }
        HullDesign Add(HullZone z, float ke, float ce, float eraKe = 0, float eraCe = 0, int tiles = 0) { Zones[z] = new HullZoneArmor(ke, ce, eraKe, eraCe, tiles); return this; }
        HullDesign Part(HullComponentKind k, bool turret, float x, float y, float z, float r, AmmoReaction reaction = AmmoReaction.None, float volatility = 1f, bool crewCompartment = true, string name = null)
        {
            Components.Add(new HullComponentSpec { Kind = k, InTurret = turret, Position = new Vector3(x, y, z), Radius = r, Reaction = reaction, Volatility = volatility, CrewCompartment = crewCompartment, Name = name ?? k.ToString() });
            return this;
        }

        static readonly Dictionary<string, HullDesign> Cache = new Dictionary<string, HullDesign>();

        public static HullDesign For(string model, ArmorClass armor)
        {
            string key = (model ?? "") + "|" + armor;
            HullDesign d;
            lock (Cache)
            {
                if (!Cache.TryGetValue(key, out d)) { d = Build(model, armor); Cache[key] = d; }
            }
            return d;
        }

        // Values are RHA-equivalent millimetres for a hit square to the zone's face; they already include the
        // plate's own slope. Sources: open estimates for T-90A (Kontakt-5), M1A2 SEP, BMP-3, M2A3, BTR-82A.
        static HullDesign Build(string model, ArmorClass armor)
        {
            var d = new HullDesign { Model = model };
            switch (model)
            {
                case "T90A":
                    d.Tank = true; d.FireSuppression = .6f;
                    d.Add(HullZone.TurretFront, 600, 800, 230, 450, 12).Add(HullZone.Mantlet, 300, 350).Add(HullZone.TurretSide, 240, 300)
                     .Add(HullZone.TurretRear, 70, 70).Add(HullZone.TurretRoof, 45, 45, 0, 200, 4)
                     .Add(HullZone.HullUpperFront, 520, 640, 230, 450, 10).Add(HullZone.HullLowerFront, 260, 300)
                     .Add(HullZone.HullSideFront, 80, 90, 0, 250, 6).Add(HullZone.HullSide, 80, 90).Add(HullZone.HullSideLower, 70, 70)
                     .Add(HullZone.HullRear, 45, 45).Add(HullZone.HullRoof, 40, 40).Add(HullZone.HullFloor, 20, 20);
                    d.Part(HullComponentKind.Driver, false, 0, -.1f, .72f, .45f)
                     .Part(HullComponentKind.Fuel, false, -.62f, -.1f, .7f, .45f, name: "front fuel tank")
                     .Part(HullComponentKind.Ammunition, false, .6f, -.1f, .64f, .38f, AmmoReaction.Catastrophic, 1f, name: "front rack")
                     .Part(HullComponentKind.Ammunition, false, 0, -.65f, .05f, .75f, AmmoReaction.Catastrophic, .8f, name: "autoloader carousel")
                     .Part(HullComponentKind.Ammunition, false, -.75f, -.05f, 0, .35f, AmmoReaction.Catastrophic, 1f, name: "hull rack")
                     .Part(HullComponentKind.Engine, false, 0, -.1f, -.65f, .75f, crewCompartment: false)
                     .Part(HullComponentKind.Transmission, false, 0, -.3f, -.92f, .5f, crewCompartment: false)
                     .Part(HullComponentKind.Fuel, false, .7f, .2f, -.45f, .35f, crewCompartment: false, name: "rear fuel tank")
                     .Part(HullComponentKind.Breech, true, 0, 0, .1f, .4f)
                     .Part(HullComponentKind.Gunner, true, -.45f, -1.1f, .15f, .4f)
                     .Part(HullComponentKind.Commander, true, .45f, -1.1f, 0, .4f)
                     .Part(HullComponentKind.Optics, true, -.45f, .6f, .55f, .25f, crewCompartment: false)
                     .Part(HullComponentKind.TurretDrive, true, 0, -.8f, -.2f, .5f);
                    break;
                case "M1A2Abrams":
                    d.Tank = true; d.FireSuppression = .7f;
                    d.Add(HullZone.TurretFront, 900, 1300).Add(HullZone.Mantlet, 400, 550).Add(HullZone.TurretSide, 300, 500)
                     .Add(HullZone.TurretRear, 80, 120).Add(HullZone.TurretRoof, 50, 50)
                     .Add(HullZone.HullUpperFront, 560, 700).Add(HullZone.HullLowerFront, 580, 750)
                     .Add(HullZone.HullSideFront, 120, 200).Add(HullZone.HullSide, 70, 90).Add(HullZone.HullSideLower, 70, 70)
                     .Add(HullZone.HullRear, 50, 50).Add(HullZone.HullRoof, 40, 40).Add(HullZone.HullFloor, 30, 30);
                    d.Part(HullComponentKind.Driver, false, 0, -.1f, .75f, .45f)
                     .Part(HullComponentKind.Fuel, false, -.62f, -.15f, .72f, .4f, name: "front fuel tank")
                     .Part(HullComponentKind.Fuel, false, .62f, -.15f, .72f, .4f, name: "front fuel tank")
                     .Part(HullComponentKind.Ammunition, false, 0, -.2f, -.3f, .45f, AmmoReaction.Catastrophic, .35f, name: "hull ammunition compartment")
                     .Part(HullComponentKind.Engine, false, 0, -.1f, -.68f, .75f, crewCompartment: false)
                     .Part(HullComponentKind.Transmission, false, 0, -.3f, -.92f, .5f, crewCompartment: false)
                     .Part(HullComponentKind.Fuel, false, -.75f, 0, -.35f, .35f, crewCompartment: false, name: "rear fuel tank")
                     .Part(HullComponentKind.Fuel, false, .75f, 0, -.35f, .35f, crewCompartment: false, name: "rear fuel tank")
                     .Part(HullComponentKind.Breech, true, 0, 0, .15f, .4f)
                     .Part(HullComponentKind.Gunner, true, .4f, -1.1f, .25f, .38f)
                     .Part(HullComponentKind.Commander, true, .45f, -.9f, -.15f, .4f)
                     .Part(HullComponentKind.Loader, true, -.45f, -1f, .05f, .4f)
                     .Part(HullComponentKind.Ammunition, true, 0, 0, -.8f, .55f, AmmoReaction.Vented, 1f, crewCompartment: false, name: "turret bustle")
                     .Part(HullComponentKind.Optics, true, .4f, .6f, .6f, .25f, crewCompartment: false)
                     .Part(HullComponentKind.TurretDrive, true, 0, -.8f, -.2f, .5f);
                    break;
                case "BMP3":
                    d.FireSuppression = .3f;
                    d.Add(HullZone.TurretFront, 50, 50).Add(HullZone.Mantlet, 35, 35).Add(HullZone.TurretSide, 25, 25).Add(HullZone.TurretRear, 20, 20).Add(HullZone.TurretRoof, 15, 15)
                     .Add(HullZone.HullUpperFront, 60, 60).Add(HullZone.HullLowerFront, 45, 45).Add(HullZone.HullSide, 22, 22).Add(HullZone.HullSideLower, 20, 20)
                     .Add(HullZone.HullRear, 15, 15).Add(HullZone.HullRoof, 15, 15).Add(HullZone.HullFloor, 10, 10);
                    d.Part(HullComponentKind.Driver, false, 0, -.1f, .78f, .4f)
                     .Part(HullComponentKind.Fuel, false, 0, -.55f, .92f, .4f, name: "bow fuel tank")
                     .Part(HullComponentKind.Ammunition, false, 0, -.55f, .15f, .6f, AmmoReaction.Catastrophic, 1f, name: "100 mm carousel")
                     .Part(HullComponentKind.Troops, false, 0, 0, -.45f, .65f)
                     .Part(HullComponentKind.Engine, false, 0, -.2f, -.8f, .55f, crewCompartment: false)
                     .Part(HullComponentKind.Breech, true, 0, 0, .1f, .35f)
                     .Part(HullComponentKind.Gunner, true, -.4f, -1.1f, .1f, .35f)
                     .Part(HullComponentKind.Commander, true, .4f, -1.1f, .1f, .35f)
                     .Part(HullComponentKind.Optics, true, 0, .6f, .6f, .2f, crewCompartment: false)
                     .Part(HullComponentKind.TurretDrive, true, 0, -.8f, 0, .4f);
                    break;
                case "M2A3Bradley":
                    d.FireSuppression = .5f;
                    d.Add(HullZone.TurretFront, 60, 60).Add(HullZone.Mantlet, 40, 40).Add(HullZone.TurretSide, 35, 35).Add(HullZone.TurretRear, 25, 25).Add(HullZone.TurretRoof, 20, 20)
                     .Add(HullZone.HullUpperFront, 65, 65).Add(HullZone.HullLowerFront, 55, 55).Add(HullZone.HullSide, 45, 50).Add(HullZone.HullSideLower, 35, 35)
                     .Add(HullZone.HullRear, 30, 30).Add(HullZone.HullRoof, 20, 20).Add(HullZone.HullFloor, 15, 15);
                    d.Part(HullComponentKind.Driver, false, -.5f, 0, .75f, .38f)
                     .Part(HullComponentKind.Engine, false, .45f, -.1f, .7f, .55f, crewCompartment: false)
                     .Part(HullComponentKind.Transmission, false, .3f, -.4f, .9f, .35f, crewCompartment: false)
                     .Part(HullComponentKind.Troops, false, 0, 0, -.5f, .7f)
                     .Part(HullComponentKind.Ammunition, false, .6f, -.1f, -.2f, .35f, AmmoReaction.Catastrophic, .6f, name: "TOW reloads")
                     .Part(HullComponentKind.Fuel, false, -.7f, -.3f, -.75f, .35f, name: "fuel cell")
                     .Part(HullComponentKind.Fuel, false, .7f, -.3f, -.75f, .35f, name: "fuel cell")
                     .Part(HullComponentKind.Breech, true, 0, 0, .25f, .3f)
                     .Part(HullComponentKind.Gunner, true, -.4f, -1.1f, .1f, .35f)
                     .Part(HullComponentKind.Commander, true, .4f, -1.1f, 0, .35f)
                     .Part(HullComponentKind.Ammunition, true, 0, -.8f, -.1f, .4f, AmmoReaction.Burns, 1f, name: "25 mm ready boxes")
                     .Part(HullComponentKind.Launcher, true, -.9f, .2f, 0, .3f, crewCompartment: false, name: "TOW launcher")
                     .Part(HullComponentKind.Optics, true, .3f, .6f, .6f, .2f, crewCompartment: false)
                     .Part(HullComponentKind.TurretDrive, true, 0, -.8f, 0, .4f);
                    break;
                case "BTR82A":
                    d.FireSuppression = .2f;
                    d.Add(HullZone.TurretFront, 14, 14).Add(HullZone.Mantlet, 12, 12).Add(HullZone.TurretSide, 10, 10).Add(HullZone.TurretRear, 8, 8).Add(HullZone.TurretRoof, 7, 7)
                     .Add(HullZone.HullUpperFront, 20, 20).Add(HullZone.HullLowerFront, 12, 12).Add(HullZone.HullSide, 9, 9).Add(HullZone.HullSideLower, 9, 9)
                     .Add(HullZone.HullRear, 7, 7).Add(HullZone.HullRoof, 7, 7).Add(HullZone.HullFloor, 7, 7);
                    d.Part(HullComponentKind.Driver, false, -.35f, 0, .8f, .35f)
                     .Part(HullComponentKind.Commander, false, .35f, 0, .8f, .35f)
                     .Part(HullComponentKind.Troops, false, 0, 0, 0, .7f)
                     .Part(HullComponentKind.Engine, false, 0, -.1f, -.75f, .55f, crewCompartment: false)
                     .Part(HullComponentKind.Fuel, false, -.75f, -.2f, -.3f, .35f, name: "fuel tank")
                     .Part(HullComponentKind.Fuel, false, .75f, -.2f, -.3f, .35f, name: "fuel tank")
                     .Part(HullComponentKind.Gunner, true, 0, -1.2f, 0, .35f)
                     .Part(HullComponentKind.Ammunition, true, 0, -.3f, -.4f, .3f, AmmoReaction.Burns, 1f, name: "30 mm ammunition")
                     .Part(HullComponentKind.Breech, true, 0, 0, .3f, .25f)
                     .Part(HullComponentKind.Optics, true, 0, .5f, .5f, .2f, crewCompartment: false);
                    break;
                case "2S19MstaS":
                case "PzH2000":
                    bool pzh = model == "PzH2000";
                    d.FireSuppression = pzh ? .6f : .4f;
                    d.Add(HullZone.TurretFront, 30, 30).Add(HullZone.TurretSide, 15, 15).Add(HullZone.TurretRear, 15, 15).Add(HullZone.TurretRoof, pzh ? 25 : 15, pzh ? 25 : 15)
                     .Add(HullZone.HullUpperFront, 40, 40).Add(HullZone.HullLowerFront, 30, 30).Add(HullZone.HullSide, 20, 20)
                     .Add(HullZone.HullRear, 15, 15).Add(HullZone.HullRoof, 15, 15).Add(HullZone.HullFloor, 15, 15);
                    d.Part(HullComponentKind.Driver, false, pzh ? -.5f : 0, -.1f, .8f, .4f)
                     .Part(HullComponentKind.Engine, false, pzh ? .4f : 0, -.1f, pzh ? .7f : -.7f, .7f, crewCompartment: false)
                     .Part(HullComponentKind.Fuel, false, -.65f, -.1f, pzh ? -.2f : .65f, .4f, name: "fuel tank")
                     .Part(HullComponentKind.Ammunition, false, 0, -.3f, pzh ? -.5f : .2f, .65f, AmmoReaction.Catastrophic, 1f, name: pzh ? "magazine" : "charges")
                     .Part(HullComponentKind.Breech, true, 0, 0, .2f, .45f)
                     .Part(HullComponentKind.Commander, true, .5f, -1f, .2f, .4f)
                     .Part(HullComponentKind.Gunner, true, -.5f, -1f, .2f, .4f)
                     .Part(HullComponentKind.Loader, true, 0, -1.1f, -.2f, .4f)
                     .Part(HullComponentKind.Ammunition, true, 0, 0, -.7f, .6f, AmmoReaction.Catastrophic, 1f, name: "turret rounds")
                     .Part(HullComponentKind.TurretDrive, true, 0, -.8f, 0, .5f);
                    break;
                case "M1134ATGM":
                    d.FireSuppression = .5f;
                    d.Add(HullZone.TurretFront, 25, 25).Add(HullZone.HullUpperFront, 30, 30).Add(HullZone.HullSide, 25, 25).Add(HullZone.HullRear, 20, 20).Add(HullZone.HullRoof, 15, 15).Add(HullZone.HullFloor, 15, 15);
                    d.Part(HullComponentKind.Driver, false, -.5f, 0, .8f, .38f)
                     .Part(HullComponentKind.Engine, false, .45f, -.1f, .75f, .5f, crewCompartment: false)
                     .Part(HullComponentKind.Gunner, false, 0, .2f, .3f, .4f)
                     .Part(HullComponentKind.Commander, false, 0, .2f, -.1f, .4f)
                     .Part(HullComponentKind.Launcher, false, 0, .8f, -.2f, .45f, crewCompartment: false, name: "TOW launcher")
                     .Part(HullComponentKind.Ammunition, false, .5f, 0, -.5f, .4f, AmmoReaction.Burns, .7f, name: "missile stowage")
                     .Part(HullComponentKind.Fuel, false, -.7f, -.3f, -.6f, .35f, name: "fuel tank");
                    break;
                case "M1167TOW":
                    d.Add(HullZone.HullUpperFront, 8, 8).Add(HullZone.HullSide, 8, 8).Add(HullZone.HullRear, 8, 8).Add(HullZone.HullRoof, 6, 6).Add(HullZone.HullFloor, 6, 6);
                    d.Part(HullComponentKind.Driver, false, -.4f, 0, .2f, .4f)
                     .Part(HullComponentKind.Gunner, false, 0, .5f, -.2f, .4f)
                     .Part(HullComponentKind.Engine, false, 0, 0, .75f, .45f, crewCompartment: false)
                     .Part(HullComponentKind.Ammunition, false, 0, 0, -.6f, .4f, AmmoReaction.Burns, .7f, name: "missile stowage")
                     .Part(HullComponentKind.Launcher, false, 0, .9f, 0, .35f, crewCompartment: false, name: "TOW launcher");
                    break;
                case "StationaryTOW":
                    d.Add(HullZone.HullUpperFront, 2, 2).Add(HullZone.HullSide, 2, 2).Add(HullZone.HullRear, 2, 2).Add(HullZone.HullRoof, 2, 2).Add(HullZone.HullFloor, 2, 2);
                    d.Part(HullComponentKind.Gunner, false, 0, 0, 0, 1.2f).Part(HullComponentKind.Launcher, false, 0, .6f, .4f, .5f, crewCompartment: false, name: "TOW launcher");
                    break;
                default:
                    return Build(armor == ArmorClass.Heavy ? "T90A" : "BMP3", armor).Rename(model);
            }
            return d;
        }

        HullDesign Rename(string model)
        {
            var d = new HullDesign { Model = model, FireSuppression = FireSuppression, EngineExtinguisher = EngineExtinguisher, Tank = Tank };
            foreach (var z in Zones) d.Zones[z.Key] = z.Value;
            d.Components.AddRange(Components);
            return d;
        }
    }

    public sealed class HullComponentState
    {
        public HullComponentSpec Spec;
        public float Health = 100f;
        public bool Ignited;
        public bool Dead { get { return Health <= 0f; } }
    }

    public sealed class GroundHullState
    {
        public HullDesign Design;
        public readonly List<HullComponentState> Parts = new List<HullComponentState>();
        public readonly Dictionary<HullZone, int> EraLeft = new Dictionary<HullZone, int>();
        public uint Seed;
        public float TrackHealth = 100f;
        public bool TrackBroken;
        // Fire: where it is burning and whether it reaches the crew.
        public float FireAge, FireLeft, CrewFireAge;
        public bool CrewFire, EngineFire, SuppressionUsed, EngineExtinguisherUsed;
        public HullComponentState FireSource;
        // Ammunition cooking off: seconds until the catastrophic explosion (or <0 when none).
        public float CookOff = -1f;
        public bool MainAmmoLost, Vented, Exploded, Bailed, Abandoned;
        public float DriverVacant, GunnerVacant; // seconds a seat has been empty, so a crewman can move over
        public bool DriverReplaced, GunnerReplaced;
        public float AbandonTimer = -1f;
        public string Cause = "";
        public bool HullImmobilized;
        public float Silenced;
        public float FxTimer; // Fix58: seconds until the next fire/smoke puff is queued for drawing
        internal readonly GroundArmorResult Tick = new GroundArmorResult();
        public bool KnockedOut { get { return Exploded || Bailed || Abandoned; } }
        public float Roll()
        {
            Seed ^= Seed << 13; Seed ^= Seed >> 17; Seed ^= Seed << 5;
            return (Seed & 0xFFFFFF) / 16777216f;
        }
    }

    public static class GroundHullSystem
    {
        static readonly ConditionalWeakTable<GroundVehicle, GroundHullState> States = new ConditionalWeakTable<GroundVehicle, GroundHullState>();

        // The round now resolving: shooter model and distance, set around each impact by the simulation.
        [ThreadStatic] public static string ShooterModel;
        [ThreadStatic] public static float ShotDistance;
        [ThreadStatic] public static Vector3 ShooterPosition;

        public static GroundHullState State(GroundVehicle v)
        {
            if (v == null) return null;
            GroundHullState s;
            if (States.TryGetValue(v, out s)) return s;
            var armor = GroundArmorRuntime.State(v);
            if (armor == null) return null;
            s = Create(v, armor.Profile.Model);
            // A fire already burning under the original model (a restored save) carries on in the hull model.
            if (armor.Burning && v.Health > 0f)
            {
                s.FireLeft = armor.FireRemaining; s.FireAge = armor.FireAge;
                if (armor.AmmoIgnited) { s.CrewFire = true; s.CrewFireAge = armor.FireAge; }
                else s.EngineFire = true;
                foreach (var p in s.Parts)
                    if (p.Spec.Kind == (armor.AmmoIgnited ? HullComponentKind.Ammunition : HullComponentKind.Engine)) { p.Ignited = true; s.FireSource = p; break; }
            }
            States.Add(v, s);
            return s;
        }

        public static GroundHullState Create(GroundVehicle v, string model)
        {
            var d = HullDesign.For(model, v.Armor);
            var s = new GroundHullState { Design = d, Seed = (uint)(v.Id * 2654435761u) ^ 0x9E3779B9u };
            if (s.Seed == 0) s.Seed = 1;
            foreach (var c in d.Components) s.Parts.Add(new HullComponentState { Spec = c });
            foreach (var z in d.Zones) if (z.Value.EraTiles > 0) s.EraLeft[z.Key] = z.Value.EraTiles;
            return s;
        }

        // ---------------------------------------------------------------- rounds

        public static RoundClass Classify(GroundWeaponKind kind, string shooter)
        {
            switch (kind)
            {
                case GroundWeaponKind.TankShell: return RoundClass.KineticEnergy;
                case GroundWeaponKind.Autocannon25:
                case GroundWeaponKind.Autocannon30: return RoundClass.KineticEnergy;
                case GroundWeaponKind.MachineGun: return RoundClass.SmallArms;
                case GroundWeaponKind.LightShell:
                case GroundWeaponKind.ArtilleryShell: return RoundClass.HighExplosive;
                case GroundWeaponKind.GuidedMissile:
                    // TOW-2B flies over the target and fires two projectiles down through the roof.
                    if (shooter == "M1167TOW" || shooter == "StationaryTOW" || shooter == "M1134ATGM") return RoundClass.TopAttack;
                    return RoundClass.TandemCharge;
            }
            return RoundClass.KineticEnergy;
        }

        // Penetration in mm RHA at the given range.
        public static float Penetration(GroundWeaponKind kind, string shooter, float distance)
        {
            float km = Math.Max(0f, distance) / 1000f;
            switch (kind)
            {
                case GroundWeaponKind.TankShell:
                    if (shooter == "M1A2Abrams") return Math.Max(400, 880 - 40 * km);   // M829A4
                    if (shooter == "T90A") return Math.Max(380, 720 - 40 * km);         // 3BM60
                    return Math.Max(380, 760 - 40 * km);
                case GroundWeaponKind.Autocannon25: return Math.Max(25, 95 - 20 * km);  // M919
                case GroundWeaponKind.Autocannon30: return Math.Max(20, 70 - 25 * km);  // 3UBR8
                case GroundWeaponKind.MachineGun: return Math.Max(2, 14 - 8 * km);
                case GroundWeaponKind.LightShell: return 30;                             // 100 mm HE-frag blast
                case GroundWeaponKind.ArtilleryShell: return 70;                         // 152/155 mm HE direct hit
                case GroundWeaponKind.GuidedMissile:
                    if (shooter == "BMP3") return 750;                                   // 9M117M1 Arkan
                    if (shooter == "T90A") return 900;                                   // 9M119M1 Invar-M
                    if (shooter == "M1167TOW" || shooter == "StationaryTOW" || shooter == "M1134ATGM") return 360; // TOW-2B EFP
                    return 900;                                                          // TOW-2A
            }
            return 100;
        }

        // ---------------------------------------------------------------- geometry

        static VehicleHitbox Box(GroundVehicle v, HitboxSpace space, HitPart part)
        {
            foreach (var b in v.Hitboxes) if (b.Space == space && b.Part == part) return b;
            return null;
        }

        static Quaternion TurretRotation(GroundVehicle v)
        {
            var f = v.Frame;
            if (f == null) return Quaternion.Identity;
            var q = f.TurretLocalRotation;
            return q.LengthSquared() < 1e-6f ? Quaternion.Identity : Quaternion.Normalize(q);
        }

        // Hull-local position of a component (turret parts follow the turret's traverse).
        public static Vector3 ComponentLocal(GroundVehicle v, HullComponentSpec c)
        {
            var hull = GroundArmorRuntime.Hull(v);
            Vector3 hc = hull?.LocalCenter ?? Vector3.UnitY, he = hull?.HalfExtents ?? new Vector3(1.4f, .8f, 3.3f);
            if (!c.InTurret) return hc + c.Position * he;
            var turret = Box(v, HitboxSpace.Turret, HitPart.Turret);
            Vector3 pivot = v.Mount != null ? v.Mount.TurretPivotOffset : Vector3.Zero;
            if (turret == null)
            {
                // No separate turret box: the turret sits on the hull roof, centred.
                var tc = hc + new Vector3(0, he.Y * .75f, he.Z * .05f);
                var te = new Vector3(he.X * .75f, he.Y * .45f, he.Z * .4f);
                return tc + Vector3.Transform(c.Position * te, TurretRotation(v));
            }
            if (pivot.LengthSquared() < 1e-6f) pivot = hc + new Vector3(0, he.Y, 0);
            return pivot + Vector3.Transform(turret.LocalCenter + c.Position * turret.HalfExtents, TurretRotation(v));
        }

        // Fix58: world position of a component (for effects).
        public static Vector3 ComponentWorld(GroundVehicle v, HullComponentSpec c)
        {
            return v.Mount.HullPosition + Vector3.Transform(ComponentLocal(v, c), v.Mount.HullRotation);
        }

        static float FxScale(GroundVehicle v) { return v.Armor == ArmorClass.Heavy ? 1f : .7f; }

        public static HullZone ZoneOf(GroundVehicle v, HitResult hit)
        {
            var hull = GroundArmorRuntime.Hull(v);
            Vector3 local = GroundArmorRuntime.Local(v, hit.Point);
            if (hit.Part == HitPart.Turret)
            {
                var turret = Box(v, HitboxSpace.Turret, HitPart.Turret);
                Vector3 pivot = v.Mount != null ? v.Mount.TurretPivotOffset : Vector3.Zero;
                Vector3 t = Vector3.Transform(local - pivot, Quaternion.Conjugate(TurretRotation(v)));
                Vector3 n = turret == null ? Vector3.Zero : (t - turret.LocalCenter) / Vector3.Max(turret.HalfExtents, new Vector3(.1f));
                switch (hit.Face)
                {
                    case HitFace.Front: return Math.Abs(n.X) < .25f ? HullZone.Mantlet : HullZone.TurretFront;
                    case HitFace.Rear: return HullZone.TurretRear;
                    case HitFace.Top: case HitFace.Bottom: return HullZone.TurretRoof;
                    default: return n.Z < -.35f ? HullZone.TurretRear : HullZone.TurretSide;
                }
            }
            Vector3 h = hull == null ? Vector3.Zero : (local - hull.LocalCenter) / Vector3.Max(hull.HalfExtents, new Vector3(.1f));
            bool turretless = Box(v, HitboxSpace.Turret, HitPart.Turret) == null;
            switch (hit.Face)
            {
                case HitFace.Front:
                    if (turretless && h.Y > .55f) return Math.Abs(h.X) < .2f ? HullZone.Mantlet : HullZone.TurretFront;
                    return h.Y < -.3f ? HullZone.HullLowerFront : HullZone.HullUpperFront;
                case HitFace.Rear: return HullZone.HullRear;
                case HitFace.Top: return HullZone.HullRoof;
                case HitFace.Bottom: return HullZone.HullFloor;
                default:
                    if (turretless && h.Y > .55f) return HullZone.TurretSide;
                    if (h.Y < -.35f) return HullZone.HullSideLower;
                    return h.Z > .2f ? HullZone.HullSideFront : HullZone.HullSide;
            }
        }

        static float Cosine(Vector3 direction, Vector3 normal)
        {
            if (direction.LengthSquared() < 1e-8f || normal.LengthSquared() < 1e-8f) return 1f;
            return Math.Abs(Vector3.Dot(Vector3.Normalize(direction), Vector3.Normalize(normal)));
        }

        // Effective protection along the shot line (no reactive tile consumed): used for aiming at weak spots.
        public static float EffectiveArmor(GroundVehicle v, HitResult hit, Vector3 direction, RoundClass round)
        {
            var s = State(v);
            if (s == null) return float.PositiveInfinity;
            var zone = ZoneOf(v, hit);
            var a = s.Design.Zone(zone);
            float cos = Math.Max(.3f, Cosine(direction, hit.Normal));
            float baseArmor = (round == RoundClass.KineticEnergy || round == RoundClass.SmallArms ? a.KE : a.CE) / cos;
            int tiles;
            if (s.EraLeft.TryGetValue(zone, out tiles) && tiles > 0) baseArmor += Era(a, round);
            return baseArmor;
        }

        static float Era(HullZoneArmor a, RoundClass round)
        {
            switch (round)
            {
                case RoundClass.KineticEnergy: return a.EraKE;
                case RoundClass.ShapedCharge: return a.EraCE;
                case RoundClass.TandemCharge: return a.EraCE * .2f;   // the precursor charge sets the tile off
                case RoundClass.TopAttack: return a.EraCE * .5f;      // explosively formed penetrators are less affected
                case RoundClass.HighExplosive: return a.EraCE * .3f;
                default: return 0f;
            }
        }

        // ---------------------------------------------------------------- impact

        public static GroundArmorResult Resolve(GroundVehicle v, HitResult hit, float strength, GroundWeaponKind kind, Vector3 velocity, float muzzleSpeed)
        {
            var r = ResolveHit(v, hit, strength, kind, velocity, muzzleSpeed);
            // The crew may answer a dangerous hit by firing smoke toward the shooter (Fix59: see GroundTactics.SmokeChance).
            if (r.Outcome != GroundDamageOutcome.Rejected && v.Health > 0f && kind != GroundWeaponKind.MachineGun)
                GroundTactics.OnHit(v, ShooterPosition.LengthSquared() > 0f ? ShooterPosition : hit.Point - velocity, kind, r);
            return r;
        }

        static GroundArmorResult ResolveHit(GroundVehicle v, HitResult hit, float strength, GroundWeaponKind kind, Vector3 velocity, float muzzleSpeed)
        {
            var armor = GroundArmorRuntime.State(v);
            var s = State(v);
            var result = new GroundArmorResult { Outcome = GroundDamageOutcome.Rejected };
            if (armor == null || s == null || float.IsNaN(strength) || float.IsInfinity(strength) || strength <= 0f || v.Health <= 0f || s.KnockedOut)
                return result;
            armor.Hits++;
            string shooter = ShooterModel;
            var round = Classify(kind, shooter);
            float pen = Penetration(kind, shooter, ShotDistance) * (.93f + .14f * s.Roll());
            if (round == RoundClass.HighExplosive || round == RoundClass.TopAttack) pen *= Math.Min(1f, Math.Max(.2f, strength));
            Vector3 dir = velocity.LengthSquared() > 1e-8f ? Vector3.Normalize(velocity) : -Vector3.Normalize(hit.Normal.LengthSquared() > 1e-8f ? hit.Normal : Vector3.UnitZ);

            // Top attack: the warhead fires down through the roof over the aim point.
            if (round == RoundClass.TopAttack && v.Armor == ArmorClass.Heavy)
            {
                hit.Face = HitFace.Top;
                hit.Normal = Vector3.Transform(Vector3.UnitY, v.Mount.HullRotation);
                dir = -hit.Normal;
                if (hit.Part == HitPart.Track) hit.Part = HitPart.Hull;
            }

            result.Penetration = pen;

            // Tracks and wheels: the round breaks the running gear; a heavy round can carry on into the lower hull.
            if (hit.Part == HitPart.Track)
            {
                float trackDamage = (round == RoundClass.KineticEnergy ? Math.Min(60f, pen * .4f) : round == RoundClass.SmallArms ? 2f : 70f) * Math.Min(2f, Math.Max(.1f, strength));
                s.TrackHealth = Math.Max(0f, s.TrackHealth - trackDamage);
                armor.RunningGear = s.TrackHealth;
                result.Module = GroundDamageModule.RunningGear;
                if (s.TrackHealth <= 45f) { s.TrackBroken = true; result.Outcome = GroundDamageOutcome.MobilityKill; Note(s, "Track broken"); }
                else result.Outcome = GroundDamageOutcome.Stopped;
                if (pen < 120f || round == RoundClass.SmallArms) { Finish(v, s, armor, result); return result; }
                // Follow the round on through the running gear to the hull plate it meets (side, front, rear or
                // belly, whichever way the vehicle is turned).
                var hullBox = GroundArmorRuntime.Hull(v);
                Vector3 start = GroundArmorRuntime.Local(v, hit.Point);
                Vector3 path = Vector3.Transform(dir, Quaternion.Conjugate(Quaternion.Normalize(v.Mount.HullRotation)));
                float entryAt;
                if (hullBox == null || !GroundArmorRuntime.SegmentBox(start, start + path * 16f, hullBox.LocalCenter, hullBox.HalfExtents, out entryAt))
                {
                    Finish(v, s, armor, result); return result;
                }
                hit.Part = HitPart.Hull;
                hit.Point = v.Mount.HullPosition + Vector3.Transform(start + path * (entryAt * 16f), v.Mount.HullRotation);
                GroundArmorRuntime.HullEntryNormal(v, start, path, hullBox, ref hit);
                pen -= 40f; // road wheels and track links
            }

            var zone = ZoneOf(v, hit);
            var za = s.Design.Zone(zone);
            float cos = Cosine(dir, hit.Normal);
            // Long rods skip off steep plates; shaped charges fail to fuze at grazing angles.
            if (round == RoundClass.KineticEnergy && cos < .2f && s.Roll() < .8f || round != RoundClass.KineticEnergy && round != RoundClass.TopAttack && cos < .1f)
            {
                result.Outcome = GroundDamageOutcome.Ricochet;
                result.EffectiveArmor = float.PositiveInfinity;
                External(v, s, zone, round, strength, result);
                Finish(v, s, armor, result);
                return result;
            }
            float protection = (round == RoundClass.KineticEnergy || round == RoundClass.SmallArms ? za.KE : za.CE) / Math.Max(.3f, cos);
            protection *= .95f + .1f * s.Roll();
            int tiles;
            if (s.EraLeft.TryGetValue(zone, out tiles) && tiles > 0 && round != RoundClass.SmallArms)
            {
                if (s.Roll() < .85f) protection += Era(za, round);
                s.EraLeft[zone] = tiles - 1; // the tile is spent whether or not it covered the spot
            }
            result.EffectiveArmor = protection;
            if (pen < protection)
            {
                result.Outcome = result.Outcome == GroundDamageOutcome.MobilityKill ? GroundDamageOutcome.MobilityKill : GroundDamageOutcome.Stopped;
                External(v, s, zone, round, strength, result);
                Finish(v, s, armor, result);
                return result;
            }

            result.Penetrated = true;
            result.Outcome = GroundDamageOutcome.Penetrated;
            float residual = pen - protection;
            Vector3 entry = GroundArmorRuntime.Local(v, hit.Point);
            Vector3 d = Vector3.Transform(dir, Quaternion.Conjugate(Quaternion.Normalize(v.Mount.HullRotation)));
            // The penetrator (or jet) carries on through the vehicle; armor debris sprays in a cone behind the plate.
            float length, mainDamage, coneDegrees, spallLength, spallDamage; int spallRays;
            switch (round)
            {
                case RoundClass.KineticEnergy: length = Clamp(.8f + residual / 80f, .8f, 7f); mainDamage = 110f; spallRays = 5; coneDegrees = 20f; spallLength = 1.6f; spallDamage = 30f; break;
                case RoundClass.HighExplosive: length = 0f; mainDamage = 0f; spallRays = 6; coneDegrees = 60f; spallLength = 1.5f; spallDamage = 35f * Math.Min(1f, strength); break;
                case RoundClass.SmallArms: length = .6f; mainDamage = 40f; spallRays = 1; coneDegrees = 15f; spallLength = .8f; spallDamage = 10f; break;
                default: length = Clamp(.6f + residual / 150f, .6f, 4f); mainDamage = 120f; spallRays = 4; coneDegrees = 15f; spallLength = 1.2f; spallDamage = 25f; break;
            }
            // Light vehicles: almost anything that gets in has energy to spare.
            if (v.Armor == ArmorClass.Light && round != RoundClass.SmallArms) { spallDamage *= 1.3f; length = Math.Max(length, 1.5f); }
            var hits = new List<KeyValuePair<HullComponentState, float>>();
            if (length > 0f) Trace(v, s, entry, d, length, mainDamage, true, hits);
            for (int i = 0; i < spallRays; i++) Trace(v, s, entry, Cone(d, coneDegrees, s), spallLength, spallDamage, false, hits);
            if (round == RoundClass.HighExplosive) Burst(v, s, entry, spallLength, spallDamage * 1.4f, hits);
            foreach (var h in hits) Damage(v, s, armor, h.Key, h.Value, round, result);
            if (result.Module == GroundDamageModule.Structure && hits.Count == 0) Note(s, "Penetration, nothing vital hit");
            Finish(v, s, armor, result);
            return result;
        }

        static float Clamp(float x, float a, float b) { return Math.Max(a, Math.Min(b, x)); }

        static Vector3 Cone(Vector3 d, float degrees, GroundHullState s)
        {
            Vector3 up = Math.Abs(d.Y) < .9f ? Vector3.UnitY : Vector3.UnitX;
            Vector3 a = Vector3.Normalize(Vector3.Cross(d, up)), b = Vector3.Cross(d, a);
            double ang = s.Roll() * Math.PI * 2, spread = Math.Tan(degrees * Math.PI / 180.0) * Math.Sqrt(s.Roll());
            return Vector3.Normalize(d + (float)(Math.Cos(ang) * spread) * a + (float)(Math.Sin(ang) * spread) * b);
        }

        // Every component the segment passes through, with damage fading along the path.
        static void Trace(GroundVehicle v, GroundHullState s, Vector3 start, Vector3 dir, float length, float damage, bool main, List<KeyValuePair<HullComponentState, float>> hits)
        {
            var list = new List<KeyValuePair<float, HullComponentState>>();
            foreach (var p in s.Parts)
            {
                Vector3 c = ComponentLocal(v, p.Spec);
                float t;
                if (SegmentSphere(start, dir, length, c, p.Spec.Radius, out t)) list.Add(new KeyValuePair<float, HullComponentState>(t, p));
            }
            list.Sort((x, y) => x.Key.CompareTo(y.Key));
            float energy = 1f;
            foreach (var e in list)
            {
                float fade = 1f - .5f * (e.Key / Math.Max(.01f, length));
                Add(hits, e.Value, damage * energy * fade);
                if (main) energy *= .85f; else break; // a spall fragment stops in the first thing it hits
            }
        }

        // High explosive that gets inside: blast and fragments in every direction around the hole.
        static void Burst(GroundVehicle v, GroundHullState s, Vector3 at, float radius, float damage, List<KeyValuePair<HullComponentState, float>> hits)
        {
            foreach (var p in s.Parts)
            {
                float dist = Vector3.Distance(ComponentLocal(v, p.Spec), at) - p.Spec.Radius;
                if (dist < radius) Add(hits, p, damage * (1f - Math.Max(0f, dist) / radius));
            }
        }

        static void Add(List<KeyValuePair<HullComponentState, float>> hits, HullComponentState p, float damage)
        {
            for (int i = 0; i < hits.Count; i++)
                if (hits[i].Key == p) { hits[i] = new KeyValuePair<HullComponentState, float>(p, hits[i].Value + damage); return; }
            hits.Add(new KeyValuePair<HullComponentState, float>(p, damage));
        }

        public static bool SegmentSphere(Vector3 start, Vector3 dir, float length, Vector3 centre, float radius, out float t)
        {
            t = 0f;
            Vector3 m = start - centre;
            float b = Vector3.Dot(m, dir), c = m.LengthSquared() - radius * radius;
            if (c <= 0f) return true; // starts inside
            if (b > 0f) return false;
            float disc = b * b - c;
            if (disc < 0f) return false;
            t = -b - (float)Math.Sqrt(disc);
            return t >= 0f && t <= length;
        }

        // A hit that did not get through can still wreck what is bolted on outside.
        static void External(GroundVehicle v, GroundHullState s, HullZone zone, RoundClass round, float strength, GroundArmorResult result)
        {
            float chance = round == RoundClass.HighExplosive ? .45f * Math.Min(1f, strength) : round == RoundClass.KineticEnergy ? .12f : round == RoundClass.SmallArms ? .03f : .2f;
            if (s.Roll() >= chance) return;
            HullComponentKind target;
            switch (zone)
            {
                case HullZone.TurretFront: case HullZone.Mantlet: case HullZone.TurretRoof: target = HullComponentKind.Optics; break;
                case HullZone.HullSideLower: case HullZone.HullLowerFront:
                    s.TrackHealth = Math.Max(0f, s.TrackHealth - 35f);
                    if (s.TrackHealth <= 45f && !s.TrackBroken) { s.TrackBroken = true; result.Outcome = GroundDamageOutcome.MobilityKill; Note(s, "Track broken"); }
                    return;
                case HullZone.TurretSide: target = HullComponentKind.Launcher; break;
                default: return;
            }
            foreach (var p in s.Parts)
                if (p.Spec.Kind == target && !p.Dead) { p.Health = Math.Max(0f, p.Health - 60f); if (p.Dead) Note(s, p.Spec.Name + " destroyed"); return; }
        }

        static void Damage(GroundVehicle v, GroundHullState s, GroundArmorState armor, HullComponentState p, float damage, RoundClass round, GroundArmorResult result)
        {
            if (p.Dead && p.Spec.Kind != HullComponentKind.Ammunition && p.Spec.Kind != HullComponentKind.Fuel) return;
            bool wasAlive = !p.Dead;
            p.Health = Math.Max(0f, p.Health - damage);
            float severity = Math.Min(1f, damage / 100f);
            switch (p.Spec.Kind)
            {
                case HullComponentKind.Ammunition:
                    if (!p.Ignited && p.Spec.Reaction != AmmoReaction.None && !s.MainAmmoLost)
                    {
                        float baseChance = round == RoundClass.KineticEnergy ? .7f : round == RoundClass.HighExplosive ? .5f : round == RoundClass.SmallArms ? .05f : .9f;
                        if (s.Roll() < baseChance * p.Spec.Volatility * Math.Max(.3f, severity))
                        {
                            // Only a heavy, direct strike can detonate the rounds outright (about one in four).
                            Immediate = severity >= .8f && round != RoundClass.SmallArms && s.Roll() < .25f;
                            Ignite(v, s, armor, p, result);
                            Immediate = false;
                        }
                    }
                    result.Module = GroundDamageModule.Ammunition;
                    break;
                case HullComponentKind.Fuel:
                    {
                        float chance = round == RoundClass.KineticEnergy ? .15f : round == RoundClass.HighExplosive ? .3f : round == RoundClass.SmallArms ? .02f : .35f;
                        armor.Fuel = Math.Max(0f, armor.Fuel - damage);
                        if (!p.Ignited && s.Roll() < chance * p.Spec.Volatility * Math.Max(.4f, severity)) StartFire(s, armor, p, result);
                        if (result.Module != GroundDamageModule.Ammunition) result.Module = GroundDamageModule.Fuel;
                    }
                    break;
                case HullComponentKind.Engine:
                    armor.Engine = p.Health;
                    if (wasAlive && p.Dead) Note(s, "Engine destroyed");
                    if (!p.Ignited && s.Roll() < .2f * severity) StartFire(s, armor, p, result);
                    if (result.Module == GroundDamageModule.Structure) result.Module = GroundDamageModule.Engine;
                    if (p.Dead && result.Outcome == GroundDamageOutcome.Penetrated) result.Outcome = GroundDamageOutcome.MobilityKill;
                    break;
                case HullComponentKind.Transmission:
                    if (wasAlive && p.Dead) { Note(s, "Transmission destroyed"); if (result.Outcome == GroundDamageOutcome.Penetrated) result.Outcome = GroundDamageOutcome.MobilityKill; }
                    if (result.Module == GroundDamageModule.Structure) result.Module = GroundDamageModule.Engine;
                    break;
                case HullComponentKind.Driver: case HullComponentKind.Gunner: case HullComponentKind.Commander: case HullComponentKind.Loader:
                    if (wasAlive && p.Dead) Note(s, p.Spec.Kind + " killed");
                    else if (p.Health < 60f) Note(s, p.Spec.Kind + " wounded");
                    break;
                default:
                    if (wasAlive && p.Dead) Note(s, (p.Spec.Kind == HullComponentKind.Breech ? "Main gun" : p.Spec.Name) + " destroyed");
                    break;
            }
        }

        // Set for the duration of one Ignite call from a direct hit (see Damage).
        [ThreadStatic] static bool Immediate;

        static void Ignite(GroundVehicle v, GroundHullState s, GroundArmorState armor, HullComponentState p, GroundArmorResult result)
        {
            p.Ignited = true;
            armor.AmmoIgnited = true;
            switch (p.Spec.Reaction)
            {
                case AmmoReaction.Catastrophic:
                    // A jet or penetrator that strikes the high-explosive rounds themselves sometimes sets them off
                    // at once; more often the propellant burns for a moment before the rest of the rounds go up.
                    if (s.CookOff < 0f && Immediate)
                    {
                        Immediate = false;
                        s.Exploded = true; armor.Exploded = true;
                        s.FireSource = p; s.FireLeft = Math.Max(s.FireLeft, 120f);
                        armor.FireRemaining = Math.Max(armor.FireRemaining, 120f);
                        foreach (var c in s.Parts) if (IsCrew(c.Spec.Kind)) c.Health = 0f;
                        result.Exploded = true; result.Outcome = GroundDamageOutcome.AmmunitionExplosion;
                        Note(s, "Ammunition exploded");
                        GroundCombatFx.Add(GroundCombatFx.Kind.Explosion, ComponentWorld(v, p.Spec), FxScale(v));
                        break;
                    }
                    if (s.CookOff < 0f) s.CookOff = 1.5f + 2.5f * s.Roll();
                    s.FireSource = p; s.CrewFire = true; s.FireLeft = Math.Max(s.FireLeft, 90f);
                    armor.FireRemaining = Math.Max(armor.FireRemaining, 90f);
                    result.Outcome = GroundDamageOutcome.AmmunitionFire;
                    Note(s, "Ammunition cooking off (" + p.Spec.Name + ")");
                    GroundCombatFx.Add(GroundCombatFx.Kind.Ignite, ComponentWorld(v, p.Spec), FxScale(v));
                    break;
                case AmmoReaction.Vented:
                    // Blow-out panels send the blast up and out; the crew behind the armored doors lives.
                    s.Vented = true; s.MainAmmoLost = true;
                    s.FireLeft = Math.Max(s.FireLeft, 25f);
                    armor.FireRemaining = Math.Max(armor.FireRemaining, 25f);
                    if (s.FireSource == null) s.FireSource = p;
                    result.Outcome = GroundDamageOutcome.AmmunitionFire;
                    Note(s, "Ammunition fire vented through the blow-out panels; main gun out of ammunition");
                    GroundCombatFx.Add(GroundCombatFx.Kind.Vent, ComponentWorld(v, p.Spec), FxScale(v));
                    break;
                case AmmoReaction.Burns:
                    s.FireSource = p; s.CrewFire = true; s.FireLeft = Math.Max(s.FireLeft, 40f);
                    armor.FireRemaining = Math.Max(armor.FireRemaining, 40f);
                    s.MainAmmoLost = true;
                    result.Outcome = GroundDamageOutcome.AmmunitionFire;
                    Note(s, "Ammunition burning (" + p.Spec.Name + ")");
                    GroundCombatFx.Add(GroundCombatFx.Kind.Ignite, ComponentWorld(v, p.Spec), FxScale(v) * .8f);
                    break;
            }
            if (!armor.Burning) armor.FireAge = 0f;
        }

        static void StartFire(GroundHullState s, GroundArmorState armor, HullComponentState p, GroundArmorResult result)
        {
            p.Ignited = true;
            if (p.Spec.CrewCompartment)
            {
                // The automatic system fires once, inside the first second.
                if (!s.SuppressionUsed && s.Design.FireSuppression > 0f)
                {
                    s.SuppressionUsed = true;
                    if (s.Roll() < s.Design.FireSuppression) { Note(s, "Fire put out by the suppression system"); return; }
                }
                s.CrewFire = true;
            }
            else
            {
                if (!s.EngineExtinguisherUsed)
                {
                    s.EngineExtinguisherUsed = true;
                    if (s.Roll() < s.Design.EngineExtinguisher) { Note(s, "Engine fire put out"); return; }
                }
                s.EngineFire = true;
            }
            if (s.FireSource == null || !s.FireSource.Spec.CrewCompartment) s.FireSource = p;
            s.FireLeft = Math.Max(s.FireLeft, 60f);
            if (!armor.Burning) armor.FireAge = 0f;
            armor.FuelIgnited = true;
            armor.FireRemaining = Math.Max(armor.FireRemaining, 60f);
            if (result != null && result.Outcome != GroundDamageOutcome.AmmunitionFire) result.Outcome = GroundDamageOutcome.FuelFire;
            Note(s, p.Spec.CrewCompartment ? "Fire in the crew compartment" : "Engine bay fire");
        }

        static void Note(GroundHullState s, string text)
        {
            if (string.IsNullOrEmpty(s.Cause)) s.Cause = text;
            else if (!s.Cause.Contains(text)) s.Cause = text + " · " + s.Cause;
            if (s.Cause.Length > 160) s.Cause = s.Cause.Substring(0, 160);
        }

        // ---------------------------------------------------------------- over time

        // True once the hull system has taken over a vehicle (its first hit). Until then, for example for a
        // burning vehicle restored from a save, fires follow the original model.
        public static bool Tracked(GroundVehicle v)
        {
            GroundHullState s;
            return v != null && States.TryGetValue(v, out s);
        }

        // Fire, cook-off, crew moving seats and abandoning; called every simulation step. Every call returns a
        // new result object (callers keep them as independent snapshots).
        public static GroundArmorResult Advance(GroundVehicle v, float dt)
        {
            return Advance(v, dt, false);
        }

        // reuse: the per-step simulation path may reuse one result object while the vehicle lives; the step that
        // destroys it, and every later one, gets a new object so the death event keeps its own record.
        public static GroundArmorResult Advance(GroundVehicle v, float dt, bool reuse)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f) throw new ArgumentOutOfRangeException("dt");
            var armor = GroundArmorRuntime.State(v);
            GroundHullState s;
            if (armor == null || dt == 0f || !States.TryGetValue(v, out s)) return null;
            if (v.Health <= 0f && !armor.Burning) return null;
            var result = reuse && v.Health > 0f ? s.Tick : new GroundArmorResult();
            result.Penetrated = true; result.Exploded = false; result.Damage = 0f; result.Penetration = 0f; result.EffectiveArmor = 0f;
            result.Module = armor.AmmoIgnited ? GroundDamageModule.Ammunition : GroundDamageModule.Fuel;
            result.Outcome = GroundDamageOutcome.Rejected;
            float before = v.Health;
            bool changed = false;

            if (armor.Burning)
            {
                armor.FireRemaining = Math.Max(0f, armor.FireRemaining - dt);
                armor.FireAge += dt;
                s.FireLeft = Math.Max(0f, s.FireLeft - dt);
                result.Outcome = armor.FuelIgnited ? GroundDamageOutcome.FuelFire : GroundDamageOutcome.AmmunitionFire;
                changed = true;
            }
            if (!s.KnockedOut)
            {
                if (s.CookOff >= 0f)
                {
                    s.CookOff -= dt;
                    if (s.CookOff <= 0f)
                    {
                        s.Exploded = true; armor.Exploded = true; s.CookOff = -1f;
                        armor.FireRemaining = Math.Max(armor.FireRemaining, 120f);
                        foreach (var p in s.Parts) if (IsCrew(p.Spec.Kind)) p.Health = 0f;
                        Note(s, "Ammunition exploded");
                        result.Exploded = true; result.Outcome = GroundDamageOutcome.AmmunitionExplosion;
                        GroundCombatFx.Add(GroundCombatFx.Kind.Explosion, s.FireSource != null ? ComponentWorld(v, s.FireSource.Spec) : v.Mount.HullPosition + Vector3.UnitY * 1.5f, FxScale(v));
                    }
                }
                if (!s.KnockedOut && (s.CrewFire || s.EngineFire) && s.FireLeft > 0f)
                {
                    s.FireAge += dt;
                    if (s.CrewFire) s.CrewFireAge += dt;
                    // Fire reaches stored ammunition close to where it burns.
                    if (s.FireSource != null)
                    {
                        Vector3 at = ComponentLocal(v, s.FireSource.Spec);
                        foreach (var p in s.Parts)
                            if (p.Spec.Kind == HullComponentKind.Ammunition && !p.Ignited && p.Spec.Reaction != AmmoReaction.None
                                && (p.Spec.CrewCompartment == s.FireSource.Spec.CrewCompartment || s.CrewFire)
                                && Vector3.Distance(ComponentLocal(v, p.Spec), at) < 1.8f + p.Spec.Radius
                                && s.Roll() < .1f * p.Spec.Volatility * dt)
                                Ignite(v, s, armor, p, result);
                    }
                    // An engine-bay fire burns out the engine and may get through the bulkhead.
                    if (s.EngineFire)
                    {
                        foreach (var p in s.Parts) if (p.Spec.Kind == HullComponentKind.Engine) { p.Health = Math.Max(0f, p.Health - 4f * dt); armor.Engine = p.Health; }
                        if (!s.CrewFire && s.Roll() < .02f * dt) { s.CrewFire = true; Note(s, "Fire spread into the crew compartment"); }
                    }
                    // A crew-compartment fire burns the crew; they get out after a few seconds.
                    if (s.CrewFire)
                    {
                        foreach (var p in s.Parts) if (IsCrew(p.Spec.Kind) && !p.Dead) p.Health = Math.Max(0f, p.Health - 6f * dt);
                        if (s.CrewFireAge > 4f + 4f * (s.Seed % 100) / 100f) { s.Bailed = true; Note(s, "Crew bailed out of the burning vehicle"); }
                    }
                }
                if (!s.KnockedOut) Crew(v, s, dt);
                if (!s.KnockedOut && s.FireLeft <= 0f) { s.CrewFire = false; s.EngineFire = false; }
            }
            // Fix58: four times a second while it burns, queue a flame and smoke puff for the presenter.
            if (armor.Burning)
            {
                s.FxTimer -= dt;
                if (s.FxTimer <= 0f)
                {
                    s.FxTimer = .25f;
                    Vector3 at = s.FireSource != null ? ComponentWorld(v, s.FireSource.Spec) : v.Mount.HullPosition + Vector3.UnitY * 1.5f;
                    GroundCombatFx.Add(GroundCombatFx.Kind.Fire, at, FxScale(v) * (s.Exploded ? 1.6f : s.CrewFire ? 1.15f : .85f));
                }
            }
            Finish(v, s, armor, null);
            if (!changed && v.Health == before && result.Outcome == GroundDamageOutcome.Rejected) return null;
            if (result == s.Tick && v.Health <= 0f) result = Copy(result);
            result.Damage = before - v.Health;
            if (result.Outcome == GroundDamageOutcome.Rejected) result.Outcome = v.Health <= 0f ? GroundDamageOutcome.Destroyed : GroundDamageOutcome.Stopped;
            else if (v.Health <= 0f && before > 0f && !result.Exploded) result.Outcome = GroundDamageOutcome.Destroyed;
            armor.Last = result;
            return result;
        }

        static GroundArmorResult Copy(GroundArmorResult r)
        {
            return new GroundArmorResult { Outcome = r.Outcome, Module = r.Module, Damage = r.Damage, Penetration = r.Penetration, EffectiveArmor = r.EffectiveArmor, Penetrated = r.Penetrated, Exploded = r.Exploded };
        }

        public static bool IsCrew(HullComponentKind k)
        {
            return k == HullComponentKind.Driver || k == HullComponentKind.Gunner || k == HullComponentKind.Commander || k == HullComponentKind.Loader;
        }

        static HullComponentState Seat(GroundHullState s, HullComponentKind k)
        {
            foreach (var p in s.Parts) if (p.Spec.Kind == k) return p;
            return null;
        }

        public static int CrewAlive(GroundHullState s)
        {
            int n = 0;
            foreach (var p in s.Parts) if (IsCrew(p.Spec.Kind) && !p.Dead) n++;
            return n;
        }

        static int CrewSeats(GroundHullState s)
        {
            int n = 0;
            foreach (var p in s.Parts) if (IsCrew(p.Spec.Kind)) n++;
            return n;
        }

        // Survivors take over the driver's and gunner's seats; a crew that can neither move nor fight leaves.
        static void Crew(GroundVehicle v, GroundHullState s, float dt)
        {
            int alive = CrewAlive(s), seats = CrewSeats(s);
            if (seats > 0 && alive == 0) { s.Abandoned = true; Note(s, "Crew killed"); return; }
            var driver = Seat(s, HullComponentKind.Driver);
            var gunner = Seat(s, HullComponentKind.Gunner);
            if (driver != null && driver.Dead && !s.DriverReplaced && alive > 1) { s.DriverVacant += dt; if (s.DriverVacant > 8f) { s.DriverReplaced = true; Note(s, "Crewman took over driving"); } }
            if (gunner != null && gunner.Dead && !s.GunnerReplaced && alive > (driver != null && !driver.Dead ? 1 : 0)) { s.GunnerVacant += dt; if (s.GunnerVacant > 6f) { s.GunnerReplaced = true; Note(s, "Commander took over the gun"); } }
            bool cannotFight = !CanFireMain(v) && !HasSecondary(s);
            // An enemy crew whose vehicle can no longer shoot leaves it after a while.
            if (cannotFight) s.Silenced += dt; else s.Silenced = 0f;
            if (GroundTactics.ShouldAbandon(v, s.Silenced)) { s.Abandoned = true; Note(s, "Crew abandoned the silenced vehicle"); return; }
            bool cannotMove = !Mobile(s);
            bool tooFew = s.Design.Tank && seats >= 3 && alive <= 1;
            if (cannotFight && cannotMove || tooFew)
            {
                if (s.AbandonTimer < 0f) s.AbandonTimer = 3f;
                s.AbandonTimer -= dt;
                if (s.AbandonTimer <= 0f) { s.Abandoned = true; Note(s, tooFew ? "Last crewman abandoned the vehicle" : "Crew abandoned the knocked-out vehicle"); }
            }
            else s.AbandonTimer = -1f;
        }

        static bool HasSecondary(GroundHullState s)
        {
            var l = Seat(s, HullComponentKind.Launcher);
            return l != null && !l.Dead;
        }

        public static bool Mobile(GroundHullState s)
        {
            if (s.KnockedOut || s.TrackBroken) return false;
            foreach (var p in s.Parts)
                if ((p.Spec.Kind == HullComponentKind.Engine || p.Spec.Kind == HullComponentKind.Transmission) && p.Dead) return false;
            var driver = Seat(s, HullComponentKind.Driver);
            return driver == null || !driver.Dead || s.DriverReplaced;
        }

        // ---------------------------------------------------------------- effects on fighting

        public static bool CanFireMain(GroundVehicle v)
        {
            GroundHullState s;
            if (v == null || !States.TryGetValue(v, out s)) return true;
            if (s.KnockedOut || s.MainAmmoLost) return false;
            var breech = Seat(s, HullComponentKind.Breech);
            if (breech != null && breech.Dead) return false;
            var gunner = Seat(s, HullComponentKind.Gunner);
            if (gunner != null && gunner.Dead && !s.GunnerReplaced) return false;
            return true;
        }

        public static bool CanFireMissile(GroundVehicle v)
        {
            GroundHullState s;
            if (v == null || !States.TryGetValue(v, out s)) return true;
            if (s.KnockedOut) return false;
            var launcher = Seat(s, HullComponentKind.Launcher);
            if (launcher != null) return !launcher.Dead;
            return CanFireMain(v);
        }

        // 1 = fully crewed and working; lower is slower to traverse, aim and reload.
        public static float Efficiency(GroundVehicle v)
        {
            GroundHullState s;
            if (v == null || !States.TryGetValue(v, out s)) return 1f;
            if (s.KnockedOut) return 0f;
            float f = 1f;
            foreach (var p in s.Parts)
            {
                switch (p.Spec.Kind)
                {
                    case HullComponentKind.Gunner: if (p.Dead) f *= .55f; else if (p.Health < 60f) f *= .8f; break;
                    case HullComponentKind.Commander: if (p.Dead) f *= .8f; else if (p.Health < 60f) f *= .9f; break;
                    case HullComponentKind.Loader: if (p.Dead) f *= .6f; else if (p.Health < 60f) f *= .85f; break;
                    case HullComponentKind.TurretDrive: if (p.Dead) f *= .45f; break;
                    case HullComponentKind.Optics: if (p.Dead) f *= .75f; break;
                }
            }
            return Math.Max(.15f, f);
        }

        // The player's vehicle can no longer fight (or is burning): it should pull back.
        public static bool NeedsWithdraw(GroundVehicle v)
        {
            GroundHullState s;
            if (v == null || !States.TryGetValue(v, out s) || s.KnockedOut || !Mobile(s)) return false;
            return !CanFireMain(v) && !CanFireMissile(v) || s.CrewFire || s.EngineFire;
        }

        // Protection the target shows toward a shooter standing at 'from' (its weakest likely spot on that side).
        public static float ArmorToward(GroundVehicle target, Vector3 from, RoundClass round)
        {
            var s = State(target);
            if (s == null) return 0f;
            Vector3 local = Vector3.Transform(from - target.Mount.HullPosition, Quaternion.Conjugate(Quaternion.Normalize(target.Mount.HullRotation)));
            // Fix58: no closure here; targeting calls this for every shooter and target pair.
            if (round == RoundClass.TopAttack) return Math.Min(ZoneValue(s, HullZone.HullRoof, round), ZoneValue(s, HullZone.TurretRoof, round));
            float ax = Math.Abs(local.X), az = Math.Abs(local.Z);
            if (az >= ax * 1.2f)
            {
                if (local.Z > 0) return Math.Min(ZoneValue(s, HullZone.HullLowerFront, round), Math.Min(ZoneValue(s, HullZone.HullUpperFront, round), ZoneValue(s, HullZone.TurretFront, round)));
                return ZoneValue(s, HullZone.HullRear, round);
            }
            return Math.Min(ZoneValue(s, HullZone.HullSide, round), ZoneValue(s, HullZone.TurretSide, round));
        }

        static float ZoneValue(GroundHullState s, HullZone z, RoundClass round)
        {
            var a = s.Design.Zone(z);
            int tiles;
            float era = s.EraLeft.TryGetValue(z, out tiles) && tiles > 0 ? Era(a, round) : 0f;
            return (round == RoundClass.KineticEnergy || round == RoundClass.SmallArms ? a.KE : a.CE) + era;
        }

        // The latest thing that happened to the vehicle ("Driver killed", "Engine bay fire", ...).
        public static string Brief(GroundVehicle v)
        {
            string all = Describe(v);
            int cut = all.IndexOf(" · ", StringComparison.Ordinal);
            return cut < 0 ? all : all.Substring(0, cut);
        }

        public static string Describe(GroundVehicle v)
        {
            GroundHullState s;
            if (v == null || !States.TryGetValue(v, out s) || string.IsNullOrEmpty(s.Cause)) return "";
            return s.Cause;
        }

        // Combat condition shown to the player and used by the rest of the mod (0 = knocked out).
        static float Condition(GroundVehicle v, GroundHullState s)
        {
            if (s.KnockedOut) return 0f;
            float c = 100f;
            foreach (var p in s.Parts)
            {
                if (IsCrew(p.Spec.Kind)) c -= p.Dead ? 15f : p.Health < 60f ? 5f : 0f;
                else if (p.Dead)
                    switch (p.Spec.Kind)
                    {
                        case HullComponentKind.Engine: c -= 20f; break;
                        case HullComponentKind.Transmission: c -= 15f; break;
                        case HullComponentKind.Breech: c -= 30f; break;
                        case HullComponentKind.TurretDrive: c -= 10f; break;
                        case HullComponentKind.Optics: c -= 5f; break;
                        case HullComponentKind.Launcher: c -= 10f; break;
                        case HullComponentKind.Troops: c -= 10f; break;
                    }
            }
            // A broken track stops the vehicle but leaves its fighting condition alone: it shows as immobilized,
            // the same as before Fix57.
            if (s.MainAmmoLost) c -= 20f;
            if (s.CrewFire || s.EngineFire || s.CookOff >= 0f) c -= 15f;
            return Clamp(c, 5f, 100f);
        }

        static void Finish(GroundVehicle v, GroundHullState s, GroundArmorState armor, GroundArmorResult result)
        {
            float before = v.Health;
            float condition = Condition(v, s);
            // Health only goes down; repairs are not modelled.
            float health = Math.Min(before, condition);
            // Keep immobilization that came from elsewhere (a restored save, water); release only our own.
            bool hullImmobile = !Mobile(s);
            bool disabled = hullImmobile || (v.MobilityDisabled && !s.HullImmobilized);
            s.HullImmobilized = hullImmobile;
            v.RestoreCondition(health, disabled);
            if (s.Exploded) armor.Exploded = true;
            if (result != null)
            {
                result.Damage = before - v.Health;
                if (s.Exploded) { result.Exploded = true; result.Outcome = GroundDamageOutcome.AmmunitionExplosion; }
                else if (v.Health <= 0f && before > 0f) result.Outcome = GroundDamageOutcome.Destroyed;
                armor.Last = result;
            }
        }
    }
}
