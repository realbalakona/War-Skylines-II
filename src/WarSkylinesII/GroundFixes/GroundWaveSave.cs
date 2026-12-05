using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
namespace GroundInvasion
{
    // Fix51 (rewrite plan item 7): a live enemy wave is saved with the game and resumes after loading.
    //
    // No new ECS component is possible without a type-registry entry, so the wave travels inside the
    // existing WarGroundArmorSave blob. GroundArmorCodec.Encode/Decode are replaced by EncodeArmor/DecodeArmor:
    // the armor part is byte-identical to the original format, and a wave section (own magic, version and
    // checksum) is appended only while a wave is live. A save made without a live wave is therefore exactly
    // what the previous build wrote. A save made during an attack cannot be read by builds before Fix51.
    public sealed class WaveUnitRecord
    {
        public ArmorClass Armor;
        public int Model = -1;
        public Vector3 Position, Spawn;
        public float Yaw, Speed, Health = 100f, Reload;
        public bool MobilityDisabled, HasArmorState, Truncated;
        public int Hits;
        public float RunningGear = 100f, Engine = 100f, Fuel = 100f, Ammunition = 100f, FireRemaining, FireAge;
        public bool FuelIgnited, AmmoIgnited;
        public readonly List<Vector3> Route = new List<Vector3>();
    }

    public sealed class WaveRecord
    {
        public int WaveNumber, Exited;
        public Vector3 Objective;
        public float WaveAge;
        public double DeployHours, CityHours;
        public bool Arrived, Retreating;
        public readonly List<WaveUnitRecord> Units = new List<WaveUnitRecord>();
    }

    public static class GroundWaveSave
    {
        public const int ArmorMagic = 1380011335, ArmorVersion = 1, ArmorMaxBytes = 1024;
        public const int Magic = 0x31564157, Version = 1, MaxUnits = 24, MaxRoutePoints = 256;
        public const int MaxBytes = 65536, MaxSectionBytes = MaxBytes - ArmorMaxBytes;
        const float MaxCoordinate = 100000f;

        // Wave section written with the next armor save; null when no wave is live. Replaced as a whole,
        // so a save on another thread always sees one complete section.
        public static byte[] Current;

        static readonly object Gate = new object();
        static WaveRecord pending;
        static byte[] pendingBytes;
        static long pendingStamp;
        public static string LastError = "";
        public static int Encodes, WaveEncodes, Decodes, WaveDecodes;

        public static void WaveFinished(InvasionWaveController wave) { Current = null; }

        // ---- armor blob (original format) plus the optional wave section ----
        public static byte[] EncodeArmor(IList<GroundArmorSnapshot> records)
        {
            if (records == null || records.Count > 12) throw new InvalidDataException("Armor record count");
            using (var memory = new MemoryStream())
            using (var writer = new BinaryWriter(memory))
            {
                writer.Write(ArmorMagic);
                writer.Write(ArmorVersion);
                writer.Write(records.Count);
                foreach (var record in records)
                {
                    if (!record.Valid) throw new InvalidDataException("Armor record");
                    writer.Write(record.Kind);
                    writer.Write(record.X);
                    writer.Write(record.Y);
                    writer.Write(record.Z);
                    writer.Write(record.Hits);
                    writer.Write(record.RackMask);
                    writer.Write(record.RunningGear);
                    writer.Write(record.Engine);
                    writer.Write(record.Fuel);
                    writer.Write(record.Ammunition);
                    writer.Write(record.FireRemaining);
                    writer.Write(record.FireAge);
                    writer.Write(record.FuelIgnited);
                    writer.Write(record.AmmoIgnited);
                }
                Encodes++;
                var wave = Current;
                if (wave != null && wave.Length >= 12 && wave.Length <= MaxSectionBytes)
                {
                    writer.Write(wave);
                    WaveEncodes++;
                }
                writer.Flush();
                return memory.ToArray();
            }
        }

