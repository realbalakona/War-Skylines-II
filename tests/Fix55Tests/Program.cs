// Fix55 checks: guard mode, battalion selection helpers, reinforcement catalog, batteries and counter-battery targeting.
using System.Numerics;
using GroundInvasion;
GroundResearch.CityMask = GroundResearch.All;
int pass = 0, fail = 0; var results = new List<object>();
void Check(bool ok, string name) { if (ok) pass++; else fail++; results.Add(new { name, passed = ok }); Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }
GroundCommandUnit Unit(int id, float x, float z, int group = 0, bool guard = true) => new GroundCommandUnit { Id = id, Name = "T-90A", Position = new Vector3(x, 0, z), Radius = 6.9f, Group = group, Guard = guard };
GroundFormationInput Enemy(object token, float x, float z, int firstId = 100, int n = 3) { var f = new GroundFormationInput { Token = token, Name = "Armored formation" }; for (int i = 0; i < n; i++) f.Members.Add(new GroundCommandUnit { Id = firstId + i, Position = new Vector3(x + i * 8, 0, z), Radius = 5 }); return f; }

// --- Guard mode ---
var s = new GroundCommandState(); var tokenA = new object(); var tokenB = new object();
var players = new List<GroundCommandUnit> { Unit(1, 0, 0, 1), Unit(2, 10, 0, 1), Unit(3, 0, 2000, 0, false), Unit(4, 0, 1200, 2) };
s.Sync(players, new List<GroundFormationInput>());
Check(!s.Orders.Any(), "No enemy: guarding units stay idle");
s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0) });
var o1 = s.Order(1);
Check(o1 != null && o1.Auto && !o1.Destination.HasValue && s.Order(2) != null && s.Order(2).Auto, "Guarding battalion engages a formation within 350 m of the circle");
Check(s.Order(3) == null, "A unit set to hold position is not sent");
Check(s.Order(4) == null, "A guarding unit far from the enemy stays at its post");
Check(s.HasPost(1) && s.Message.StartsWith("Guard:"), "Guard remembers the post and reports it");
players[0].Position = new Vector3(250, 0, 0);
s.Sync(players, new List<GroundFormationInput>());
var back = s.Order(1);
Check(back != null && back.Auto && back.Destination.HasValue && Vector3.Distance(back.Destination.Value, Vector3.Zero) < .01f, "When the formation is gone the unit drives back to its post");
s.CompleteMove(1, back.Revision, "arrived");
Check(s.Order(1) == null && !s.HasPost(1), "Arriving back clears the post");
players[1].Position = new Vector3(12, 0, 0); s.Sync(players, new List<GroundFormationInput>());
Check(s.Order(2) == null && !s.HasPost(2), "A unit already at its post needs no return order");
// Manual orders win over guard.
s.Begin(); s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0) });
s.Select(4, false); s.Click(new Vector3(0, 0, 1500), false, false);
var manual = s.Order(4);
s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0) });
Check(manual != null && !manual.Auto && s.Order(4) == manual, "A player move order is not replaced by guard");
// Cancel quiets guard for the current formation only.
s.Select(1, false); s.Cancel();
s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0) });
Check(s.Order(1) == null, "Cancelling stops guard from re-engaging the same formation");
s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0), Enemy(tokenB, 250, 300, 200) });
Check(s.Order(1) != null && s.Order(1).Auto && s.Find(s.Order(1).FormationId) != null, "A new formation is engaged again after a cancel");
players[0].Guard = false; s.Sync(players, new List<GroundFormationInput> { Enemy(tokenA, 300, 0), Enemy(tokenB, 250, 300, 200) });
Check(s.Order(1) == null, "Switching to hold position drops the automatic order");

