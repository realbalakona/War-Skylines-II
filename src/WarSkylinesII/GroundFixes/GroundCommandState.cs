using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace GroundInvasion
{
    public sealed class GroundCommandUnit
    {
        public int Id;
        public string Name;
        public Vector3 Position;
        public float Radius;
        // Fix54: battalion this unit belongs to (0 = none). Selecting one member selects the battalion.
        public int Group;
        // Fix55: true when this unit guards its area (engages nearby formations by itself). The game sets it from
        // the battalion's stance (guard by default); a plain unit defaults to holding.
        public bool Guard;
        // Fix55d: an artillery battery howitzer. It can be selected and moved; clicking an enemy circle gives the
        // battery a fire mission on that formation instead of an attack (drive-in) order.
        public bool Battery;
        // Fix55d: for a battery howitzer, the battalion group it is attached to (0 = standalone). Selecting that
        // battalion selects the howitzers too; they follow behind its move orders and shell its attack target.
        public int Escort;
        // Fix55d: current hull rotation (remembered as the home heading).
        public Quaternion Rotation = Quaternion.Identity;
        // Fix57: the game sets this when the player's tank or carrier can no longer fight or is burning but can still
        // drive (GroundHullSystem.NeedsWithdraw); WithdrawNote is GroundHullSystem.Brief.
        public bool Withdraw;
        public string WithdrawNote;
    }

    public sealed class GroundFormationInput
    {
        public object Token;
        public string Name;
        public Vector3? FixedCenter;
        public float MinimumRadius;
        public bool FixedRadius;
        public readonly List<GroundCommandUnit> Members = new List<GroundCommandUnit>();
    }

    public sealed class GroundFormationCircle
    {
        public long Id;
        public string Name;
        public Vector3 Center;
        public float Radius;
        public readonly List<int> Members = new List<int>();
    }

    public sealed class GroundRecordedOrder
    {
        public int UnitId;
        public long FormationId, Revision;
        public string Status = "Queued";
        public int TargetId;
        public Vector3? Destination;
        // Fix54: player-drawn route, driven in order before the destination or the attack.
        public List<Vector3> Waypoints;
        // Fix55: issued by guard mode (engage a nearby formation, or drive back to the guard post).
        public bool Auto;
    }

    // Input/indicators only. This store never changes weapons, simulation targets, movement or routes.
    public sealed class GroundCommandState
    {
        sealed class TokenComparer : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b)
            {
                return ReferenceEquals(a, b);
            }

            public int GetHashCode(object o)
            {
                return RuntimeHelpers.GetHashCode(o);
            }
        }

        static long nextFormation;
        readonly Dictionary<object, GroundFormationCircle> groups = new Dictionary<object, GroundFormationCircle>(new TokenComparer());
        readonly Dictionary<int, GroundCommandUnit> friendly = new Dictionary<int, GroundCommandUnit>();
        readonly Dictionary<int, GroundRecordedOrder> orders = new Dictionary<int, GroundRecordedOrder>();
        // Fix54: several units (whole battalions) can be selected; SelectedId is the last one clicked.
        readonly List<int> selection = new List<int>();
        readonly List<Vector3> pendingRoute = new List<Vector3>();
        public const int MaxWaypoints = 16;
        public const float FormationSpacing = 18f, RowSpacing = 35f;
        public const int PerRow = 6;
        // Fix55: guarding units engage a formation whose circle comes within this distance, then drive back.
        public const float GuardRadius = 350f, PostRadius = 25f;
        readonly Dictionary<int, Vector3> posts = new Dictionary<int, Vector3>();
        // Formations a unit's order was cancelled against: guard leaves those alone and reacts to the next one.
        readonly Dictionary<int, HashSet<long>> quiet = new Dictionary<int, HashSet<long>>();
        // Fix55d: battery howitzer id -> formation it must shell first (while that formation exists).
        readonly Dictionary<int, long> missions = new Dictionary<int, long>();
        // Fix55d: attached howitzers stop this far behind the battalion's move destination; an out-of-range
        // battery drives to this distance from its fire-mission target.
        public const float EscortBehind = 100f, InRange = 3000f;
        // Fix55d: home = where a unit stood (and faced) while no enemy was on the map. Units that went out during a
        // fight (attack, move, guard engagement) drive back home when the last enemy formation is gone.
        sealed class Home { public Vector3 Position; public Quaternion Rotation; }
        readonly Dictionary<int, Home> homes = new Dictionary<int, Home>();
        readonly HashSet<int> outings = new HashSet<int>();
        readonly Dictionary<int, Quaternion> facing = new Dictionary<int, Quaternion>();
        bool fighting;
        // Fix57: units already sent home because they can no longer fight (issued once; a player order wins).
        readonly HashSet<int> withdrawn = new HashSet<int>();
        public const string WithdrawingStatus = "Withdrawing: ";

        void Withdraw()
        {
            withdrawn.RemoveWhere(id => { GroundCommandUnit u; return !friendly.TryGetValue(id, out u) || !u.Withdraw; });
            foreach (var u in friendly.Values)
            {
                if (!u.Withdraw || withdrawn.Contains(u.Id)) continue;
                var order = Order(u.Id);
                if (order != null && !order.Auto) continue; // the player's own order wins
                Home h;
                if (!homes.TryGetValue(u.Id, out h)) continue;
                withdrawn.Add(u.Id);
                posts.Remove(u.Id); missions.Remove(u.Id); outings.Remove(u.Id);
                if (IncrementalNavigation.Distance(u.Position, h.Position) <= PostRadius) { orders.Remove(u.Id); continue; }
                orders[u.Id] = new GroundRecordedOrder { UnitId = u.Id, Revision = ++revision, Destination = h.Position, Auto = true, Status = WithdrawingStatus + (u.WithdrawNote ?? "damaged") };
                Message = (u.Name ?? "Vehicle") + " is withdrawing to base: " + (u.WithdrawNote ?? "damaged") + ".";
            }
        }
        public bool IsWithdrawn(int id) { return withdrawn.Contains(id); }
        public const string ReturningStatus = "Returning to base";
        public bool HasHome(int id) { return homes.ContainsKey(id); }
        public Vector3? HomeOf(int id) { Home h; return homes.TryGetValue(id, out h) ? h.Position : (Vector3?)null; }
        // The home heading to apply once a unit has arrived back (read once).
        public bool TakeFacing(int id, out Quaternion rotation) { if (facing.TryGetValue(id, out rotation)) { facing.Remove(id); return true; } return false; }
        void Out(int id) { if (groups.Count > 0) outings.Add(id); }

        void ReturnHome()
        {
            bool now = groups.Count > 0;
            if (fighting && !now)
            {
                int sent = 0;
                foreach (int id in outings)
                {
                    GroundCommandUnit u; Home h;
                    if (!friendly.TryGetValue(id, out u) || !homes.TryGetValue(id, out h)) continue;
                    posts.Remove(id); missions.Remove(id);
                    if (IncrementalNavigation.Distance(u.Position, h.Position) <= PostRadius) { orders.Remove(id); facing[id] = h.Rotation; continue; }
                    orders[id] = new GroundRecordedOrder { UnitId = id, Revision = ++revision, Destination = h.Position, Auto = true, Status = ReturningStatus };
                    sent++;
                }
                outings.Clear();
                if (sent > 0) Message = "Enemy wave over: " + sent + (sent == 1 ? " vehicle is" : " vehicles are") + " returning to base.";
            }
            fighting = now;
            if (!now)
                foreach (var u in friendly.Values)
                    if (Order(u.Id) == null) homes[u.Id] = new Home { Position = u.Position, Rotation = u.Rotation };
            var gone = new List<int>(); foreach (int id in homes.Keys) if (!friendly.ContainsKey(id)) gone.Add(id); foreach (int id in gone) homes.Remove(id);
        }

        public long FireMission(int id) { long f; return missions.TryGetValue(id, out f) && Find(f) != null ? f : 0; }

        // Fix55d: Alt+1..9 order = group numbers of battalions AND batteries, ascending (the panel list order).
        public static List<int> HotkeyGroups(IEnumerable<GroundCommandUnit> units)
        {
            var list = new List<int>();
            if (units != null) foreach (var u in units) if (u != null && u.Group != 0 && !list.Contains(u.Group)) list.Add(u.Group);
            list.Sort();
            return list;
        }

        string GroupLabel(int group, bool battery) { return (battery ? "Battery " : "Battalion ") + group; }
        public IReadOnlyList<int> SelectedIds { get { return selection; } }
        public IReadOnlyList<Vector3> PendingRoute { get { return pendingRoute; } }
        public int SelectedId { get; private set; }
        public bool Mode { get; private set; }
        public string Message { get; private set; } = "Select an armored unit, then an enemy formation circle.";

        long revision;
        public IEnumerable<GroundFormationCircle> Formations
        {
            get
            {
                return groups.Values;
            }
        }

        public IEnumerable<GroundRecordedOrder> Orders
        {
            get
            {
                return orders.Values;
            }
        }

        public GroundCommandUnit Selected
        {
            get
            {
                GroundCommandUnit u;
                return friendly.TryGetValue(SelectedId, out u) ? u : null;
            }
        }

        static bool Finite(Vector3 p)
        {
            return PhysicsNumbers.Finite(p.X) && PhysicsNumbers.Finite(p.Y) && PhysicsNumbers.Finite(p.Z);
        }

        static bool Valid(GroundCommandUnit u)
        {
            return u != null && u.Id > 0 && Finite(u.Position) && PhysicsNumbers.Finite(u.Radius) && u.Radius > 0 && u.Radius <= 40;
        }

        public void Sync(IList<GroundCommandUnit> players, IList<GroundFormationInput> inputs)
        {
            friendly.Clear();
            if (players != null)
                for (int i = 0; i < Math.Min(12, players.Count); i++)
                {
                    var u = players[i];
                    if (Valid(u))
                        friendly[u.Id] = new GroundCommandUnit
                        {
                            Id = u.Id,
                            Name = u.Name,
                            Position = u.Position,
                            Radius = u.Radius,
                            Group = u.Group,
                            Guard = u.Guard && !u.Battery,
                            Battery = u.Battery,
                            Escort = u.Battery ? u.Escort : 0,
                            Rotation = u.Rotation,
                            Withdraw = u.Withdraw && !u.Battery,
                            WithdrawNote = u.WithdrawNote
                        };
                }

            var present = new HashSet<object>(new TokenComparer());
            if (inputs != null)
                for (int i = 0; i < Math.Min(8, inputs.Count); i++)
                {
                    var input = inputs[i];
                    if (input == null || input.Token == null || !present.Add(input.Token))
                        continue;
                    GroundFormationCircle circle;
                    if (!groups.TryGetValue(input.Token, out circle))
                        circle = new GroundFormationCircle
                        {
                            Id = Interlocked.Increment(ref nextFormation)
                        };
                    circle.Members.Clear();
                    Vector3 center = Vector3.Zero;
                    var unique = new HashSet<int>();
                    for (int j = 0; j < Math.Min(256, input.Members.Count); j++)
                    {
                        var u = input.Members[j];
                        if (!Valid(u) || !unique.Add(u.Id))
                            continue;
                        center += u.Position;
                        circle.Members.Add(u.Id);
                    }

                    if (circle.Members.Count == 0)
                    {
                        groups.Remove(input.Token);
                        continue;
                    }

                    center = input.FixedCenter ?? center / circle.Members.Count;
                    float radius = 0;
                    for (int j = 0; j < Math.Min(256, input.Members.Count); j++)
                    {
                        var u = input.Members[j];
                        if (Valid(u) && unique.Remove(u.Id))
                            radius = Math.Max(radius, (float)IncrementalNavigation.Distance(center, u.Position) + u.Radius + 2);
                    }

                    circle.Name = input.Name ?? "Enemy formation";
                    circle.Center = center;
                    circle.Radius = input.FixedRadius?input.MinimumRadius:Math.Max(radius,input.MinimumRadius);
                    groups[input.Token] = circle;
                }

            var removed = new List<object>();
            foreach (var pair in groups)
                if (!present.Contains(pair.Key))
                    removed.Add(pair.Key);
            foreach (var token in removed)
                groups.Remove(token);
            var invalid = new List<int>();
            foreach (var pair in orders)
                if (!friendly.ContainsKey(pair.Key) || !pair.Value.Destination.HasValue && Find(pair.Value.FormationId) == null)
                    invalid.Add(pair.Key);
            foreach (int id in invalid)
                orders.Remove(id);
            var ended = new List<int>();
            foreach (var pair in missions) if (!friendly.ContainsKey(pair.Key) || Find(pair.Value) == null) ended.Add(pair.Key);
            foreach (int id in ended) missions.Remove(id);
            selection.RemoveAll(id => !friendly.ContainsKey(id));
            if (SelectedId != 0 && !friendly.ContainsKey(SelectedId))
            {
                SelectedId = selection.Count > 0 ? selection[selection.Count - 1] : 0;
                Message = "Selected unit is no longer available.";
            }
            else if (invalid.Count > 0)
                Message = "An unavailable unit or formation's order was cleared.";
            ReturnHome();
            Withdraw();
            Guard();
        }

        // Fix55: guard mode. An idle guarding unit engages the nearest enemy formation whose circle is within
        // GuardRadius; once that formation is gone it drives back to where it stood. Player orders always win.
        void Guard()
        {
            var gone = new List<int>();
            foreach (var id in posts.Keys) if (!friendly.ContainsKey(id)) gone.Add(id);
            foreach (var id in quiet.Keys) if (!friendly.ContainsKey(id) && !gone.Contains(id)) gone.Add(id);
            foreach (int id in gone) { posts.Remove(id); quiet.Remove(id); }
            int engaged = 0, returning = 0;
            var ids = new List<int>(friendly.Keys); ids.Sort();
            foreach (int id in ids)
            {
                var u = friendly[id];
                var order = Order(id);
                if (!u.Guard)
                {
                    // Holding units drop guard engagements, but keep return-to-base and withdrawal drives.
                    if (order != null && order.Auto && !order.Destination.HasValue) orders.Remove(id);
                    posts.Remove(id);
                    continue;
                }
                if (order != null && !(order.Auto && order.Destination.HasValue)) continue;
                if (withdrawn.Contains(id)) continue;
                GroundFormationCircle best = null; double bestGap = double.MaxValue;
                HashSet<long> ignored;
                quiet.TryGetValue(id, out ignored);
                foreach (var g in groups.Values)
                {
                    if (ignored != null && ignored.Contains(g.Id)) continue;
                    double gap = IncrementalNavigation.Distance(u.Position, g.Center) - g.Radius;
                    if (gap <= GuardRadius && (gap < bestGap || gap == bestGap && best != null && g.Id < best.Id)) { best = g; bestGap = gap; }
                }
                if (best != null)
                {
                    if (!posts.ContainsKey(id)) posts[id] = order != null && order.Destination.HasValue ? order.Destination.Value : u.Position;
                    orders[id] = new GroundRecordedOrder { UnitId = id, FormationId = best.Id, Revision = ++revision, Auto = true, Status = "Guard: engaging" };
                    Out(id);
                    engaged++;
                    continue;
                }
                Vector3 post;
                if (order == null && posts.TryGetValue(id, out post))
                {
                    if (IncrementalNavigation.Distance(u.Position, post) <= PostRadius) { posts.Remove(id); continue; }
                    orders[id] = new GroundRecordedOrder { UnitId = id, Revision = ++revision, Destination = post, Auto = true, Status = "Guard: returning to post" };
                    returning++;
                }
            }
            if (engaged > 0) Message = "Guard: " + engaged + (engaged == 1 ? " vehicle is" : " vehicles are") + " engaging an enemy formation near its post.";
            else if (returning > 0) Message = "Guard: " + returning + (returning == 1 ? " vehicle is" : " vehicles are") + " returning to the guard post.";
        }

        public bool HasPost(int id) { return posts.ContainsKey(id); }

        // A player order replaces guard mode's post: the unit guards wherever it is sent.
        void Manual(int id) { posts.Remove(id); quiet.Remove(id); }

        public GroundFormationCircle Find(long id)
        {
            foreach (var g in groups.Values)
                if (g.Id == id)
                    return g;
            return null;
        }

        public GroundRecordedOrder Order(int id)
        {
            GroundRecordedOrder o;
            return orders.TryGetValue(id, out o) ? o : null;
        }

        public void Notify(string message) { Message = message; }

        public void Begin()
        {
            Mode = true;
            Message = "Select an armored unit, then click terrain to move or an enemy circle to engage.";
        }

        public void Exit()
        {
            Mode = false;
            SelectedId = 0;
            selection.Clear();
            pendingRoute.Clear();
            Message = "Selection closed. Recorded orders are retained.";
        }

        public bool Select(int id) { return Select(id, false); }

        // Selects the unit and its whole battalion. With add, toggles that battalion in the current selection.
        public bool Select(int id, bool add)
        {
            if (!Mode || !friendly.ContainsKey(id))
                return false;
            var members = new List<int>();
            int group = friendly[id].Group;
            bool battery = friendly[id].Battery;
            int escorts = 0;
            if (group != 0)
            {
                foreach (var u in friendly.Values) if (u.Group == group) members.Add(u.Id);
                // Fix55d: a battalion brings its attached battery's howitzers.
                if (!battery) foreach (var u in friendly.Values) if (u.Battery && u.Escort == group && u.Group != group) { members.Add(u.Id); escorts++; }
                members.Sort();
            }
            else members.Add(id);
            if (add && selection.Contains(id))
            {
                foreach (int m in members) selection.Remove(m);
                SelectedId = selection.Count > 0 ? selection[selection.Count - 1] : 0;
                Message = (group != 0 ? GroupLabel(group, battery) : friendly[id].Name) + " removed from the selection. " + SelectionText();
                return true;
            }
            if (!add) { selection.Clear(); pendingRoute.Clear(); }
            foreach (int m in members) if (!selection.Contains(m)) selection.Add(m);
            SelectedId = id;
            Message = (group != 0 ? GroupLabel(group, battery) + " (" + members.Count + " vehicles" + (escorts > 0 ? ", " + escorts + " attached howitzers" : "") + ")" : friendly[id].Name) + " selected. " + SelectionText() +
                      (battery ? " Click terrain to move, or an enemy circle to fire on it." : " Click terrain to move, Ctrl+click to add route points, or click an enemy circle to attack. Shift+click adds another battalion.");
            return true;
        }

        public bool SelectAll()
        {
            if (!Mode || friendly.Count == 0) { Message = "No armored units to select."; return false; }
            selection.Clear();
            var ids = new List<int>(friendly.Keys); ids.Sort();
            selection.AddRange(ids);
            SelectedId = ids[ids.Count - 1];
            Message = "All " + ids.Count + " armored units selected. Click terrain to move or an enemy circle to attack.";
            return true;
        }

        // Fix55: select a battalion by its group number (panel button or Alt+number). add toggles it.
        public bool SelectGroup(int group, bool add)
        {
            if (!Mode || group == 0) return false;
            foreach (var u in friendly.Values) if (u.Group == group) return Select(u.Id, add);
            Message = "That battalion has no vehicles left.";
            return false;
        }

        public bool UndoWaypoint()
        {
            if (pendingRoute.Count == 0) { Message = "No route points to remove."; return false; }
            pendingRoute.RemoveAt(pendingRoute.Count - 1);
            Message = pendingRoute.Count == 0 ? "Last route point removed; no route left." : "Last route point removed (" + pendingRoute.Count + " left).";
            return true;
        }

        public GroundFormationCircle Nearest(Vector3 point)
        {
            GroundFormationCircle best = null; double d = double.MaxValue;
            foreach (var g in groups.Values) { double x = IncrementalNavigation.Distance(point, g.Center); if (x < d || x == d && best != null && g.Id < best.Id) { best = g; d = x; } }
            return best;
        }

        string SelectionText() { return selection.Count == 1 ? "1 vehicle selected." : selection.Count + " vehicles selected."; }

        public bool AddWaypoint(Vector3 point)
        {
            if (!Mode || selection.Count == 0 || !Finite(point)) return false;
            if (pendingRoute.Count >= MaxWaypoints) { Message = "Route is full (" + MaxWaypoints + " points). Click the destination or an enemy circle."; return true; }
            pendingRoute.Add(point);
            Message = "Route point " + pendingRoute.Count + " added. Ctrl+click for more, then click the destination or an enemy circle.";
            return true;
        }

        public void ClearRoute()
        {
            pendingRoute.Clear();
            Message = "Drawn route cleared.";
        }

        List<Vector3> TakeRoute()
        {
            if (pendingRoute.Count == 0) return null;
            var route = new List<Vector3>(pendingRoute);
            pendingRoute.Clear();
            return route;
        }

        // Spreads a group's destinations in rows facing the travel direction so the vehicles do not fight over one point.
        public static Vector3 FormationSlot(Vector3 point, Vector3 from, int index, int count, float spacing)
        {
            if (count <= 1) return point;
            var forward = point - from; forward.Y = 0;
            forward = forward.LengthSquared() < 1 ? Vector3.UnitZ : Vector3.Normalize(forward);
            var right = new Vector3(forward.Z, 0, -forward.X);
            // Up to six abreast (a battalion is one line, nobody has to pass anybody); more go in rows behind.
            int perRow = Math.Min(count, PerRow), row = index / perRow, column = index % perRow;
            int inRow = Math.Min(perRow, count - row * perRow);
            float x = (column - (inRow - 1) * .5f) * spacing;
            return point + right * x - forward * (row * RowSpacing);
        }

        public bool Record(long formation)
        {
            if (!Mode || Selected == null || Find(formation) == null)
                return false;
            if (selection.Count == 0) selection.Add(SelectedId);
            var route = TakeRoute();
            int issued = 0, fire = 0;
            foreach (int id in selection)
            {
                GroundCommandUnit unit;
                if (friendly.TryGetValue(id, out unit) && unit.Battery)
                {
                    // Fix55d: a battery does not drive at the enemy; it stops and shells the formation first.
                    orders.Remove(id); Manual(id); missions[id] = formation; fire++; Out(id);
                    // Out of range: drive up to InRange metres from the formation centre first, then fire.
                    var circle = Find(formation);
                    double gap = IncrementalNavigation.Distance(unit.Position, circle.Center);
                    if (gap > GroundBatteryTargeting.BatteryRange * .95)
                    {
                        var away = unit.Position - circle.Center; away.Y = 0;
                        away = away.LengthSquared() < 1 ? Vector3.UnitZ : Vector3.Normalize(away);
                        orders[id] = new GroundRecordedOrder { UnitId = id, Revision = ++revision, Destination = circle.Center + away * InRange, Status = "Battery: moving into range" };
                    }
                    continue;
                }
                var old = Order(id);
                if (old != null && old.FormationId == formation && route == null && !old.Auto)
                    continue;
                Manual(id); Out(id);
                orders[id] = new GroundRecordedOrder
                {
                    UnitId = id,
                    FormationId = formation,
                    Revision = ++revision,
                    Waypoints = route == null ? null : new List<Vector3>(route)
                };
                issued++;
            }
            string fireText = fire == 0 ? "" : (fire == 1 ? "1 howitzer" : fire + " howitzers") + " firing on " + (Find(formation).Name ?? "the formation").ToLowerInvariant() + ".";
            if (issued == 0)
            {
                Message = fire > 0 ? "Fire mission: " + fireText : "This formation is already assigned.";
                return true;
            }
            Message = (issued == 1 ? "Attack order issued." : "Attack order issued to " + issued + " vehicles.") + (route != null ? " Driving your route first." : " Driving straight at the enemy.") + (fire > 0 ? " Fire mission: " + fireText : "");
            return true;
        }

        public bool Click(Vector3 point, bool overUi, bool otherTool) { return Click(point, overUi, otherTool, false, false); }

        // add (Shift): add/remove a battalion to the selection. waypoint (Ctrl): add a route point instead of ordering.
        public bool Click(Vector3 point, bool overUi, bool otherTool, bool add, bool waypoint)
        {
            if (!Mode || overUi || otherTool || !Finite(point))
                return false;
            GroundCommandUnit pick = null;
            double nearest = double.MaxValue;
            foreach (var u in friendly.Values)
            {
                double d = IncrementalNavigation.Distance(point, u.Position);
                if (d <= Math.Max(3, u.Radius) && d < nearest)
                {
                    pick = u;
                    nearest = d;
                }
            }

            if (pick != null)
                return Select(pick.Id, add);
            if (waypoint && Selected != null)
                return AddWaypoint(point);
            GroundFormationCircle target = null;
            foreach (var g in groups.Values)
                if (IncrementalNavigation.Distance(point, g.Center) <= g.Radius && (target == null || g.Radius < target.Radius || g.Radius == target.Radius && g.Id < target.Id))
                    target = g;
            if(target!=null)return Record(target.Id);
            if(Selected==null)return false;
            if(selection.Count==0)selection.Add(SelectedId);
            var route=TakeRoute();
            // Formation is laid out across the last leg of the route.
            Vector3 centre=Vector3.Zero;int n=0;foreach(int id in selection){GroundCommandUnit u;if(friendly.TryGetValue(id,out u)){centre+=u.Position;n++;}}
            var from=route!=null?route[route.Count-1]:n>0?centre/n:point;
            // Nearest vehicles take the front row, and left-to-right order is kept, so paths do not cross.
            var forward=point-from;forward.Y=0;forward=forward.LengthSquared()<1?Vector3.UnitZ:Vector3.Normalize(forward);var right=new Vector3(forward.Z,0,-forward.X);
            // Fix55d: howitzers attached to a selected battalion follow EscortBehind metres behind its destination.
            var escorts=new List<int>();
            foreach(int id in selection){GroundCommandUnit u;if(!friendly.TryGetValue(id,out u)||!u.Battery||u.Escort==0)continue;bool lead=false;foreach(int other in selection){GroundCommandUnit o;if(friendly.TryGetValue(other,out o)&&!o.Battery&&o.Group==u.Escort){lead=true;break;}}if(lead)escorts.Add(id);}
            var ordered=new List<int>(selection);ordered.RemoveAll(escorts.Contains);
            escorts.Sort();
            for(int i=0;i<escorts.Count;i++){int id=escorts[i];Manual(id);Out(id);orders[id]=new GroundRecordedOrder{UnitId=id,Revision=++revision,Destination=FormationSlot(point-forward*EscortBehind,from,i,escorts.Count,FormationSpacing),Waypoints=route==null?null:new List<Vector3>(route)};}
            ordered.Sort((a,b)=>{GroundCommandUnit ua,ub;friendly.TryGetValue(a,out ua);friendly.TryGetValue(b,out ub);float da=ua==null?0:Vector3.Dot(ua.Position-point,forward),db=ub==null?0:Vector3.Dot(ub.Position-point,forward);int c=db.CompareTo(da);return c!=0?c:a.CompareTo(b);});
            for(int row=0;row*PerRow<ordered.Count;row++)
            {
                int start=row*PerRow,count=Math.Min(PerRow,ordered.Count-start);
                var chunk=ordered.GetRange(start,count);
                chunk.Sort((a,b)=>{GroundCommandUnit ua,ub;friendly.TryGetValue(a,out ua);friendly.TryGetValue(b,out ub);float xa=ua==null?0:Vector3.Dot(ua.Position,right),xb=ub==null?0:Vector3.Dot(ub.Position,right);int c=xa.CompareTo(xb);return c!=0?c:a.CompareTo(b);});
                for(int k=0;k<count;k++)ordered[start+k]=chunk[k];
            }
            for(int i=0;i<ordered.Count;i++)
            {
                int id=ordered[i];Manual(id);Out(id);
                orders[id]=new GroundRecordedOrder{UnitId=id,Revision=++revision,Destination=FormationSlot(point,from,i,ordered.Count,FormationSpacing),Waypoints=route==null?null:new List<Vector3>(route)};
            }
            Message=(selection.Count==1?"Move order issued.":"Move order issued to "+selection.Count+" vehicles.")+(route!=null?" Following your route.":" Driving straight there.");
            return true;
        }

        public void CompleteMove(int id,long orderRevision,string message)
        {
            var order=Order(id);
            if(order==null||!order.Destination.HasValue||order.Revision!=orderRevision)return;
            orders.Remove(id);
            if(order.Status==ReturningStatus){Home h;if(homes.TryGetValue(id,out h))facing[id]=h.Rotation;}
            if(order.Auto){posts.Remove(id);return;}
            Message=message;
        }

        public bool Cancel()
        {
            int removed = 0;
            if (SelectedId != 0 && !selection.Contains(SelectedId) && orders.Remove(SelectedId)) removed++;
            foreach (int id in selection) if (orders.Remove(id) | missions.Remove(id)) removed++;
            foreach (int id in selection)
            {
                posts.Remove(id);
                var hush = new HashSet<long>(); foreach (var g in groups.Values) hush.Add(g.Id);
                quiet[id] = hush;
            }
            pendingRoute.Clear();
            if (removed == 0)
            {
                Message = "No recorded order for the selected unit.";
                return false;
            }

            Message = removed == 1 ? "Selected unit's order cancelled." : "Orders cancelled for " + removed + " vehicles.";
            return true;
        }

        public void Reset()
        {
            groups.Clear();
            friendly.Clear();
            orders.Clear();
            SelectedId = 0;
            selection.Clear();
            pendingRoute.Clear();
            posts.Clear();
            quiet.Clear();
            missions.Clear();
            homes.Clear(); outings.Clear(); facing.Clear(); withdrawn.Clear(); fighting = false;
            Mode = false;
            Message = "Selection and recorded orders cleared.";
        }
    }
}