        public static List<GroundArmorSnapshot> DecodeArmor(byte[] data)
        {
            lock (Gate) { pending = null; pendingBytes = null; }
            Decodes++;
            if (data == null || data.Length < 12 || data.Length > MaxBytes) throw new InvalidDataException("Armor payload length");
            var list = new List<GroundArmorSnapshot>();
            int end;
            using (var memory = new MemoryStream(data))
            using (var reader = new BinaryReader(memory))
            {
                if (reader.ReadInt32() != ArmorMagic || reader.ReadInt32() != ArmorVersion) throw new InvalidDataException("Armor save version");
                int count = reader.ReadInt32();
                if (count < 0 || count > 12) throw new InvalidDataException("Armor record count");
                for (int i = 0; i < count; i++)
                {
                    var item = new GroundArmorSnapshot
                    {
                        Kind = reader.ReadInt32(),
                        X = reader.ReadSingle(),
                        Y = reader.ReadSingle(),
                        Z = reader.ReadSingle(),
                        Hits = reader.ReadInt32(),
                        RackMask = reader.ReadInt32(),
                        RunningGear = reader.ReadSingle(),
                        Engine = reader.ReadSingle(),
                        Fuel = reader.ReadSingle(),
                        Ammunition = reader.ReadSingle(),
                        FireRemaining = reader.ReadSingle(),
                        FireAge = reader.ReadSingle(),
                        FuelIgnited = reader.ReadBoolean(),
                        AmmoIgnited = reader.ReadBoolean()
                    };
                    if (!item.Valid) throw new InvalidDataException("Armor record");
                    list.Add(item);
                }
                end = (int)memory.Position;
            }
            if (end == data.Length)
            {
                if (end > ArmorMaxBytes) throw new InvalidDataException("Armor payload length");
                return list;
            }
            int rest = data.Length - end;
            // Anything after the armor records that is not a wave section is rejected exactly as before.
            if (rest < 12 || BitConverter.ToInt32(data, end) != Magic) throw new InvalidDataException("Armor trailing data");
            // A damaged wave section never costs the armor records: the wave is dropped and reported.
            try
            {
                var record = Read(data, end, rest);
                var copy = new byte[rest];
                Buffer.BlockCopy(data, end, copy, 0, rest);
                lock (Gate) { pending = record; pendingBytes = copy; pendingStamp = Stopwatch.GetTimestamp(); }
                WaveDecodes++;
            }
            catch (InvalidDataException error) { LastError = "Saved wave ignored: " + error.Message; }
            catch (EndOfStreamException) { LastError = "Saved wave ignored: section is cut short"; }
            catch (ArgumentException error) { LastError = "Saved wave ignored: " + error.Message; }
            return list;
        }

        // The wave decoded by the most recent load, if it is no older than maxAgeSeconds. Taking it clears it.
        public static WaveRecord TakePending(double maxAgeSeconds, out byte[] bytes)
        {
            lock (Gate)
            {
                var record = pending; bytes = pendingBytes;
                double age = (Stopwatch.GetTimestamp() - pendingStamp) / (double)Stopwatch.Frequency;
                pending = null; pendingBytes = null;
                if (record == null || age > maxAgeSeconds) { bytes = null; return null; }
                return record;
            }
        }

        public static bool HasPending { get { lock (Gate) return pending != null; } }

        // ---- wave section ----
        static uint Hash(byte[] data, int offset, int count)
        {
            uint hash = 2166136261;
            for (int i = 0; i < count; i++) { hash ^= data[offset + i]; hash *= 16777619; }
            return hash;
        }