// --- Selection helpers ---
var t = new GroundCommandState(); t.Begin();
var team = new List<GroundCommandUnit> { Unit(1, 0, 0, 1, false), Unit(2, 10, 0, 1, false), Unit(3, 20, 0, 2, false), Unit(4, 30, 0, 2, false), Unit(5, 40, 0, 0, false) };
t.Sync(team, new List<GroundFormationInput>());
Check(t.SelectGroup(2, false) && t.SelectedIds.OrderBy(x => x).SequenceEqual(new[] { 3, 4 }), "SelectGroup selects the whole battalion");
Check(t.SelectGroup(1, true) && t.SelectedIds.Count == 4, "Adding another battalion keeps the first");
Check(t.SelectGroup(1, true) && t.SelectedIds.Count == 2, "Adding a selected battalion again removes it");
Check(!t.SelectGroup(9, false), "Unknown battalion number selects nothing");
t.AddWaypoint(new Vector3(1, 0, 1)); t.AddWaypoint(new Vector3(2, 0, 2));
Check(t.UndoWaypoint() && t.PendingRoute.Count == 1 && t.PendingRoute[0].X == 1, "Undo removes only the last route point");
Check(t.UndoWaypoint() && !t.UndoWaypoint(), "Undo with no route points does nothing");
t.Sync(team, new List<GroundFormationInput> { Enemy(tokenA, 500, 0), Enemy(tokenB, 0, 900, 200) });
Check(t.Nearest(Vector3.Zero) != null && t.Nearest(Vector3.Zero).Center.X > 400, "Nearest finds the closest formation");

// --- Catalog: batteries, reinforcement, saved kinds ---
var east = GroundBattalionCatalog.Get(11); var west = GroundBattalionCatalog.Get(12);
var wb = GroundBattalionCatalog.Get(GroundBattalionCatalog.WesternBatteryKind); var eb = GroundBattalionCatalog.Get(GroundBattalionCatalog.EasternBatteryKind);
Check(wb != null && wb.Battery && wb.Members.Length == 2 && wb.Members.All(m => m.Model == "PzH2000"), "Western battery is two PzH 2000");
Check(eb != null && eb.Battery && eb.Members.All(m => m.Model == "2S19MstaS") && !east.Battery && !west.Battery, "Eastern battery is two 2S19; battalions are not batteries");
Check(GroundPlayerArmorCatalog.IsArtillery(17) && GroundPlayerArmorCatalog.IsArtillery(18) && GroundPlayerArmorCatalog.BattalionOnly(17) && GroundPlayerArmorCatalog.Kind("PzH2000") == 17, "Howitzers are player catalog entries placed only with a battery");
Check(new[] { 1, 2, 3, 4, 5, 6, 9, 10, 17, 18 }.All(GroundPlayerArmorCatalog.SavedKind) && new[] { 0, 7, 8, 11, 12, 13, 14, 15, 16, 19 }.All(k => !GroundPlayerArmorCatalog.SavedKind(k)), "Only vehicle kinds are valid save records");
Check(GroundBattalionCatalog.Allowed(wb, 1073741824, 10, long.MaxValue, true, out _) && !GroundBattalionCatalog.Allowed(wb, 1073741824, 11, long.MaxValue, true, out var why) && why.Contains("2 free"), "A battery needs 2 free slots and says so");
Check(GroundBattalionCatalog.Infer(new[] { "T90A", "BMP3" }) == east && GroundBattalionCatalog.Infer(new[] { "M2A3Bradley" }) == west && GroundBattalionCatalog.Infer(new[] { "PzH2000" }) == wb, "Group type is inferred from the surviving models");
Check(GroundBattalionCatalog.Infer(new[] { "T90A", "M1A2Abrams" }) == null && GroundBattalionCatalog.Infer(new[] { "T90A", "T90A", "T90A" }) == null, "Mixed or oversized groups have no type");
var missing = GroundBattalionCatalog.Missing(east, new[] { "T90A", "BMP3", "BTR82A" });
Check(missing.Count == 2 && east.Members[missing[0]].Model == "T90A" && east.Members[missing[1]].Model == "BMP3", "Missing members are found by model and slot");
Check(GroundBattalionCatalog.ReinforceCost(east, 1) == 51000 && GroundBattalionCatalog.ReinforceCost(west, 5) == 340000 && GroundBattalionCatalog.ReinforceCost(east, 0) == 0, "Reinforcement costs 70% of each vehicle's share");

