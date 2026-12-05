using System;

namespace GroundInvasion
{
    // Fix57: research entries for the ground units the 31-bit acquisition mask has no room for
    // (BMP-3, Bradley, both battalions and both artillery batteries). The save component cannot gain
    // fields, so owned bits live in CommandResearchMask bits 24-29 and a running project in
    // PendingCommandBit bits 24-29 (WarSavePreferences.GroundResearchMask / GroundResearchBit).
    // A ground project holds the shared defense slot, so only one defense or offense project runs at a
    // time; the UI sees it as defenseResearchBit = Pending | bit.
    public sealed class GroundResearchEntry
    {
        public readonly string Id, Name;
        public readonly int Bit, Kind, RequiredAcquisition, RequiredGround, Hours;
        public readonly long Research;
        public GroundResearchEntry(string id, string name, int bit, int kind, int requiredAcquisition, int requiredGround, long research, int hours)
        {
            Id = id; Name = name; Bit = bit; Kind = kind; RequiredAcquisition = requiredAcquisition; RequiredGround = requiredGround; Research = research; Hours = hours;
        }
    }

    public static class GroundResearch
    {
        public const int Bmp3 = 1, Bradley = 2, EasternBattalion = 4, WesternBattalion = 8, EasternBattery = 16, WesternBattery = 32, All = 63;
        public const int Pending = int.MinValue;
        // Command research uses bits 0-23 of its fields; ground research is stored in bits 24-29.
        public const int Shift = 24, CommandBits = 0xFFFFFF, StoredBits = CommandBits | (All << Shift);
        const int Btr = 268435456, T90 = 536870912, Abrams = 1073741824;

        static readonly GroundResearchEntry[] Entries =
        {
            new GroundResearchEntry("bmp3_player", "BMP-3", Bmp3, 9, Btr, 0, 140000, 6),
            new GroundResearchEntry("m2a3_player", "M2A3 Bradley", Bradley, 10, Btr, Bmp3, 170000, 7),
            new GroundResearchEntry("eastern_battalion", "Eastern armored battalion", EasternBattalion, GroundBattalionCatalog.EasternKind, T90, Bmp3, 260000, 8),
            new GroundResearchEntry("western_battalion", "Western armored battalion", WesternBattalion, GroundBattalionCatalog.WesternKind, Abrams, Bradley, 340000, 10),
            new GroundResearchEntry("eastern_battery", "2S19 Msta-S battery", EasternBattery, GroundBattalionCatalog.EasternBatteryKind, T90, 0, 240000, 8),
            new GroundResearchEntry("western_battery", "PzH 2000 battery", WesternBattery, GroundBattalionCatalog.WesternBatteryKind, Abrams, EasternBattery, 320000, 10)
        };

        // Ground research of the loaded city. WarDebugUISystem and GroundInvasionSystem refresh it from the
        // city's preferences; placement checks read it.
        public static int CityMask;

        public static GroundResearchEntry Find(string id)
        {
            if (id == null) return null;
            id = id.Trim();
            foreach (var e in Entries)
                if (string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase))
                    return e;
            return null;
        }

        public static GroundResearchEntry ForKind(int kind)
        {
            foreach (var e in Entries)
                if (e.Kind == kind)
                    return e;
            return null;
        }

        public static int High(int field) { return (field >> Shift) & All; }
        public static int WithHigh(int field, int ground) { return (field & ~(All << Shift)) | ((ground & All) << Shift); }

        public static bool Encoded(int researchBit) { return researchBit < 0; }
        public static int Decode(int researchBit) { return researchBit & All; }

        // A kind with no ground entry is governed by the acquisition mask alone.
        public static bool Owned(int kind, int groundMask)
        {
            var e = ForKind(kind);
            return e == null || (groundMask & e.Bit) != 0;
        }

        public static bool Owned(int kind) { return Owned(kind, CityMask); }

        public static bool PrerequisitesMet(GroundResearchEntry e, int acquisitionMask, int groundMask)
        {
            return e != null && (acquisitionMask & e.RequiredAcquisition) == e.RequiredAcquisition && (groundMask & e.RequiredGround) == e.RequiredGround;
        }

        public static string Requirement(GroundResearchEntry e)
        {
            if (e == null) return "";
            var parts = new System.Collections.Generic.List<string>();
            if ((e.RequiredAcquisition & Btr) != 0) parts.Add("BTR-82A");
            if ((e.RequiredAcquisition & T90) != 0) parts.Add("T-90A");
            if ((e.RequiredAcquisition & Abrams) != 0) parts.Add("M1A2 Abrams");
            foreach (var other in Entries)
                if ((e.RequiredGround & other.Bit) != 0) parts.Add(other.Name);
            return string.Join(" and ", parts);
        }

        public static long Cost(GroundResearchEntry e, int difficulty)
        {
            if (e == null) return 0;
            double scale = difficulty <= 0 ? 0.5 : difficulty >= 2 ? 1.0 : 0.75;
            return Math.Max(0L, (long)Math.Round(e.Research * scale, MidpointRounding.AwayFromZero));
        }

        // Saves from before Fix57 unlocked these with the tank research; keep what the player already had.
        public static int Migrate(int acquisitionMask)
        {
            int mask = 0;
            if ((acquisitionMask & T90) != 0) mask |= Bmp3 | EasternBattalion | EasternBattery;
            if ((acquisitionMask & Abrams) != 0) mask |= Bradley | WesternBattalion | WesternBattery;
            return mask;
        }
    }
}