        static bool F(float x, float lo, float hi) { return !float.IsNaN(x) && !float.IsInfinity(x) && x >= lo && x <= hi; }
        static bool D(double x, double lo, double hi) { return !double.IsNaN(x) && !double.IsInfinity(x) && x >= lo && x <= hi; }
        static bool P(Vector3 v) { return F(v.X, -MaxCoordinate, MaxCoordinate) && F(v.Y, -MaxCoordinate, MaxCoordinate) && F(v.Z, -MaxCoordinate, MaxCoordinate); }
        static void W(BinaryWriter w, Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        static Vector3 R(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }

        public static string Problem(WaveRecord record)
        {
            if (record == null) return "no record";
            if (record.WaveNumber < 0 || record.WaveNumber > 10000000) return "wave number";
            if (!P(record.Objective)) return "objective";
            if (!F(record.WaveAge, 0, 1e7f)) return "wave age";
            if (!D(record.DeployHours, 0, 1e6) || !D(record.CityHours, 0, 1e6)) return "raid clock";
            if (record.Exited < 0 || record.Exited > 1000) return "exited count";
            if (record.Units.Count < 1 || record.Units.Count > MaxUnits) return "unit count";
            foreach (var u in record.Units)
            {
                if (u == null) return "unit";
                if (u.Armor != ArmorClass.Heavy && u.Armor != ArmorClass.Light) return "armor class";
                if (u.Model < -1 || u.Model > 15) return "model";
                if (!P(u.Position) || !P(u.Spawn)) return "unit position";
                if (!F(u.Yaw, -10, 10) || !F(u.Speed, 0, 100) || !F(u.Health, 0.001f, 100) || !F(u.Reload, 0, 120)) return "unit condition";
                if (u.HasArmorState && (u.Hits < 0 || u.Hits > 100000 || !F(u.RunningGear, 0, 100) || !F(u.Engine, 0, 100) || !F(u.Fuel, 0, 100) || !F(u.Ammunition, 0, 100) || !F(u.FireRemaining, 0, 120) || !F(u.FireAge, 0, 1200))) return "armor state";
                if (u.Route.Count > MaxRoutePoints) return "route length";
                foreach (var p in u.Route) if (!P(p)) return "route point";
            }
            return null;
        }

        public static byte[] Write(WaveRecord record)
        {
            string problem = Problem(record);
            if (problem != null) throw new InvalidDataException("Wave record: " + problem);
            // Routes share what is left of the size limit; a route cut short is marked and searched again on load.
            int fixedBytes = 64 + record.Units.Count * 96;
            int routeBudget = Math.Max(0, Math.Min(MaxRoutePoints, (MaxSectionBytes - fixedBytes) / (12 * record.Units.Count)));
            using (var memory = new MemoryStream())
            using (var w = new BinaryWriter(memory))
            {
                w.Write(Magic); w.Write(Version);
                w.Write(record.WaveNumber); W(w, record.Objective); w.Write(record.WaveAge);
                w.Write(record.DeployHours); w.Write(record.CityHours); w.Write(record.Arrived); w.Write(record.Retreating); w.Write(record.Exited);
                w.Write(record.Units.Count);
                foreach (var u in record.Units)
                {
                    w.Write((byte)u.Armor); w.Write((sbyte)u.Model);
                    W(w, u.Position); W(w, u.Spawn);
                    w.Write(u.Yaw); w.Write(u.Speed); w.Write(u.Health); w.Write(u.Reload); w.Write(u.MobilityDisabled);
                    w.Write(u.HasArmorState);
                    if (u.HasArmorState)
                    {
                        w.Write(u.Hits); w.Write(u.RunningGear); w.Write(u.Engine); w.Write(u.Fuel); w.Write(u.Ammunition);
                        w.Write(u.FireRemaining); w.Write(u.FireAge); w.Write(u.FuelIgnited); w.Write(u.AmmoIgnited);
                    }
                    int points = Math.Min(u.Route.Count, routeBudget);
                    w.Write(u.Truncated || points < u.Route.Count);
                    w.Write((ushort)points);
                    for (int i = 0; i < points; i++) W(w, u.Route[i]);
                }
                w.Flush();
                var body = memory.ToArray();
                w.Write(Hash(body, 0, body.Length));
                w.Flush();
                var result = memory.ToArray();
                if (result.Length > MaxSectionBytes) throw new InvalidDataException("Wave section too large");
                return result;
            }
        }

        public static WaveRecord Read(byte[] data, int offset, int count)
        {
            if (data == null || offset < 0 || count < 16 || offset + count > data.Length || count > MaxSectionBytes) throw new InvalidDataException("Wave section length");
            if ((uint)BitConverter.ToInt32(data, offset + count - 4) != Hash(data, offset, count - 4)) throw new InvalidDataException("Wave section checksum");
            var record = new WaveRecord();
            using (var memory = new MemoryStream(data, offset, count - 4))
            using (var r = new BinaryReader(memory))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("Wave section magic");
                if (r.ReadInt32() != Version) throw new InvalidDataException("Wave section version");
                record.WaveNumber = r.ReadInt32(); record.Objective = R(r); record.WaveAge = r.ReadSingle();
                record.DeployHours = r.ReadDouble(); record.CityHours = r.ReadDouble(); record.Arrived = r.ReadBoolean(); record.Retreating = r.ReadBoolean(); record.Exited = r.ReadInt32();
                int units = r.ReadInt32();
                if (units < 1 || units > MaxUnits) throw new InvalidDataException("Wave unit count");
                for (int k = 0; k < units; k++)
                {
                    var u = new WaveUnitRecord();
                    byte armor = r.ReadByte();
                    if (armor > 1) throw new InvalidDataException("Wave armor class");
                    u.Armor = (ArmorClass)armor; u.Model = r.ReadSByte();
                    u.Position = R(r); u.Spawn = R(r);
                    u.Yaw = r.ReadSingle(); u.Speed = r.ReadSingle(); u.Health = r.ReadSingle(); u.Reload = r.ReadSingle(); u.MobilityDisabled = r.ReadBoolean();
                    u.HasArmorState = r.ReadBoolean();
                    if (u.HasArmorState)
                    {
                        u.Hits = r.ReadInt32(); u.RunningGear = r.ReadSingle(); u.Engine = r.ReadSingle(); u.Fuel = r.ReadSingle(); u.Ammunition = r.ReadSingle();
                        u.FireRemaining = r.ReadSingle(); u.FireAge = r.ReadSingle(); u.FuelIgnited = r.ReadBoolean(); u.AmmoIgnited = r.ReadBoolean();
                    }
                    u.Truncated = r.ReadBoolean();
                    int points = r.ReadUInt16();
                    if (points > MaxRoutePoints) throw new InvalidDataException("Wave route length");
                    for (int i = 0; i < points; i++) u.Route.Add(R(r));
                    record.Units.Add(u);
                }
                if (memory.Position != memory.Length) throw new InvalidDataException("Wave section trailing data");
            }
            string problem = Problem(record);
            if (problem != null) throw new InvalidDataException("Wave record: " + problem);
            return record;
        }
    }
}
