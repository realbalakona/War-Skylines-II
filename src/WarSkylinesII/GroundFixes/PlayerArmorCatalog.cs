using System;
using System.Collections.Generic;

namespace GroundInvasion
{
    public sealed class PlayerArmorEntry
    {
        public readonly int Kind, Bit, Prerequisite, Hours;
        public readonly string Id, Model, Name;
        public readonly long Purchase, Research;
        public readonly float Radius;
        public readonly ArmorClass Armor;
        public PlayerArmorEntry(int kind, string id, string model, string name, int bit, int prerequisite, long purchase, long research, int hours, float radius, ArmorClass armor)
        {
            Kind = kind;
            Id = id;
            Model = model;
            Name = name;
            Bit = bit;
            Prerequisite = prerequisite;
            Purchase = purchase;
            Research = research;
            Hours = hours;
            Radius = radius;
            Armor = armor;
        }
    }

    public static class GroundPlayerArmorCatalog
    {
        // Fix54: battalions place several of one type, so only the shared 12-slot save limit remains.
        public const int AcquisitionMask = int.MaxValue, ArmoredLimit = 12, PerTypeLimit = 12, SharedGroundLimit = 12;
        static readonly PlayerArmorEntry[] Entries =
        {
            new PlayerArmorEntry(4, "btr82a_player", "BTR82A", "BTR-82A", 268435456, 0, 45000, 90000, 4, 4.58f, ArmorClass.Light),
            new PlayerArmorEntry(5, "t90a_player", "T90A", "T-90A", 536870912, 268435456, 110000, 220000, 8, 6.90f, ArmorClass.Heavy),
            new PlayerArmorEntry(6, "m1a2_player", "M1A2Abrams", "M1A2 Abrams", 1073741824, 536870912, 150000, 300000, 10, 6.67f, ArmorClass.Heavy),
            // Fix54: the enemy-wave BMP-3 and Bradley on the player's team. They come only with a battalion and are
            // unlocked by that battalion's tank research, so they reuse its acquisition bit.
            new PlayerArmorEntry(9, "bmp3_player", "BMP3", "BMP-3", 536870912, 268435456, 70000, 0, 0, 4.4f, ArmorClass.Light),
            new PlayerArmorEntry(10, "m2a3_player", "M2A3Bradley", "M2A3 Bradley", 1073741824, 536870912, 85000, 0, 0, 4.4f, ArmorClass.Light),
            // Fix55: self-propelled howitzers on the player's team, placed only as an artillery battery. They hold
            // position and fire back at enemy formations (counter-battery) from up to BatteryRange.
            new PlayerArmorEntry(17, "pzh2000_player", "PzH2000", "PzH 2000", 1073741824, 536870912, 190000, 0, 0, 6.2f, ArmorClass.Heavy),
            new PlayerArmorEntry(18, "2s19_player", "2S19MstaS", "2S19 Msta-S", 536870912, 268435456, 150000, 0, 0, 6.2f, ArmorClass.Heavy)
        };
        public static bool BattalionOnly(int kind) { return kind == 9 || kind == 10 || kind == 17 || kind == 18; }
        // Fix55: battery howitzers are not commanded like armor; they fire on their own.
        public static bool IsArtillery(int kind) { return kind == 17 || kind == 18; }
        public static bool IsArtilleryModel(string model) { var e = Find(model); return e != null && IsArtillery(e.Kind); }
        // Record kinds that are real vehicles (11-16 are purchase or command kinds, never saved).
        public static bool SavedKind(int kind) { return kind >= 1 && kind <= 6 || kind == 9 || kind == 10 || kind == 17 || kind == 18; }
        public static PlayerArmorEntry Get(int kind)
        {
            foreach (var e in Entries)
                if (e.Kind == kind)
                    return e;
            return null;
        }

        public static PlayerArmorEntry Find(string id)
        {
            if (id == null)
                return null;
            id = id.Trim();
            foreach (var e in Entries)
                if (string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase) || string.Equals(e.Model, id, StringComparison.Ordinal))
                    return e;
            return null;
        }

        public static int Kind(string model)
        {
            var e = Find(model);
            return e == null ? 0 : e.Kind;
        }