// --- Counter-battery targeting ---
var origin = Vector3.Zero;
var c = new List<GroundBatteryTargeting.Candidate> {
    new() { Id = 1, Position = new Vector3(800, 0, 0) },
    new() { Id = 2, Position = new Vector3(3000, 0, 0), Howitzer = true },
    new() { Id = 3, Position = new Vector3(500, 0, 0), Velocity = new Vector3(6, 0, 0), Howitzer = true },
    new() { Id = 4, Position = new Vector3(4000, 0, 0), Howitzer = true },
    new() { Id = 5, Position = new Vector3(100, 0, 0), Howitzer = true } };
Check(GroundBatteryTargeting.Choose(origin, c.Where(x => x.Id != 3).ToList(), 0)?.Id == 2, "Enemy howitzers in range come first, even when farther");
Check(GroundBatteryTargeting.Choose(origin, c.Where(x => x.Id != 2 && x.Id != 3).ToList(), 0)?.Id == 1, "Too far and too close targets are skipped");
Check(GroundBatteryTargeting.Choose(origin, c.Where(x => x.Id != 2).ToList(), 0)?.Id == 3, "Fix55d: a moving enemy howitzer in range is engaged");
var two = new List<GroundBatteryTargeting.Candidate> { new() { Id = 7, Position = new Vector3(1000, 0, 0) }, new() { Id = 8, Position = new Vector3(1500, 0, 0) } };
Check(GroundBatteryTargeting.Choose(origin, two, 8)?.Id == 8 && GroundBatteryTargeting.Choose(origin, two, 0)?.Id == 7, "A battery keeps its current target over a slightly nearer one");
Check(GroundBatteryTargeting.Choose(origin, new List<GroundBatteryTargeting.Candidate>(), 0) == null, "No candidates, no target");
Check(GroundBatteryTargeting.BatteryRange > GroundArtilleryWeapons.MaximumEngagementRange, "Batteries outrange the enemy howitzers");

// --- Fix55d: hotkeys follow the list (batteries included) ---
GroundCommandUnit Gun(int id, float x, float z, int group, int escort = 0) => new GroundCommandUnit { Id = id, Name = "2S19 Msta-S", Position = new Vector3(x, 0, z), Radius = 6.2f, Group = group, Guard = true, Battery = true, Escort = escort };
var mixed = new List<GroundCommandUnit> { Gun(20, 0, -60, 4), Unit(10, 0, 0, 3), Gun(21, 10, -60, 4), Unit(11, 10, 0, 3), Unit(12, 20, 0, 3), Unit(13, 30, 0, 3), Unit(14, 40, 0, 3) };
Check(GroundCommandState.HotkeyGroups(mixed).SequenceEqual(new[] { 3, 4 }), "Fix55d: Alt+1 = battalion 3, Alt+2 = battery 4 (list order, batteries included)");

