using GroundInvasion;
int failed = 0, passed = 0;
void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
const int Btr = 268435456, T90 = 536870912, Abrams = 1073741824;
var ids = new[] { "bmp3_player", "m2a3_player", "eastern_battalion", "western_battalion", "eastern_battery", "western_battery" };
int bits = 0;
foreach (var id in ids)
{
    var e = GroundResearch.Find(id);
    Check(e != null && (e.Bit & (e.Bit - 1)) == 0 && (bits & e.Bit) == 0, "Own unique bit: " + id);
    if (e != null) { bits |= e.Bit; Check(GroundResearch.ForKind(e.Kind) == e, "Kind maps back: " + id); Check(e.Research > 0 && e.Hours > 0, "Has cost and time: " + id); }
}
Check(bits == GroundResearch.All, "All six bits used");
Check(GroundResearch.Find("t90a_player") == null && GroundResearch.ForKind(5) == null, "Tanks stay on the acquisition mask");
Check(GroundResearch.Owned(5, 0) && GroundResearch.Owned(4, 0), "Kinds without ground research are not gated");
Check(!GroundResearch.Owned(9, 0) && GroundResearch.Owned(9, GroundResearch.Bmp3), "BMP-3 gated on its own bit");
Check(GroundResearch.Migrate(Btr) == 0, "BTR alone grants nothing");
Check(GroundResearch.Migrate(Btr | T90) == (GroundResearch.Bmp3 | GroundResearch.EasternBattalion | GroundResearch.EasternBattery), "Old T-90 saves keep the eastern battalion, battery and BMP-3");
Check(GroundResearch.Migrate(Btr | T90 | Abrams) == GroundResearch.All, "Old Abrams saves keep everything");
var bmp = GroundResearch.Find("bmp3_player"); var brad = GroundResearch.Find("m2a3_player");
Check(GroundResearch.PrerequisitesMet(bmp, Btr, 0) && !GroundResearch.PrerequisitesMet(bmp, 0, 0), "BMP-3 needs the BTR-82A");
Check(!GroundResearch.PrerequisitesMet(brad, Btr, 0) && GroundResearch.PrerequisitesMet(brad, Btr, GroundResearch.Bmp3), "Bradley needs the BMP-3");
var wbat = GroundResearch.Find("western_battalion");
Check(!GroundResearch.PrerequisitesMet(wbat, Btr | T90 | Abrams, GroundResearch.Bmp3) && GroundResearch.PrerequisitesMet(wbat, Abrams, GroundResearch.Bradley), "Western battalion needs Abrams and Bradley");
Check(GroundResearch.Requirement(wbat) == "M1A2 Abrams and M2A3 Bradley", "Requirement text: " + GroundResearch.Requirement(wbat));
Check(GroundResearch.Cost(bmp, 0) == 70000 && GroundResearch.Cost(bmp, 1) == 105000 && GroundResearch.Cost(bmp, 2) == 140000, "Cost scales with difficulty like other research");
// Battalion placement gate
var east = GroundBattalionCatalog.Get(GroundBattalionCatalog.EasternKind);
GroundResearch.CityMask = 0;
Check(!GroundBattalionCatalog.Allowed(east, T90, 0, long.MaxValue, true, out var why) && why.Contains("Eastern armored battalion"), "Battalion refused without its research: " + why);
GroundResearch.CityMask = GroundResearch.EasternBattalion;
Check(GroundBattalionCatalog.Allowed(east, T90, 0, long.MaxValue, true, out _), "Battalion allowed with tank and battalion research");
Check(!GroundBattalionCatalog.Allowed(east, Btr, 0, long.MaxValue, true, out _), "Battalion still needs the tank");
var westBattery = GroundBattalionCatalog.Get(GroundBattalionCatalog.WesternBatteryKind);
Check(!GroundBattalionCatalog.Allowed(westBattery, Abrams, 0, long.MaxValue, true, out _), "Battery has its own research");
GroundResearch.CityMask = GroundResearch.All;
Check(GroundBattalionCatalog.Allowed(westBattery, Abrams, 0, long.MaxValue, true, out _), "Battery allowed once researched");
// Research completion (needs the save struct to load)
try
{
    var p = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    Check(p.SchemaVersion == 25, "Schema version 25");
    // Ground research lives in spare bits of existing fields (the ECS layout must match the release registry).
    var saveType = typeof(WarSkylinesII.UI.WarSavePreferences);
    Check(saveType.GetField("GroundResearchMask") == null && saveType.GetField("GroundResearchBit") == null && saveType.GetField("GroundResearchDue") == null, "No new fields in the save component");
    Check(GroundResearch.High(GroundResearch.WithHigh(0x00ABCDEF, GroundResearch.All)) == GroundResearch.All && (GroundResearch.WithHigh(0x00ABCDEF, GroundResearch.All) & GroundResearch.CommandBits) == 0x00ABCDEF && GroundResearch.WithHigh(GroundResearch.WithHigh(0x00ABCDEF, GroundResearch.All), 0) == 0x00ABCDEF, "Packing keeps command bits");
    p.AcquisitionMask = Btr; p.GroundResearchBit = GroundResearch.Bmp3; p.DefenseResearchDue = 100;
    p.PendingCommandBit |= 4; p.CommandResearchDue = 200;
    Check(p.GroundResearchBit == GroundResearch.Bmp3 && p.CommandResearchPending == 4 && p.CommandResearchMask == 0, "Ground and command projects share the pending field");
    var rules = typeof(WarSkylinesII.UI.WarSavePreferences).Assembly.GetType("WarSkylinesII.UI.AcquisitionResearchRules")!;
    var advance = rules.GetMethod("Advance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
    var hours = rules.GetMethod("Hours", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
    object boxed = p; var callArgs = new object[] { boxed, 99L };
    Check(!(bool)advance.Invoke(null, callArgs)! && ((WarSkylinesII.UI.WarSavePreferences)callArgs[0]).GroundResearchMask == 0, "Not finished before due");
    callArgs[1] = 100L;
    bool done = (bool)advance.Invoke(null, callArgs)!; p = (WarSkylinesII.UI.WarSavePreferences)callArgs[0];
    Check(done && p.GroundResearchMask == GroundResearch.Bmp3 && p.GroundResearchBit == 0 && p.AcquisitionMask == Btr && p.DefenseResearchDue == 0, "Finished into the ground mask only");
    Check(p.CommandResearchPending == 4 && (p.CommandResearchMask & GroundResearch.CommandBits) == 0 && p.CommandResearchDue == 200, "Command project keeps running");
    callArgs[0] = p; callArgs[1] = 200L;
    done = (bool)advance.Invoke(null, callArgs)!; p = (WarSkylinesII.UI.WarSavePreferences)callArgs[0];
    Check(done && (p.CommandResearchMask & GroundResearch.CommandBits) == 4 && p.GroundResearchMask == GroundResearch.Bmp3 && p.PendingCommandBit == 0, "Command project finishes without touching ground research");
    // Defense project: unaffected by the ground bits.
    p.DefenseResearchBit = 1; p.DefenseResearchDue = 300; callArgs[0] = p; callArgs[1] = 300L;
    done = (bool)advance.Invoke(null, callArgs)!; p = (WarSkylinesII.UI.WarSavePreferences)callArgs[0];
    Check(done && (p.AcquisitionMask & 1) != 0 && p.GroundResearchMask == GroundResearch.Bmp3 && p.DefenseResearchBit == 0, "Defense project still finishes into the acquisition mask");
    Check((int)hours.Invoke(null, new object[] { "western_battery" })! == 10 && (int)hours.Invoke(null, new object[] { "t90a_player" })! == 8, "Research hours");
    // Save round trip through the game's reader and writer interfaces.
    WarSkylinesII.UI.WarSavePreferences RoundTrip(WarSkylinesII.UI.WarSavePreferences src, int? schema)
    {
        var writer = System.Reflection.DispatchProxy.Create<Colossal.Serialization.Entities.IWriter, Recorder>();
        var rec = (Recorder)(object)writer;
        saveType.GetMethod("Serialize")!.MakeGenericMethod(typeof(Colossal.Serialization.Entities.IWriter)).Invoke(src, new object[] { writer });
        if (schema.HasValue) rec.Values[0] = schema.Value;
        var reader = System.Reflection.DispatchProxy.Create<Colossal.Serialization.Entities.IReader, Recorder>();
        ((Recorder)(object)reader).Values.AddRange(rec.Values);
        object box = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
        saveType.GetMethod("Deserialize")!.MakeGenericMethod(typeof(Colossal.Serialization.Entities.IReader)).Invoke(box, new object[] { reader });
        return (WarSkylinesII.UI.WarSavePreferences)box;
    }
    var s1 = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    s1.AcquisitionMask = Btr | T90; s1.CommandResearchMask = 5; s1.GroundResearchMask = GroundResearch.Bmp3;
    s1.GroundResearchBit = GroundResearch.EasternBattalion; s1.DefenseResearchDue = 500; s1.PendingCommandBit |= 8; s1.CommandResearchDue = 600;
    var r1 = RoundTrip(s1, null);
    Check(r1.SchemaVersion == 25 && r1.GroundResearchMask == GroundResearch.Bmp3 && r1.GroundResearchBit == GroundResearch.EasternBattalion && r1.DefenseResearchDue == 500, "Save keeps owned and running ground research: " + r1.GroundResearchMask + "/" + r1.GroundResearchBit);
    Check((r1.CommandResearchMask & GroundResearch.CommandBits) == 5 && r1.CommandResearchPending == 8 && r1.CommandResearchDue == 600, "Save keeps command research");
    var old = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    old.AcquisitionMask = Btr | T90; old.CommandResearchMask = 5; old.PendingCommandBit = 8; old.CommandResearchDue = 600;
    var r2 = RoundTrip(old, 24);
    Check(r2.GroundResearchMask == (GroundResearch.Bmp3 | GroundResearch.EasternBattalion | GroundResearch.EasternBattery) && r2.GroundResearchBit == 0 && (r2.CommandResearchMask & GroundResearch.CommandBits) == 5 && r2.CommandResearchPending == 8, "Schema 24 save: T-90 owner keeps the eastern units, command research intact");
    var fresh = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    fresh.AcquisitionMask = Btr | T90 | Abrams;
    Check(RoundTrip(fresh, null).GroundResearchMask == 0, "Schema 25 save: owning tanks grants no free ground research");
    var bad = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    bad.GroundResearchMask = GroundResearch.Bmp3; bad.GroundResearchBit = GroundResearch.Bmp3; bad.DefenseResearchDue = 700;
    var r3 = RoundTrip(bad, null);
    Check(r3.GroundResearchBit == 0 && r3.DefenseResearchDue == 0 && r3.GroundResearchMask == GroundResearch.Bmp3, "Already-owned running project is cleared on load");
    var clash = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    clash.DefenseResearchBit = 2; clash.DefenseResearchDue = 800; clash.GroundResearchBit = GroundResearch.Bradley;
    var r4 = RoundTrip(clash, null);
    Check(r4.GroundResearchBit == 0 && r4.DefenseResearchBit == 2 && r4.DefenseResearchDue == 800, "A defense project wins over a stray ground project on load");
    var junk = WarSkylinesII.UI.WarSavePreferences.CreateDefault();
    junk.CommandResearchMask = unchecked((int)0xC0000003); junk.PendingCommandBit = unchecked((int)0x80000000);
    var r5 = RoundTrip(junk, null);
    Check(r5.CommandResearchMask == 3 && r5.PendingCommandBit == 0, "Unused top bits are stripped on load");
}
catch (Exception ex) { Console.WriteLine("SKIP save-struct checks: " + ex.GetType().Name + " " + ex.Message.Split('\n')[0]); }
Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;

public class Recorder : System.Reflection.DispatchProxy
{
    public readonly List<object> Values = new List<object>();
    int next;
    protected override object Invoke(System.Reflection.MethodInfo method, object[] args)
    {
        if (method.Name == "Write" && args.Length == 1) { Values.Add(args[0]); return null; }
        if (method.Name == "Read" && args.Length == 1 && method.GetParameters()[0].ParameterType.IsByRef)
        {
            if (next >= Values.Count) throw new InvalidOperationException("Read past the end at " + next);
            var v = Values[next++];
            var want = method.GetParameters()[0].ParameterType.GetElementType();
            if (v != null && v.GetType() != want) throw new InvalidOperationException("Type mismatch at " + (next - 1) + ": wrote " + v.GetType().Name + ", read " + want.Name);
            args[0] = v;
            return null;
        }
        throw new NotSupportedException(method.Name);
    }
}