        public static int Bit(string id)
        {
            var e = Find(id);
            return e == null || BattalionOnly(e.Kind) ? 0 : e.Bit;
        }

        public static int Prerequisite(string id)
        {
            var e = Find(id);
            return e == null || BattalionOnly(e.Kind) ? 0 : e.Prerequisite;
        }

        public static int Hours(string id)
        {
            var e = Find(id);
            return e == null || BattalionOnly(e.Kind) ? 0 : e.Hours;
        }

        public static string Model(int kind)
        {
            var e = Get(kind);
            return e == null ? null : e.Model;
        }

        public static string Profile(int kind)
        {
            var e = Get(kind);
            return e == null ? null : e.Id;
        }

        public static int KindBit(int kind)
        {
            var e = Get(kind);
            return e == null ? 0 : e.Bit;
        }

        public static ArmorClass ModelArmor(string model)
        {
            var e = Find(model);
            return e == null ? ArmorClass.Light : e.Armor;
        }

        public static float Radius(float original, int kind)
        {
            if (GroundBattalionCatalog.Get(kind) != null)
                return GroundBattalionCatalog.FootprintRadius;
            var e = Get(kind);
            return e == null ? original : e.Radius;
        }

        public static bool Allowed(int kind, int mask, int total, int armored, int same, long funds, bool unlimited, out string reason)
        {
            var e = Get(kind);
            reason = "";
            if (e == null)
            {
                reason = "Unknown armored unit.";
                return false;
            }

            if ((mask & e.Bit) == 0)
            {
                reason = "Research " + e.Name + " in Acquisitions > Offense first.";
                return false;
            }

            if (total >= SharedGroundLimit || armored >= ArmoredLimit || same >= PerTypeLimit)
            {
                reason = "Ground-unit limit reached (12 shared slots).";
                return false;
            }

            if (!unlimited && funds < e.Purchase)
            {
                reason = "Insufficient military funds.";
                return false;
            }

            return true;
        }

        public static void Configure(GroundVehicle v, string model)
        {
            var e = Find(model);
            if (e == null || v == null || v.Team != GroundTeam.Defender || v.Armor != e.Armor)
                throw new InvalidOperationException("Invalid player armored-unit configuration");
            GroundWeaponRuntime.Register(v, e.Model);
            GroundArmorRuntime.Register(v, e.Model);
            GroundATAmmoRuntime.Register(v, e.Model);
            GroundWeaponRuntime.State(v).TargetClass = GroundTargetClass.OtherDefense;
            v.Target = null;
            v.Trigger = false;
            v.Mount.HullVelocity = System.Numerics.Vector3.Zero;
        }
    }

    // Used by native placement; tests inject failure at the same transaction boundaries.
    public static class GroundPlayerArmorPurchase
    {
        public static bool Commit(PlayerArmorEntry entry, Func<bool> validate, Func<GroundVehicle> create, Func<long, bool> charge, Action<long> refund, Action<GroundVehicle> remove, Action persist, bool unlimited, out string reason)
        {
            reason = "";
            GroundVehicle unit = null;
            long paid = 0;
            try
            {
                if (entry == null || !validate())
                {
                    reason = "Placement rejected before purchase.";
                    return false;
                }

                unit = create();
                if (unit == null || unit.Team != GroundTeam.Defender || unit.Armor != entry.Armor)
                    throw new InvalidOperationException("Invalid friendly armored vehicle factory");
                if (!charge(entry.Purchase))
                {
                    remove(unit);
                    unit = null;
                    reason = "Funds changed; nothing purchased.";
                    return false;
                }

                paid = unlimited ? 0 : entry.Purchase;
                persist();
                reason = entry.Name + " placed and saved. Holds position until ordered.";
                return true;
            }
            catch (Exception error)
            {
                // Compensation steps are independent: one failed cleanup must not prevent refund.
                try
                {
                    if (unit != null)
                        remove(unit);
                }
                catch
                {
                }

                try
                {
                    if (paid > 0)
                        refund(paid);
                }
                catch
                {
                }

                try
                {
                    persist();
                }
                catch
                {
                }

                reason = "Placement failed: " + error.GetBaseException().Message;
                return false;
            }
        }
    }
}