// --- Fix55d: batteries are selectable; attached howitzers come with their battalion ---
var b = new GroundCommandState(); b.Begin(); b.Sync(mixed, new List<GroundFormationInput>());
Check(b.SelectGroup(4, false) && b.SelectedIds.OrderBy(x => x).SequenceEqual(new[] { 20, 21 }), "Fix55d: selecting a battery selects both howitzers");
var attached = new List<GroundCommandUnit> { Gun(20, 0, -60, 4, 3), Unit(10, 0, 0, 3), Gun(21, 10, -60, 4, 3), Unit(11, 10, 0, 3), Unit(12, 20, 0, 3), Unit(13, 30, 0, 3), Unit(14, 40, 0, 3) };
b.Sync(attached, new List<GroundFormationInput>());
Check(b.SelectGroup(3, false) && b.SelectedIds.Count == 7 && b.SelectedIds.Contains(20) && b.SelectedIds.Contains(21), "Fix55d: selecting a battalion also selects its attached howitzers");
Check(!attached.Any(u => u.Battery && b.Order(u.Id) != null), "Fix55d: a battery never guards by itself");
b.Click(new Vector3(0, 0, 500), false, false);
var lead = b.Order(10); var gun20 = b.Order(20); var gun21 = b.Order(21);
Check(lead != null && lead.Destination.HasValue && Math.Abs(lead.Destination.Value.Z - 500) < 3, "Fix55d: the battalion drives to the clicked point");
Check(gun20 != null && gun21 != null && gun20.Destination.Value.Z > 380 && gun20.Destination.Value.Z < 420 && gun21.Destination.Value.Z > 380 && gun21.Destination.Value.Z < 420, "Fix55d: attached howitzers stop about 100 m behind the battalion's destination");
// Attack: tanks attack, howitzers get a fire mission on the same formation and stay put (in range).
var enemyNear = Enemy(tokenA, 0, 1500, 300);
b.Sync(attached, new List<GroundFormationInput> { enemyNear });
var fid = b.Formations.First().Id;
b.SelectGroup(3, false); b.Record(fid);
Check(b.Order(10) != null && b.Order(10).FormationId == fid && b.FireMission(20) == fid && b.Order(20) == null, "Fix55d: an attack order sends the tanks and gives the attached battery a fire mission");
var far = new List<GroundCommandUnit> { Gun(30, 0, -3000, 5) };
var bf = new GroundCommandState(); bf.Begin(); bf.Sync(far, new List<GroundFormationInput> { Enemy(tokenB, 0, 2500, 400) });
bf.SelectGroup(5, false); bf.Record(bf.Formations.First().Id);
var move = bf.Order(30);
Check(bf.FireMission(30) != 0 && move != null && move.Destination.HasValue && Math.Abs(Vector3.Distance(move.Destination.Value, bf.Formations.First().Center) - GroundCommandState.InRange) < 5, "Fix55d: a battery out of range drives to 3 km from the target, keeping its fire mission");

// --- Fix55d: forced target, moving targets, range ---
var forced = new List<GroundBatteryTargeting.Candidate> { new() { Id = 1, Position = new Vector3(800, 0, 0), Howitzer = true }, new() { Id = 2, Position = new Vector3(2500, 0, 0), Velocity = new Vector3(8, 0, 0) } };
Check(GroundBatteryTargeting.ChooseForced(origin, forced, 0, new HashSet<int> { 2 })?.Id == 2 && GroundBatteryTargeting.ChooseForced(origin, forced, 0, new HashSet<int> { 99 })?.Id == 1, "Fix55d: a fire mission shells its formation first, otherwise automatic");
var gravity = new Vector3(0, -9.81f, 0);
var gunDef = GroundArtilleryWeapons.Profile("PzH2000").Main;
var column = new GroundBatteryTargeting.Candidate { Id = 7, Position = new Vector3(0, 1, 2000), Velocity = new Vector3(8, 0, 0) };
var aim = GroundBatteryTargeting.Lead(Vector3.Zero, column.Position, column.Velocity, gravity);
double flight = GroundBatteryTargeting.FlightTime(Vector3.Zero, aim, gravity);
Check(GroundBatteryTargeting.Choose(Vector3.Zero, new List<GroundBatteryTargeting.Candidate> { column }, 0)?.Id == 7 && Math.Abs(aim.X - 8 * flight) < 2 && GroundArtilleryWeapons.Charge(gunDef, Vector3.Zero, aim, gravity), "Fix55d: a battery fires on a column moving 8 m/s at 2 km, aiming where it will be (" + aim.X.ToString("0") + " m ahead)");
var distant = new GroundBatteryTargeting.Candidate { Id = 8, Position = new Vector3(0, 30, 3300) };
Check(GroundBatteryTargeting.Choose(Vector3.Zero, new List<GroundBatteryTargeting.Candidate> { distant }, 0)?.Id == 8 && GroundArtilleryWeapons.Charge(gunDef, Vector3.Zero, distant.Position, gravity), "Fix55d: a battery fires on a stationary target at 3.3 km (30 m uphill)");

