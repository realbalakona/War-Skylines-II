using System;
using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    // Fix59: where a defending battalion fights from. Instead of sitting in the straight line it was placed in, a
    // battalion in contact deploys the way armour defends in practice:
    // - tanks form a staggered line facing the threat, 50 m apart, alternately 10 m forward and back, so one round
    //   or one burst of artillery cannot take out two of them and the enemy cannot range down the line;
    // - carriers (Bradley, BMP, BTR, Stryker) pull back up to 70 m behind the tanks (as far as their missiles still reach) and fire their missiles over them;
    // - after a couple of shots a vehicle backs off its firing position and moves about 20 m to an alternate one
    //   ("shoot and scoot"), then later returns, so the enemy's next shot lands where it was.
    // Pure geometry; the game decides whether a battalion is in contact and drives the vehicles there.
    public static class GroundBattlePositions
    {
        public const float TankSpacing = 50f, Stagger = 10f, CarrierSetback = 70f, CarrierSpacing = 45f;
        public const float AlternateSide = 18f, AlternateBack = 10f, MaximumShift = 140f, Settle = 8f;
        public const int ShotsPerPosition = 2;
        // Weapons have to reach from the battle position: the line moves up when it is beyond reach, and moves up
        // at most MaximumAdvance so the carriers (shorter reach) can still stand MinimumSetback behind the tanks.
        public const float MinimumSetback = 20f, MaximumAdvance = 100f;

        public sealed class Member
        {
            public int Id;
            public Vector3 Position;
            public bool Tank;
            // Distance from the threat this vehicle's weapons reach (0 = no limit).
            public float Reach;
        }

        public struct Slot
        {
            public int Id;
            public Vector3 Primary, Alternate;
        }

        static Vector3 Flat(Vector3 v) { v.Y = 0f; return v; }

        // Battle positions for one battalion facing 'threat'. Members keep their left-to-right order so no
        // vehicle drives across another; a member already close to its slot keeps where it is.
        public static List<Slot> Plan(IList<Member> members, Vector3 threat)
        {
            var slots = new List<Slot>();
            if (members == null || members.Count == 0) return slots;
            Vector3 centre = Vector3.Zero;
            foreach (var m in members) centre += m.Position;
            centre /= members.Count;
            var forward = Flat(threat - centre);
            if (forward.LengthSquared() < 1f) return slots;
            forward = Vector3.Normalize(forward);
            var right = new Vector3(forward.Z, 0f, -forward.X);
            var tanks = new List<Member>(); var carriers = new List<Member>();
            foreach (var m in members) (m.Tank ? tanks : carriers).Add(m);
            Comparison<Member> byLateral = (a, b) =>
            {
                int c = Vector3.Dot(a.Position - centre, right).CompareTo(Vector3.Dot(b.Position - centre, right));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            };
            tanks.Sort(byLateral); carriers.Sort(byLateral);
            // The line is anchored on the vehicles that form it (the tanks, or the carriers when there are none),
            // corrected for the stagger, so planning again from the deployed positions gives the same slots.
            var front = tanks.Count > 0 ? tanks : carriers;
            Vector3 anchor = Vector3.Zero;
            foreach (var m in front) anchor += m.Position;
            anchor /= front.Count;
            int even = (front.Count + 1) / 2, odd = front.Count / 2;
            anchor -= forward * (Stagger * (even - odd) / front.Count);
            // The tank line sits where the battalion is (moved up if out of reach); with no tanks the carriers hold the
            // line themselves.
            float carrierBack = tanks.Count > 0 ? CarrierSetback : 0f;
            float lineDistance = Vector3.Dot(Flat(threat - anchor), forward);
            float frontReach = Reach(front), carrierReach = Reach(carriers);
            // (slots off the centre line are a little further away: keep a few metres in hand)
            float distance = Math.Min(lineDistance, frontReach - Stagger - 4f);
            if (tanks.Count > 0 && carriers.Count > 0 && !float.IsPositiveInfinity(carrierReach))
            {
                float room = carrierReach - 2f - distance;
                if (room < MinimumSetback) { distance = Math.Max(distance - (MinimumSetback - room), Math.Min(distance, lineDistance - MaximumAdvance)); room = carrierReach - 2f - distance; }
                carrierBack = Math.Max(0f, Math.Min(CarrierSetback, room));
            }
            if (distance < lineDistance) anchor += forward * (lineDistance - distance);
            centre = anchor;
            for (int i = 0; i < tanks.Count; i++)
            {
                float lateral = (i - (tanks.Count - 1) * .5f) * TankSpacing;
                float ahead = (i % 2 == 0 ? Stagger : -Stagger);
                slots.Add(Make(tanks[i], centre + right * lateral + forward * ahead, forward, right, i));
            }
            for (int i = 0; i < carriers.Count; i++)
            {
                float lateral = (i - (carriers.Count - 1) * .5f) * CarrierSpacing;
                float ahead = -carrierBack + (tanks.Count == 0 ? (i % 2 == 0 ? Stagger : -Stagger) : 0f);
                slots.Add(Make(carriers[i], centre + right * lateral + forward * ahead, forward, right, i + 1));
            }
            return slots;
        }

        static float Reach(List<Member> list)
        {
            float r = float.PositiveInfinity;
            foreach (var m in list) if (m.Reach > 0f) r = Math.Min(r, m.Reach);
            return r;
        }

        static Slot Make(Member m, Vector3 at, Vector3 forward, Vector3 right, int index)
        {
            at.Y = m.Position.Y;
            if (Vector3.DistanceSquared(Flat(at), Flat(m.Position)) <= Settle * Settle) at = m.Position;
            if (Vector3.Distance(Flat(at), Flat(m.Position)) > MaximumShift)
            {
                // Never send a vehicle far across the map to tidy the line: move it part of the way.
                var d = Vector3.Normalize(Flat(at - m.Position));
                at = m.Position + d * MaximumShift;
            }
            // Every vehicle sidesteps the same way, so neighbours never close up on each other.
            var alternate = at + right * AlternateSide - forward * AlternateBack;
            return new Slot { Id = m.Id, Primary = at, Alternate = alternate };
        }

        // Shoot and scoot: after ShotsPerPosition shots from one position the vehicle switches to the other one.
        public sealed class Scoot
        {
            public int Shots;
            public bool OnAlternate;
            public float LastReload;
        }

        // Call once per check with the gun's reload timer; returns true when the vehicle should change position.
        public static bool Fired(Scoot s, float reloadRemaining)
        {
            if (s == null) return false;
            bool shot = reloadRemaining > s.LastReload + .5f; // the reload timer jumps up when a round goes
            s.LastReload = reloadRemaining;
            if (!shot) return false;
            s.Shots++;
            if (s.Shots < ShotsPerPosition) return false;
            s.Shots = 0;
            s.OnAlternate = !s.OnAlternate;
            return true;
        }

        public static Vector3 Current(Slot slot, Scoot s)
        {
            return s != null && s.OnAlternate ? slot.Alternate : slot.Primary;
        }
    }
}
