using System;
using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    // Fix54: a battalion is one purchase that places two tanks and three armored carriers in formation.
    public sealed class GroundBattalionMember
    {
        public readonly string Model;
        public readonly Vector2 Offset; // metres: X right, Y forward of the placement point
        public GroundBattalionMember(string model, float right, float forward) { Model = model; Offset = new Vector2(right, forward); }
    }

    public sealed class GroundBattalionEntry
    {
        public readonly int Kind, RequiredBit;
        public readonly string Id, Name, RequiredName, Description;
        public readonly long Purchase;
        public readonly GroundBattalionMember[] Members;
        public GroundBattalionEntry(int kind, string id, string name, int requiredBit, string requiredName, long purchase, string description, params GroundBattalionMember[] members)
        {
            Kind = kind; Id = id; Name = name; RequiredBit = requiredBit; RequiredName = requiredName; Purchase = purchase; Description = description; Members = members;
        }
        public string LeadModel { get { return Members[0].Model; } }
        // Fix55: a battery is a group of howitzers (fires on its own; not given move or attack orders).
        public bool Battery { get { return GroundPlayerArmorCatalog.IsArtilleryModel(LeadModel); } }
        public string Short { get { return Battery ? "Battery" : "Battalion"; } }
    }

    public static class GroundBattalionCatalog
    {
        public const int EasternKind = 11, WesternKind = 12, Size = 5;
        // Fix55: artillery batteries (purchase kinds, like the battalions).
        public const int WesternBatteryKind = 15, EasternBatteryKind = 16;
        // Fix55: reinforcements cost this share of a member's part of the purchase price.
        public const double ReinforceShare = .7;
        // Footprint shown by the placement tool; slots sit within 17 m of the click.
        public const float FootprintRadius = 22f, SlotSearchStep = 4f;
        public const int SlotSearchRings = 3;
        // Two tanks lead, three carriers follow (17 m between tanks keeps 6.9 m hull radii clear).
        static readonly GroundBattalionEntry[] Entries =
        {
            new GroundBattalionEntry(EasternKind, "eastern_battalion", "Eastern armored battalion", 536870912, "T-90A", 365000,
                "Two T-90A tanks, two BMP-3 and one BTR-82A carrier, placed together and commanded as one group.",
                new GroundBattalionMember("T90A", -8.5f, 8), new GroundBattalionMember("T90A", 8.5f, 8),
                new GroundBattalionMember("BMP3", -15, -8), new GroundBattalionMember("BMP3", 15, -8), new GroundBattalionMember("BTR82A", 0, -8)),
            new GroundBattalionEntry(WesternKind, "western_battalion", "Western armored battalion", 1073741824, "M1A2 Abrams", 485000,
                "Two M1A2 Abrams tanks and three M2A3 Bradley carriers, placed together and commanded as one group.",
                new GroundBattalionMember("M1A2Abrams", -8.5f, 8), new GroundBattalionMember("M1A2Abrams", 8.5f, 8),
                new GroundBattalionMember("M2A3Bradley", -15, -8), new GroundBattalionMember("M2A3Bradley", 15, -8), new GroundBattalionMember("M2A3Bradley", 0, -8)),
            new GroundBattalionEntry(WesternBatteryKind, "western_battery", "Western artillery battery", 1073741824, "M1A2 Abrams", 380000,
                "Two PzH 2000 howitzers. They hold position and shell enemy formations up to 3.6 km away, enemy howitzers first.",
                new GroundBattalionMember("PzH2000", -9, 0), new GroundBattalionMember("PzH2000", 9, 0)),
            new GroundBattalionEntry(EasternBatteryKind, "eastern_battery", "Eastern artillery battery", 536870912, "T-90A", 300000,
                "Two 2S19 Msta-S howitzers. They hold position and shell enemy formations up to 3.6 km away, enemy howitzers first.",
                new GroundBattalionMember("2S19MstaS", -9, 0), new GroundBattalionMember("2S19MstaS", 9, 0))
        };

        public static IEnumerable<GroundBattalionEntry> All { get { return Entries; } }

        // Fix55: which entry a group of surviving models came from (every model must fit in the entry's members).
        public static GroundBattalionEntry Infer(IList<string> models)
        {
            if (models == null || models.Count == 0) return null;
            foreach (var e in Entries)
            {
                var left = new List<string>();
                foreach (var m in e.Members) left.Add(m.Model);
                bool fits = models.Count <= left.Count;
                foreach (var m in models) if (fits && !left.Remove(m)) fits = false;
                if (fits) return e;
            }
            return null;
        }

        // Fix55: members missing from a group (by model), in the entry's slot order with their slot index.
        public static List<int> Missing(GroundBattalionEntry e, IList<string> alive)
        {
            var missing = new List<int>();
            if (e == null) return missing;
            var left = new List<string>(alive ?? new string[0]);
            for (int i = 0; i < e.Members.Length; i++)
                if (!left.Remove(e.Members[i].Model)) missing.Add(i);
            return missing;
        }

        public static long ReinforceCost(GroundBattalionEntry e, int count)
        {
            if (e == null || count <= 0) return 0;
            return (long)Math.Round(e.Purchase * ReinforceShare * count / e.Members.Length / 1000.0) * 1000;
        }

        public static GroundBattalionEntry Get(int kind)
        {
            foreach (var e in Entries) if (e.Kind == kind) return e;
            return null;
        }

        public static Vector3 SlotPosition(Vector3 centre, float yawDegrees, Vector2 offset)
        {
            double a = yawDegrees * Math.PI / 180;
            float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
            // Unity yaw: forward = (sin, 0, cos), right = (cos, 0, -sin).
            return centre + new Vector3(offset.X * cos + offset.Y * sin, 0, -offset.X * sin + offset.Y * cos);
        }

        // Candidate positions for one slot: the slot itself, then rings around it.
        public static IEnumerable<Vector3> SlotCandidates(Vector3 slot)
        {
            yield return slot;
            for (int ring = 1; ring <= SlotSearchRings; ring++)
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4 + (ring % 2) * Math.PI / 8;
                    yield return slot + new Vector3((float)Math.Sin(a), 0, (float)Math.Cos(a)) * (ring * SlotSearchStep);
                }
        }

        public static bool Allowed(GroundBattalionEntry e, int mask, int total, long funds, bool unlimited, out string reason)
        {
            reason = "";
            if (e == null) { reason = "Unknown battalion."; return false; }
            if ((mask & e.RequiredBit) == 0) { reason = "Research the " + e.RequiredName + " in Acquisitions > Offense first."; return false; }
            // Fix57: each battalion and battery has its own research node.
            if (!GroundResearch.Owned(e.Kind)) { reason = "Research the " + e.Name + " in Acquisitions > Offense first."; return false; }
            if (total + e.Members.Length > GroundPlayerArmorCatalog.SharedGroundLimit)
            { reason = "A " + e.Short.ToLowerInvariant() + " needs " + e.Members.Length + " free ground-unit slots (" + Math.Max(0, GroundPlayerArmorCatalog.SharedGroundLimit - total) + " of 12 free)."; return false; }
            if (!unlimited && funds < e.Purchase) { reason = "Insufficient military funds: " + e.Purchase.ToString("N0") + " required."; return false; }
            return true;
        }
    }
}
