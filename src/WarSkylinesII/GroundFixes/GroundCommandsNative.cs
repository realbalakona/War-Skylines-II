using System;
using System.Collections.Generic;
using System.Diagnostics;
using Vector3 = System.Numerics.Vector3;
using System.Runtime.CompilerServices;
using GroundInvasion;
using GroundInvasion.Unity;
using Newtonsoft.Json;
using Unity.Entities;
using UnityEngine;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using Tool = WarSkylinesII.GroundIntegration.GroundDefensePlacementTool;
using UVector = UnityEngine.Vector3;
using UObject = UnityEngine.Object;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundDefensePlacementTool;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        // Embedded under the host: uses already tracked units, never an ECS discovery query.
        internal static class GroundCommandsNative
        {
            sealed class FormationView
            {
                public string id, name;
                public int count;
                public float radius;
            }

            sealed class OrderView
            {
                public int unitId;
                public string formationId;
                public bool move;
                public long revision;
                public int targetId;
                public string status;
            }

            sealed class CommandView
            {
                public bool mode;
                public bool available;
                public int selectedUnitId;
                public string selectedName, message;
                public List<FormationView> formations;
                public List<OrderView> orders;
                // Fix54
                public List<int> selectedIds;
                public int routePoints;
                public List<BattalionView> battalions;
                // Fix55
                public List<GroupView> groups;
                public AlertView alert;
                public int slotsUsed, slotsTotal;
            }

            sealed class GroupView
            {
                public int id, kind, alive, size, missing, hotkey, attached;
                public string name, status;
                public bool battery, guard, selected, reinforce;
                public long reinforceCost;
                public string reinforceReason;
                public List<string> vehicles;
            }

            sealed class AlertView
            {
                public bool active, artillery;
                public string name, formationId;
                public int count, distance;
                public string nearest;
            }

            sealed class BattalionView
            {
                public int kind;
                public string id, name, description, requires;
                public long cost;
                public bool place;
                public string reason;
            }

            sealed class Context
            {
                public readonly GroundCommandState State = new GroundCommandState();
                public Entity City;
                public readonly List<GroundCommandUnit> Players = new List<GroundCommandUnit>();
                public readonly List<GroundFormationInput> Inputs = new List<GroundFormationInput>();
                public readonly GroundFormationInput Wave = new GroundFormationInput();
                public readonly HashSet<int> LiveIds = new HashSet<int>();
                public LineRenderer Enemy, Selected, Order;
                public Material Material;
                public bool VisualFailed;
                public readonly UVector[] Ring = new UVector[97], Ray = new UVector[2], Path = new UVector[GroundCommandState.MaxWaypoints + 2];
                public readonly List<LineRenderer> Rings = new List<LineRenderer>(), Paths = new List<LineRenderer>();
                public LineRenderer Pending;
            }

            static readonly ConditionalWeakTable<Host, Context> Contexts = new ConditionalWeakTable<Host, Context>();
            static Context Get(Host h)
            {
                Context c;
                if (!Contexts.TryGetValue(h, out c))
                {
                    c = new Context
                    {
                        City = h.sessionCity
                    };
                    Contexts.Add(h, c);
                }

                if (c.City != h.sessionCity)
                {
                    CancelMode(h);
                    Dispose(c);
                    c.State.Reset();
                    c.City = h.sessionCity;
                    c.VisualFailed = false;
                }

                return c;
            }

            static Context Sync(Host h)
            {
                var c = Get(h);
                if (!h.CityReady || h.combat == null || h.waves == null)
                {
                    CancelMode(h);
                    c.State.Reset();
                    Dispose(c);
                    return c;
                }

                c.Players.Clear();
                c.LiveIds.Clear();
                foreach (var v in h.antiTanks)
                {
                    GroundVehicleVisual visual;
                    if (v.Health <= 0 || v.Team != GroundTeam.Defender || !h.visuals.TryGetValue(v.Id, out visual))
                        continue;
                    var e = GroundPlayerArmorCatalog.Find(visual.ModelName);
                    if (e != null)
                    {
                        c.LiveIds.Add(v.Id);
                        // Fix55d: howitzers can be selected and moved (Battery); they never guard and are not sent to attack.
                        bool artillery = GroundPlayerArmorCatalog.IsArtillery(e.Kind);
                        int group = GroundBattalionGroups.Of(h, v.Id);
                        c.Players.Add(new GroundCommandUnit { Id = v.Id, Name = e.Name, Position = v.Mount.HullPosition, Radius = e.Radius, Group = group, Guard = !artillery && !GroundBattalionGroups.Hold(h, group), Battery = artillery, Rotation = v.Mount.HullRotation, Withdraw = !artillery && GroundHullSystem.NeedsWithdraw(v), WithdrawNote = GroundHullSystem.Brief(v) });
                    }
                }
                GroundBattalionGroups.Prune(h, c.LiveIds);
                // Fix55d: a battery travels with the battalion it is attached to (nearest free battalion by default).
                GroundBattalionGroups.Attach(h);
                foreach (var p in c.Players) if (p.Battery && p.Group != 0) p.Escort = GroundBattalionGroups.AttachedTo(h, p.Group);

                c.Inputs.Clear();
                c.Wave.Members.Clear();
                if (h.waves.State == InvasionWaveState.Active && h.waves.Units.Count > 0)
                {
                    c.Wave.Token = h.waves.Units[0].Vehicle;
                    bool battery=GroundArtilleryStaging.Group(h.waves);
                    c.Wave.Name=battery?"Artillery formation":"Armored formation";
                    c.Wave.MinimumRadius=battery?GroundArtilleryCombat.DefenseRadius:0;
                    c.Wave.FixedCenter=battery?GroundArtilleryStaging.Center(h.waves):(Vector3?)null;
                    c.Wave.FixedRadius=battery;
                    foreach (var u in h.waves.Units)
                        if (u.Outcome == GroundUnitOutcome.Moving && u.Vehicle.Health > 0 && u.Vehicle.Team == GroundTeam.Invader && h.combat.FindVehicle(u.Vehicle.Id) == u.Vehicle)
                            c.Wave.Members.Add(new GroundCommandUnit { Id = u.Vehicle.Id, Position = u.Vehicle.Mount.HullPosition, Radius = u.Movement.Radius });
                    c.Inputs.Add(c.Wave);
                }

                c.State.Sync(c.Players, c.Inputs);
                return c;
            }

            public static GroundCommandState State(Host h) { return Sync(h).State; }
            public static GroundCommandState Current(Host h) { return Get(h).State; }

            // Fix55 trigger values (GroundDefense): 1000+n select group n, 1100+n add/remove it, 2000+n camera to it,
            // 3000+n reinforce it, 4000+n toggle guard/hold, 5000 camera to the enemy, 5001 send the nearest battalion,
            // 5002 send the selection, 5003 undo the last route point.
            public const int SelectGroupBase = 1000, AddGroupBase = 1100, FocusGroupBase = 2000, ReinforceBase = 3000, StanceBase = 4000,
                FocusEnemy = 5000, SendNearest = 5001, SendSelected = 5002, UndoPoint = 5003, AttachBase = 6000;

            static bool OpenMode(Host h, Context c)
            {
                if (c.State.Mode) return true;
                if (c.VisualFailed) { h.PlacementMessage = "Formation indicators are unavailable; see the mod log."; return false; }
                var t = h.World.GetOrCreateSystemManaged<Tool>();
                t.Begin(7);
                if (t.Active && t.Kind == 7) c.State.Begin();
                return c.State.Mode;
            }

            static void Focus(Host h, Vector3 p, string what)
            {
                if (Game.CameraController.TryGet(out var camera) && camera != null)
                {
                    camera.pivot = new UVector(p.X, p.Y, p.Z);
                    h.PlacementMessage = "Camera moved to " + what + ".";
                }
                else h.PlacementMessage = "Game camera is not ready.";
            }

            static List<GroundVehicle> Members(Host h, int group)
            {
                foreach (var pair in GroundBattalionGroups.List(h)) if (pair.Key == group) return pair.Value;
                return null;
            }

            static bool Extended(Host h, Context c, int kind)
            {
                if (kind >= SelectGroupBase && kind < SelectGroupBase + 200)
                {
                    bool add = kind >= AddGroupBase;
                    int group = kind - (add ? AddGroupBase : SelectGroupBase);
                    if (OpenMode(h, c)) c.State.SelectGroup(group, add);
                    h.PlacementMessage = c.State.Message;
                    return true;
                }
                if (kind >= FocusGroupBase && kind < FocusGroupBase + 1000)
                {
                    var members = Members(h, kind - FocusGroupBase);
                    if (members == null || members.Count == 0) { h.PlacementMessage = "That group has no vehicles left."; return true; }
                    var centre = Vector3.Zero; foreach (var v in members) centre += v.Mount.HullPosition;
                    Focus(h, centre / members.Count, "group " + (kind - FocusGroupBase));
                    return true;
                }
                if (kind >= ReinforceBase && kind < ReinforceBase + 1000)
                {
                    string message;
                    GroundBattalionNative.Reinforce(h, kind - ReinforceBase, out message);
                    h.PlacementMessage = message;
                    if (message.Length > 0) c.State.Notify(message);
                    return true;
                }
                if (kind >= StanceBase && kind < StanceBase + 1000)
                {
                    int group = kind - StanceBase;
                    if (GroundBattalionGroups.ToggleHold(h, group))
                    {
                        string text = GroundBattalionGroups.Hold(h, group) ? "Battalion " + group + " holds position: it only fires from where it stands." : "Battalion " + group + " guards its area: it engages enemies within " + (int)GroundCommandState.GuardRadius + " m and then returns.";
                        c.State.Notify(text); h.PlacementMessage = text;
                        Sync(h);
                    }
                    return true;
                }
                if (kind >= AttachBase && kind < AttachBase + 1000)
                {
                    // Fix55d: DETACH / ATTACH a battery from / to a battalion.
                    int group = kind - AttachBase;
                    if (GroundBattalionGroups.ToggleAttach(h, group))
                    {
                        int lead = GroundBattalionGroups.AttachedTo(h, group);
                        string text = lead != 0 ? "Battery " + group + " attached to battalion " + lead + ": it moves with it and shells its targets." : "Battery " + group + " detached; select it on its own (its Alt key) to move it.";
                        c.State.Notify(text); h.PlacementMessage = text;
                        Sync(h);
                    }
                    return true;
                }
                if (kind == FocusEnemy)
                {
                    GroundFormationCircle enemy = null; foreach (var g in c.State.Formations) { enemy = g; break; }
                    if (enemy == null) h.PlacementMessage = "No enemy formation is active."; else Focus(h, enemy.Center, enemy.Name.ToLowerInvariant());
                    return true;
                }
                if (kind == SendNearest || kind == SendSelected)
                {
                    GroundFormationCircle enemy = null; foreach (var g in c.State.Formations) { enemy = g; break; }
                    if (enemy == null) { h.PlacementMessage = "No enemy formation is active."; return true; }
                    if (!OpenMode(h, c)) return true;
                    if (kind == SendNearest || c.State.SelectedIds.Count == 0)
                    {
                        // Nearest battalion (or single vehicle) to the enemy circle.
                        GroundCommandUnit best = null; double d = double.MaxValue;
                        foreach (var p in c.Players) { if (p.Battery) continue; double x = IncrementalNavigation.Distance(p.Position, enemy.Center); if (x < d) { d = x; best = p; } }
                        if (best == null) { h.PlacementMessage = "You have no armor to send."; return true; }
                        c.State.Select(best.Id, false);
                    }
                    c.State.Record(enemy.Id);
                    h.PlacementMessage = c.State.Message;
                    return true;
                }
                if (kind == UndoPoint)
                {
                    c.State.UndoWaypoint();
                    h.PlacementMessage = c.State.Message;
                    return true;
                }
                return false;
            }

            // Fix55 hotkeys, polled once per frame: Alt+1..9 selects the battalion or battery in that place of the list (Shift adds), Alt+A selects all
            // armor, Backspace removes the last drawn route point. Plain number keys stay with the game speed.
            public static void Hotkeys(Host h)
            {
                if (!h.CityReady) return;
                var keys = UnityEngine.InputSystem.Keyboard.current;
                if (keys == null || Game.Input.InputManager.instance == null || Game.Input.InputManager.instance.hasInputFieldFocus) return;
                var c = Get(h);
                bool alt = keys.altKey.isPressed;
                if (alt)
                {
                    var digits = new[] { keys.digit1Key, keys.digit2Key, keys.digit3Key, keys.digit4Key, keys.digit5Key, keys.digit6Key, keys.digit7Key, keys.digit8Key, keys.digit9Key };
                    for (int i = 0; i < digits.Length; i++)
                        if (digits[i].wasPressedThisFrame)
                        {
                            Sync(h);
                            var order = HotkeyGroups(h, c);
                            if (i < order.Count) Request(h, (keys.shiftKey.isPressed ? AddGroupBase : SelectGroupBase) + order[i]);
                            else h.PlacementMessage = "No battalion or battery on Alt+" + (i + 1) + ".";
                            return;
                        }
                    if (keys.aKey.wasPressedThisFrame) { Request(h, SelectAllKind); return; }
                }
                if (c.State.Mode && keys.backspaceKey.wasPressedThisFrame) Request(h, UndoPoint);
            }

            // Fix55d: battalions AND batteries in group order (the panel list order): the order Alt+1..9 uses.
            static List<int> HotkeyGroups(Host h, Context c) { return GroundCommandState.HotkeyGroups(c.Players); }

            public static bool Request(Host h, int kind)
            {
                if (kind != 7 && kind != 8 && kind != SelectAllKind && kind != ClearRouteKind && kind < SelectGroupBase)
                    return false;
                var c = Sync(h);
                if (h.CityReady && kind >= SelectGroupBase)
                    return Extended(h, c, kind) || true;
                if (!h.CityReady)
                {
                    h.PlacementMessage = "Load a city before selecting units.";
                    return true;
                }

                // Fix54: select every armored unit (opens selection if needed), or drop the route being drawn.
                if (kind == ClearRouteKind)
                {
                    c.State.ClearRoute();
                    h.PlacementMessage = c.State.Message;
                    return true;
                }
                if (kind == SelectAllKind)
                {
                    if (!c.State.Mode && !c.VisualFailed)
                    {
                        var t = h.World.GetOrCreateSystemManaged<Tool>();
                        t.Begin(7);
                        if (t.Active && t.Kind == 7) c.State.Begin();
                    }
                    c.State.SelectAll();
                    h.PlacementMessage = c.State.Message;
                    return true;
                }

                if (kind == 8)
                {
                    c.State.Cancel();
                    h.PlacementMessage = c.State.Message;
                    return true;
                }

                if (c.VisualFailed)
                {
                    h.PlacementMessage = "Formation indicators are unavailable; see the mod log.";
                    return true;
                }

                var tool = h.World.GetOrCreateSystemManaged<Tool>();
                tool.Begin(7);
                if (!tool.Active || tool.Kind != 7)
                    return true;
                c.State.Begin();
                h.PlacementMessage = c.State.Message;
                return true;
            }

            public static void Exit(Host h)
            {
                Context c;
                if (Contexts.TryGetValue(h, out c))
                {
                    c.State.Exit();
                    if (c.Selected != null)
                        c.Selected.gameObject.SetActive(false);
                    if (c.Order != null)
                        c.Order.gameObject.SetActive(false);
                    HideFrom(c.Rings, 0); HideFrom(c.Paths, 0);
                    if (c.Pending != null) c.Pending.gameObject.SetActive(false);
                }
            }

            public const int SelectAllKind = 13, ClearRouteKind = 14;

            public static void Click(Host h, Vector3 point, bool add = false, bool waypoint = false)
            {
                var c = Sync(h);
                if (c.VisualFailed)
                    return;
                c.State.Click(point, false, false, add, waypoint);
                h.PlacementMessage = c.State.Message;
            }

            public static void Reset(Host h)
            {
                Context c;
                if (!Contexts.TryGetValue(h, out c))
                    return;
                CancelMode(h);
                Dispose(c);
                c.State.Reset();
                Contexts.Remove(h);
            }

            static void CancelMode(Host h)
            {
                var tool = h.World.GetExistingSystemManaged<Tool>();
                if (tool != null && tool.Kind == 7)
                    tool.Cancel();
            }

            static void Dispose(Context c)
            {
                var all = new List<LineRenderer> { c.Enemy, c.Selected, c.Order, c.Pending };
                all.AddRange(c.Rings); all.AddRange(c.Paths);
                c.Rings.Clear(); c.Paths.Clear(); c.Pending = null;
                foreach (var r in all)
                    if (r != null)
                    {
                        if (r.sharedMaterial != null && r.sharedMaterial != c.Material)
                            UObject.Destroy(r.sharedMaterial);
                        UObject.Destroy(r.gameObject);
                    }

                if (c.Material != null)
                    UObject.Destroy(c.Material);
                c.Enemy = c.Selected = c.Order = null;
                c.Material = null;
            }

            static LineRenderer Line(Context c, string name, float width)
            {
                if (c.Material == null)
                {
                    var shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
                    if (shader == null)
                        throw new InvalidOperationException("No supported formation-indicator shader");
                    c.Material = new Material(shader)
                    {
                        hideFlags = HideFlags.DontSave
                    };
                    if (c.Material.HasProperty("_ZTest"))
                        c.Material.SetInt("_ZTest", 8);
                }

                var obj = new GameObject(name)
                {
                    hideFlags = HideFlags.DontSave
                };
                var line = obj.AddComponent<LineRenderer>();
                line.sharedMaterial = new Material(c.Material)
                {
                    hideFlags = HideFlags.DontSave
                };
                line.useWorldSpace = true;
                line.widthMultiplier = width;
                line.loop = false;
                return line;
            }

            static UVector Point(Host h, Vector3 p, bool surface)
            {
                float height, depth;
                Vector3 normal;
                if (surface && h.environment.Surface(p, out height, out normal, out depth))
                    p.Y = height + Math.Max(0, depth);
                return new UVector(p.X, p.Y + .25f, p.Z);
            }

            static void Ring(Host h, Context c, LineRenderer line, Vector3 center, float radius, Color color, bool surface)
            {
                if (line == null)
                    return;
                for (int i = 0; i < 97; i++)
                {
                    double angle = i * Math.PI * 2 / 96;
                    var p = center + new Vector3((float)Math.Sin(angle) * radius, 0, (float)Math.Cos(angle) * radius);
                    c.Ring[i] = Point(h, p, surface);
                }

                line.positionCount = 97;
                line.SetPositions(c.Ring);
                ColorLine(line, color);
                line.gameObject.SetActive(true);
            }

            static void ColorLine(LineRenderer line, Color color)
            {
                line.startColor = line.endColor = color;
                foreach (var property in new[]
                {
                    "_BaseColor",
                    "_Color",
                    "_UnlitColor"
                }

                )
                    if (line.sharedMaterial.HasProperty(property))
                        line.sharedMaterial.SetColor(property, color);
            }

            static Vector3? OrderDestination(GroundCommandState state,GroundRecordedOrder order)
            {
                if(order.Destination.HasValue)return order.Destination;
                var group=state.Find(order.FormationId);
                return group==null?(Vector3?)null:group.Center;
            }

            // Fix54: one ring per selected vehicle, each selected vehicle's order path (through its drawn route),
            // and the route currently being drawn. Line renderers are pooled per city.
            static LineRenderer Pooled(Context c, List<LineRenderer> pool, int index, string name, float width)
            {
                while (pool.Count <= index) pool.Add(Line(c, name, width));
                return pool[index];
            }

            static void HideFrom(List<LineRenderer> pool, int index)
            {
                for (int i = index; i < pool.Count; i++) if (pool[i] != null) pool[i].gameObject.SetActive(false);
            }

            static void Path(Host h, Context c, LineRenderer line, Vector3 from, List<Vector3> points, Vector3? end, Color color, bool surface)
            {
                int n = 0;
                c.Path[n++] = Point(h, from, surface);
                if (points != null) foreach (var p in points) if (n < c.Path.Length - 1) c.Path[n++] = Point(h, p, surface);
                if (end.HasValue) c.Path[n++] = Point(h, end.Value, surface);
                line.positionCount = n;
                for (int i = 0; i < n; i++) line.SetPosition(i, c.Path[i]);
                ColorLine(line, color);
                line.gameObject.SetActive(n > 1);
            }

            static void Draw(Host h, Context c)
            {
                GroundFormationCircle group = null;
                foreach (var g in c.State.Formations)
                {
                    group = g;
                    break;
                }

                bool any = c.State.Mode && c.State.SelectedIds.Count > 0;
                if (group == null && c.Enemy != null)
                    c.Enemy.gameObject.SetActive(false);
                if (!any)
                {
                    HideFrom(c.Rings, 0); HideFrom(c.Paths, 0);
                    if (c.Pending != null) c.Pending.gameObject.SetActive(false);
                }
                if (group == null && !any)
                    return;
                PlanningFrameBudget.Begin(UnityEngine.Time.frameCount);
                if (PlanningFrameBudget.Remaining <= 0)
                    return;
                long start = Stopwatch.GetTimestamp();
                bool surface = h.environment != null && h.environment.BeginFrame();
                try
                {
                    if (group != null)
                    {
                        if (c.Enemy == null)
                            c.Enemy = Line(c, "WSII enemy formation indicator (non-targetable)", 1.1f);
                        bool ordered = false;
                        foreach (var o in c.State.Orders) if (!o.Destination.HasValue && o.FormationId == group.Id) { ordered = true; break; }
                        Ring(h, c, c.Enemy, group.Center, group.Radius, ordered ? new Color(1, .65f, .15f, 1) : new Color(1, .15f, .12f, .95f), surface);
                    }
                    else if (c.Enemy != null)
                        c.Enemy.gameObject.SetActive(false);
                    if (!any) return;
                    var positions = new Dictionary<int, GroundCommandUnit>();
                    foreach (var p in c.Players) positions[p.Id] = p;
                    int rings = 0, paths = 0;
                    Vector3 last = Vector3.Zero; bool haveLast = false;
                    foreach (int id in c.State.SelectedIds)
                    {
                        GroundCommandUnit unit;
                        if (!positions.TryGetValue(id, out unit)) continue;
                        Ring(h, c, Pooled(c, c.Rings, rings++, "WSII selected friendly unit", .45f), unit.Position, unit.Radius + .6f, new Color(.15f, .8f, 1, 1), surface);
                        last = unit.Position; haveLast = true;
                        var order = c.State.Order(id);
                        var destination = order == null ? (Vector3?)null : OrderDestination(c.State, order);
                        if (order != null && destination.HasValue && paths < 12)
                            Path(h, c, Pooled(c, c.Paths, paths++, "WSII ground unit order", .25f), unit.Position, order.Waypoints, destination, new Color(1, .65f, .15f, .8f), surface);
                    }
                    HideFrom(c.Rings, rings); HideFrom(c.Paths, paths);
                    var route = c.State.PendingRoute;
                    if (route.Count > 0 && haveLast)
                    {
                        if (c.Pending == null) c.Pending = Line(c, "WSII drawn route", .35f);
                        Path(h, c, c.Pending, last, new List<Vector3>(route), null, new Color(.3f, 1, .45f, .95f), surface);
                    }
                    else if (c.Pending != null)
                        c.Pending.gameObject.SetActive(false);
                }
                finally
                {
                    if (surface)
                        h.environment.EndFrame();
                    PlanningFrameBudget.Charge(Stopwatch.GetTimestamp() - start);
                }
            }

            public static string Json(string original, Host h)
            {
                if (string.IsNullOrEmpty(original) || original[original.Length - 1] != '}')
                    return original;
                var c = Sync(h);
                if (h.CityReady && !c.VisualFailed)
                {
                    try
                    {
                        Draw(h, c);
                    }
                    catch (Exception error)
                    {
                        c.VisualFailed = true;
                        CancelMode(h);
                        Dispose(c);
                        WarSkylinesII.WarLog.Warn("GROUND COMMAND INDICATORS: " + error.GetBaseException().Message);
                    }
                }

                var formations = new List<FormationView>();
                foreach (var g in c.State.Formations)
                    formations.Add(new FormationView { id = g.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), name = g.Name, count = g.Members.Count, radius = g.Radius });
                var orders = new List<OrderView>();
                foreach (var o in c.State.Orders)
                    orders.Add(new OrderView { unitId = o.UnitId, formationId = o.FormationId.ToString(System.Globalization.CultureInfo.InvariantCulture), revision = o.Revision, move = o.Destination.HasValue, targetId = o.TargetId, status = o.Status });
                var selected = c.State.Selected;
                var battalions = new List<BattalionView>();
                foreach (var b in GroundBattalionCatalog.All)
                {
                    string reason = "";
                    bool place = false;
                    try { place = h.CityReady && GroundBattalionNative.CanDeploy(h, b.Kind, out reason); } catch (Exception error) { reason = error.GetBaseException().Message; }
                    battalions.Add(new BattalionView { kind = b.Kind, id = b.Id, name = b.Name, description = b.Description, requires = b.RequiredName, cost = b.Purchase, place = place, reason = reason });
                }
                // Fix55: battalion and battery list, free slots, and the enemy alert.
                var groups = new List<GroupView>();
                int used = 0;
                foreach (var v in h.antiTanks) if (v.Health > 0) used++;
                var hotkeys = HotkeyGroups(h, c);
                if (h.CityReady)
                    foreach (var pair in GroundBattalionGroups.List(h))
                    {
                        var info = GroundBattalionGroups.Describe(h, pair.Key);
                        var entry = info == null ? null : GroundBattalionCatalog.Get(info.Kind);
                        bool battery = entry != null ? entry.Battery : GroundPlayerArmorCatalog.IsArtilleryModel(h.visuals[pair.Value[0].Id].ModelName);
                        var view = new GroupView { id = pair.Key, kind = info == null ? 0 : info.Kind, alive = pair.Value.Count, size = info == null ? pair.Value.Count : Math.Max(info.Size, pair.Value.Count), battery = battery, guard = !GroundBattalionGroups.Hold(h, pair.Key), vehicles = new List<string>() };
                        view.name = (battery ? "Battery " : "Battalion ") + pair.Key + (entry == null ? "" : " · " + entry.Name.Replace(" armored battalion", "").Replace(" artillery battery", ""));
                        int hk = hotkeys.IndexOf(pair.Key); view.hotkey = hk >= 0 && hk < 9 ? hk + 1 : 0;
                        var statuses = new List<string>();
                        foreach (var v in pair.Value)
                        {
                            h.names.TryGetValue(v.Id, out var vehicleName);
                            view.vehicles.Add((vehicleName ?? "Vehicle") + " " + (int)Math.Round(v.Health) + "%" + (v.MobilityDisabled ? " (immobilized)" : "") + (GroundHullSystem.Brief(v).Length > 0 ? " · " + GroundHullSystem.Brief(v) : ""));
                            if (battery) statuses.Add(GroundTargetNativeDriver.GroundPlayerBatteryNative.Status(v));
                            else { var o = c.State.Order(v.Id); statuses.Add(o == null ? (view.guard ? (c.State.HasPost(v.Id) ? "Guard: returning" : "Guarding") : "Holding position") : (o.Status ?? "Queued")); }
                            foreach (int sid in c.State.SelectedIds) if (sid == v.Id) view.selected = true;
                        }
                        // The most urgent status first: stopped, then engaging, then the most common.
                        string pick = statuses.Find(x => x.StartsWith("Stopped", StringComparison.Ordinal) || x.Contains("Stuck")) ?? statuses.Find(x => x.Contains("ngag") || x.Contains("firing") || x.Contains("Firing")) ?? statuses[0];
                        view.status = pick;
                        int missing;
                        long cost = GroundBattalionNative.ReinforceQuote(h, pair.Key, out missing);
                        view.missing = Math.Max(0, missing);
                        view.reinforceCost = Math.Max(0, cost);
                        if (cost < 0) view.reinforceReason = "Unknown group type; cannot reinforce.";
                        else if (missing == 0) view.reinforceReason = "Full strength.";
                        else if (used + missing > GroundPlayerArmorCatalog.SharedGroundLimit) view.reinforceReason = "Needs " + missing + " free slots.";
                        else
                        {
                            WarSkylinesII.Economy.WarEconomyState economy; WarSkylinesII.Core.WarState war;
                            bool budget = WarSkylinesII.Economy.WarEconomyService.TryGet(h.EntityManager, out war, out economy);
                            view.reinforce = budget && (economy.Mode == WarSkylinesII.Economy.WarEconomyMode.Unlimited || war.MilitaryFunds >= cost);
                            view.reinforceReason = view.reinforce ? "" : "Insufficient military funds.";
                        }
                        // Fix55d: battery -> the battalion it travels with; battalion -> its attached howitzers listed too.
                        if (battery) view.attached = GroundBattalionGroups.AttachedTo(h, pair.Key);
                        else
                        {
                            int escort = GroundBattalionGroups.BatteryOf(h, pair.Key);
                            if (escort != 0)
                                foreach (var other in GroundBattalionGroups.List(h))
                                    if (other.Key == escort)
                                        foreach (var v in other.Value) { h.names.TryGetValue(v.Id, out var howitzer); view.vehicles.Add((howitzer ?? "Howitzer") + " " + (int)Math.Round(v.Health) + "% (Battery " + escort + ")"); }
                        }
                        groups.Add(view);
                    }
                AlertView alert = null;
                foreach (var g in c.State.Formations)
                {
                    double nearest = double.MaxValue; string near = "";
                    foreach (var pair in GroundBattalionGroups.List(h))
                        foreach (var v in pair.Value)
                        {
                            double d = Math.Max(0, IncrementalNavigation.Distance(v.Mount.HullPosition, g.Center) - g.Radius);
                            if (d < nearest) { nearest = d; near = "group " + pair.Key; }
                        }
                    foreach (var p in c.Players) { double d = Math.Max(0, IncrementalNavigation.Distance(p.Position, g.Center) - g.Radius); if (d < nearest) { nearest = d; near = p.Group != 0 ? "battalion " + p.Group : p.Name; } }
                    alert = new AlertView { active = true, name = g.Name, formationId = g.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), count = g.Members.Count, artillery = g.Name.StartsWith("Artillery", StringComparison.Ordinal), distance = nearest == double.MaxValue ? -1 : (int)Math.Round(nearest), nearest = near };
                    break;
                }
                var data = new CommandView
                {
                    groups = groups,
                    alert = alert,
                    slotsUsed = used,
                    slotsTotal = GroundPlayerArmorCatalog.SharedGroundLimit,
                    selectedIds = new List<int>(c.State.SelectedIds),
                    routePoints = c.State.PendingRoute.Count,
                    battalions = battalions,
                    mode = c.State.Mode,
                    available = !c.VisualFailed,
                    selectedUnitId = c.State.SelectedId,
                    selectedName = selected == null ? "" : selected.Name,
                    message = c.VisualFailed ? "Formation indicators are unavailable; see the mod log." : c.State.Message,
                    formations = formations,
                    orders = orders
                };
                return original.Substring(0, original.Length - 1) + ",\"commands\":" + JsonConvert.SerializeObject(data) + "}";
            }
        }
    }
}

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundDefensePlacementTool
    {

        // Embedded under the existing ground tool; its UI/input/raycast/cancel guards run before this branch.
        internal static class GroundCommandToolDriver
        {
            public static int PreviewKind(int kind)
            {
                // Fix55c: battalions and batteries show one ghost per vehicle (Slots), not a single lead model.
                return kind == 7 || GroundBattalionCatalog.Get(kind) != null ? 0 : kind;
            }

            public static void AtPoint(Tool tool, Vector3 point, bool pressed)
            {
                if (tool.marker != null)
                    tool.marker.SetActive(false);
                if (pressed && UnityEngine.Time.frameCount > tool.armedFrame)
                {
                    var keys = UnityEngine.InputSystem.Keyboard.current;
                    bool add = keys != null && keys.shiftKey.isPressed;
                    bool waypoint = keys != null && (keys.ctrlKey.isPressed || keys.altKey.isPressed);
                    GroundCommandsNative.Click(tool.ground, point, add, waypoint);
                }
            }

            public static void Exit(Tool tool)
            {
                Ghosts ghosts;
                if (GhostTable.TryGetValue(tool, out ghosts)) DisposeGhosts(ghosts);
                if (tool.kind == 7)
                    GroundCommandsNative.Exit(tool.ground);
            }

            // Fix55c: a tinted ghost of every vehicle (tank, APC or howitzer) stands where it would be placed.
            sealed class Ghosts { public int Kind = -1; public bool Failed; public readonly List<GroundVehicleVisual> Visuals = new List<GroundVehicleVisual>(); public readonly List<Renderer[]> Renderers = new List<Renderer[]>(); }
            static readonly ConditionalWeakTable<Tool, Ghosts> GhostTable = new ConditionalWeakTable<Tool, Ghosts>();

            static void DisposeGhosts(Ghosts g)
            {
                foreach (var v in g.Visuals) { try { v.Dispose(); } catch { } }
                g.Visuals.Clear(); g.Renderers.Clear(); g.Kind = -1;
            }

            static Ghosts EnsureGhosts(Tool tool, GroundBattalionEntry e)
            {
                var g = GhostTable.GetOrCreateValue(tool);
                if (g.Kind != tool.kind) { DisposeGhosts(g); g.Kind = tool.kind; g.Failed = false; }
                if (g.Visuals.Count == 0 && !g.Failed)
                {
                    try
                    {
                        string root = System.IO.Path.GetDirectoryName(tool.ground.DefenseAssetDirectory(tool.kind)) ?? "";
                        foreach (var m in e.Members)
                        {
                            var v = GroundVehicleVisual.Load(System.IO.Path.Combine(root, m.Model), tool.marker.transform, null, preferNative: false);
                            v.Root.gameObject.SetActive(false);
                            g.Visuals.Add(v);
                            g.Renderers.Add(v.Root.GetComponentsInChildren<Renderer>(true));
                        }
                    }
                    catch (Exception error)
                    {
                        DisposeGhosts(g); g.Kind = tool.kind; g.Failed = true;
                        WarSkylinesII.WarLog.Error("GROUND BATTALION GHOST PREVIEW: " + error);
                    }
                }
                return g;
            }

            static void ShowGhosts(Tool tool, GroundBattalionEntry e, GroundBattalionNative.Preview p, int n)
            {
                var g = EnsureGhosts(tool, e);
                var color = tool.outline.startColor; color.a = .45f;
                tool.tint.SetColor("_BaseColor", color);
                tool.tint.SetColor("_Color", color);
                var rotation = UnityEngine.Quaternion.Euler(0f, tool.yaw, 0f);
                for (int i = 0; i < g.Visuals.Count; i++)
                {
                    var v = g.Visuals[i];
                    if (i >= n) { v.Root.gameObject.SetActive(false); continue; }
                    v.Root.gameObject.SetActive(true);
                    v.ApplyPose(new UVector(p.Slots[i].X, p.Slots[i].Y, p.Slots[i].Z), rotation, null, 0f, 0f, engineOn: false);
                    foreach (var r in g.Renderers[i]) r.SetPropertyBlock(tool.tint);
                }
            }

            // Fix55: battalion and battery placement shows a ring at every vehicle's spot (children of the
            // footprint marker, so they hide and are destroyed with it).
            static readonly ConditionalWeakTable<GameObject, List<LineRenderer>> SlotRings = new ConditionalWeakTable<GameObject, List<LineRenderer>>();
            public static void Slots(Tool tool)
            {
                if (tool.marker == null || tool.outline == null || GroundBattalionCatalog.Get(tool.kind) == null) return;
                var p = GroundBattalionNative.LastPreview(tool.ground);
                var rings = SlotRings.GetOrCreateValue(tool.marker);
                int n = p == null || p.Frame != UnityEngine.Time.frameCount ? 0 : p.Slots.Count;
                for (int i = 0; i < n; i++)
                {
                    if (rings.Count <= i)
                    {
                        var child = new GameObject("WSII battalion slot");
                        child.transform.SetParent(tool.marker.transform, false);
                        var ring = child.AddComponent<LineRenderer>();
                        ring.sharedMaterial = tool.outlineMaterial;
                        ring.useWorldSpace = true; ring.loop = true; ring.positionCount = 32; ring.widthMultiplier = .25f;
                        rings.Add(ring);
                    }
                    var r = rings[i];
                    r.startColor = r.endColor = tool.outline.startColor;
                    float radius = p.Radii[i];
                    for (int j = 0; j < 32; j++)
                    {
                        float a = j * Mathf.PI * 2f / 32f;
                        r.SetPosition(j, new UVector(p.Slots[i].X + Mathf.Sin(a) * radius, p.Slots[i].Y + .2f, p.Slots[i].Z + Mathf.Cos(a) * radius));
                    }
                    r.gameObject.SetActive(true);
                }
                for (int i = n; i < rings.Count; i++) rings[i].gameObject.SetActive(false);
                ShowGhosts(tool, GroundBattalionCatalog.Get(tool.kind), p, n);
            }
        }
    }
}