// --- Fix55d: return to base after the wave ---
var home = new List<GroundCommandUnit> { Unit(40, 0, 0, 6), Unit(41, 10, 0, 6) };
var homeHeading = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1.2f); home[0].Rotation = homeHeading;
var r = new GroundCommandState(); r.Begin(); r.Sync(home, new List<GroundFormationInput>());
Check(r.HomeOf(40).HasValue && Vector3.Distance(r.HomeOf(40).Value, Vector3.Zero) < .01f, "Fix55d: home is where a unit stands while no enemy is on the map");
r.Sync(home, new List<GroundFormationInput> { Enemy(tokenA, 0, 1000, 500) });
r.Select(40, false); r.Click(new Vector3(300, 0, 600), false, false);
home[0].Position = new Vector3(280, 0, 590); home[0].Rotation = Quaternion.Identity; home[1].Position = new Vector3(310, 0, 590);
r.Sync(home, new List<GroundFormationInput> { Enemy(tokenA, 0, 1000, 500) });
r.Sync(home, new List<GroundFormationInput>());
var ret = r.Order(40);
Check(ret != null && ret.Status == GroundCommandState.ReturningStatus && Vector3.Distance(ret.Destination.Value, Vector3.Zero) < .01f && r.Order(41) != null && r.Order(41).Status == GroundCommandState.ReturningStatus, "Fix55d: after the wave every unit that went out drives back home (Returning to base)");
r.CompleteMove(40, ret.Revision, "arrived"); Quaternion face;
Check(r.TakeFacing(40, out face) && Math.Abs(face.Y - homeHeading.Y) < 1e-4 && !r.TakeFacing(40, out face), "Fix55d: back home the unit turns to its home heading");
home[0].Position = Vector3.Zero; r.Sync(home, new List<GroundFormationInput>());
r.Select(40, false); r.Click(new Vector3(-200, 0, 0), false, false); home[0].Position = new Vector3(-200, 0, 0); r.CompleteMove(40, r.Order(40).Revision, "arrived"); r.Sync(home, new List<GroundFormationInput>());
Check(Vector3.Distance(r.HomeOf(40).Value, new Vector3(-200, 0, 0)) < .01f, "Fix55d: moving a unit while no enemy is on the map moves its home");

// --- Fix57: a vehicle that can no longer fight withdraws home once; a player order wins ---
var wd = new List<GroundCommandUnit> { Unit(50, 0, 0, 7), Unit(51, 10, 0, 7) };
var w = new GroundCommandState(); w.Begin(); w.Sync(wd, new List<GroundFormationInput>());
w.Sync(wd, new List<GroundFormationInput> { Enemy(tokenA, 0, 900, 600) });
w.Select(50, false); w.Click(new Vector3(0, 0, 500), false, false);
wd[0].Position = new Vector3(0, 0, 400); wd[0].Withdraw = true; wd[0].WithdrawNote = "gunner killed, fire";
w.Sync(wd, new List<GroundFormationInput> { Enemy(tokenA, 0, 900, 600) });
Check(w.Order(50) != null && w.Order(50).Destination.HasValue && w.Order(50).Destination.Value.Z > 400, "Fix57: a damaged vehicle with a player move order keeps that order");
w.Cancel(); w.Sync(wd, new List<GroundFormationInput> { Enemy(tokenA, 0, 900, 600) });
var wo = w.Order(50);
Check(wo != null && wo.Auto && wo.Status == GroundCommandState.WithdrawingStatus + "gunner killed, fire" && Vector3.Distance(wo.Destination.Value, Vector3.Zero) < .01f && w.Order(51) == null, "Fix57: without an order of its own it withdraws home (Withdrawing: gunner killed, fire)");
var rev = wo.Revision; w.Sync(wd, new List<GroundFormationInput> { Enemy(tokenA, 0, 900, 600) });
Check(w.Order(50) != null && w.Order(50).Revision == rev && w.IsWithdrawn(50), "Fix57: the withdrawal is issued once, not every tick");
w.Select(50, false); w.Click(new Vector3(100, 0, 300), false, false);
w.Sync(wd, new List<GroundFormationInput> { Enemy(tokenA, 0, 900, 600) });
Check(w.Order(50) != null && !w.Order(50).Auto, "Fix57: a new player order overrides the withdrawal");

System.IO.File.WriteAllText("fix55-results.json", System.Text.Json.JsonSerializer.Serialize(new { checks = pass + fail, passed = pass, failed = fail, results }));
Console.WriteLine($"{pass} passed, {fail} failed");
return fail == 0 ? 0 : 1;
