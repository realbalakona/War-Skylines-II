using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
        // Embedded under InvasionWaveController. All planning is cooperative and uses existing geometry services.
        internal static class GroundArtilleryCombat
        {
            public const float MinimumRange = GroundArtilleryWeapons.MinimumEngagementRange, MaximumRange = GroundArtilleryWeapons.MaximumEngagementRange, DefenseRadius = 260, EscortLeash = 170;
            public const float EscortSpeedFactor = .8f;
            public sealed class Member
            {
                public GroundUnitMotion Unit;
                public Vector3 Home,Post;
                public GroundAttackTarget Target;
                public PlanningScheduler.Ticket Ticket;
                public double Next, NextValidation, AimSince;
                
                public TargetKinematics Aim = new TargetKinematics();
                public double NextLine;
                public bool LineClear;
                public Vector3 CheckedOrigin,CheckedTarget;
                public int RejectedId;
                public double RejectedUntil;
            }

            sealed class Session
            {
                public InvasionWaveController Wave;
                public Vector3 Center;
                public List<Member> Members = new List<Member>();
                public PlanningScheduler Scheduler = new PlanningScheduler();
                public PlanningScheduler.Ticket Scan;
                public Func<Action<GroundAttackTarget>, IEnumerator<int>> Collect;
                public Func<int, bool> Exists;
                public Func<GroundAttackTarget, GroundAttackTarget> Refresh;
                public Func<GroundUnitMotion, Vector3, Vector3, int, float, bool> Clear;
                public double NextScan, Last, NextVolleyShot;
                public int Revision, Scans, Arcs, Routes, PatrolIndex;
                public Vector3 PatrolForward;
                public PlanningScheduler.Ticket EscortTicket;
                public readonly List<EscortLeg> EscortLegs=new List<EscortLeg>(2);
                public double NextEscort;
                public float EscortProgress,EscortDistance,EscortSpeed;
                public int EscortThreat,LastPlannedThreat;
                public Func<GroundUnitMotion,Vector3,Vector3,bool> EscortClear;
                // Fix55d: diagnostics (why a battery is or is not firing), written to the mod log every 15 s.
                public int FrameRejects, ArcBlocked, SolveFails, ChargeFails, Authorized, EmptyScans;
                public double NextTrace;
            }

            sealed class EscortLeg
            {
                public Member Member;
                public List<Vector3> Profile;
                public float Heading;
                // Fix50: each escort drives its own leg at its own speed.
                public float Progress, Speed, Length, Waiting;
                public bool Done;
            }

            // Fix55d: set by the game (mod log); null in offline tests.
            public static Action<string> Trace;
            // Fix55d: obstacles in the last sixth of a shell's flight (the landing zone around the target) no longer cancel the shot.
            public const int LandingSegments = 6;
            static readonly ConditionalWeakTable<InvasionWaveController, Session> Sessions = new ConditionalWeakTable<InvasionWaveController, Session>();
            static readonly ConditionalWeakTable<GroundUnitMotion, Member> Members = new ConditionalWeakTable<GroundUnitMotion, Member>();
            public static bool Enabled(InvasionWaveController w)
            {
                Session s;
                return w != null && Sessions.TryGetValue(w, out s);
            }

            public static Member Get(GroundUnitMotion u)
            {
                Member s;
                return Members.TryGetValue(u, out s) ? s : null;
            }

            public static void Enable(InvasionWaveController w, Func<Action<GroundAttackTarget>, IEnumerator<int>> collect, Func<int, bool> exists, Func<GroundUnitMotion, Vector3, Vector3, int, float, bool> clear)
            {
                if (w == null || !GroundArtilleryStaging.Group(w) || w.State != InvasionWaveState.Active)
                    return;
                Session s;
                if (!Sessions.TryGetValue(w, out s))
                {
                    s = new Session
                    {
                        Wave = w,
                        Revision = w.terrainForRoutes.Revision,
                        Center=GroundArtilleryStaging.Center(w)??Vector3.Zero
                    };
                    foreach (var u in w.Units)
                    {
                        var m = new Member
                        {
                            Unit = u,
                            Home = u.Vehicle.Mount.HullPosition,
                            Post = GroundArtilleryStaging.ForwardPost(u.Vehicle)??u.Vehicle.Mount.HullPosition,
                        };
                        s.Members.Add(m);
                        Members.Remove(u);
                        Members.Add(u, m);
                        var state = GroundWeaponRuntime.State(u.Vehicle);
                        if (state != null && GroundArtilleryStaging.GetRole(u.Vehicle) == "howitzer")
                            GroundArtilleryWeapons.Initialize(u.Vehicle, state.Profile.Model);
                    }

                    s.PatrolForward=w.objective-s.Center;
                    s.PatrolForward.Y=0;
                    s.PatrolForward=s.PatrolForward.LengthSquared()>.01f?Vector3.Normalize(s.PatrolForward):Vector3.UnitZ;
                    Sessions.Add(w, s);
                }

                s.Collect = collect;
                s.Exists = exists;
                s.Clear = clear;
            }

            public static void BindEscortClearance(InvasionWaveController wave,Func<GroundUnitMotion,Vector3,Vector3,bool> clear)
            {
                Session session;
                if(Sessions.TryGetValue(wave,out session))session.EscortClear=clear;
            }

            public static void Resolver(InvasionWaveController w, Func<GroundAttackTarget, GroundAttackTarget> refresh)
            {
                Session s;
                if (Sessions.TryGetValue(w, out s))
                    s.Refresh = refresh;
            }

            static bool Live(Session s, Member m)
            {
                return s.Wave.State == InvasionWaveState.Active && !GroundRaidRuntime.Retreating(s.Wave) && m.Unit.Outcome == GroundUnitOutcome.Moving && m.Unit.Vehicle.Health > 0 && s.Wave.simulation.FindVehicle(m.Unit.Vehicle.Id) == m.Unit.Vehicle;
            }

            static void Disarm(Member m)
            {
                m.Unit.Vehicle.Target = null;
                m.Unit.Vehicle.Trigger = false;
                var state = GroundWeaponRuntime.State(m.Unit.Vehicle);
                if (state != null)
                    state.MachineGunTarget = null;
                var a = GroundArtilleryWeapons.State(m.Unit.Vehicle);
                if (a != null)
                    a.AuthorizedUntil = 0;
            }

            public static void Stop(InvasionWaveController w)
            {
                Session s;
                if (w == null || !Sessions.TryGetValue(w, out s))
                    return;
                s.Scheduler.Dispose();
                foreach (var m in s.Members)
                {
                    Disarm(m);
                    Members.Remove(m.Unit);
                }

                Sessions.Remove(w);
            }

            public static bool Eligible(GroundAttackTarget t, bool artillery, Vector3 origin, Vector3 center)
            {
                if (t == null || t.Id <= 0 || !t.Exists || !t.Targetable || !t.PlayerAsset || !t.DamageAllowed || !PhysicsNumbers.Finite(t.Position.X) || !PhysicsNumbers.Finite(t.Position.Y) || !PhysicsNumbers.Finite(t.Position.Z) || !PhysicsNumbers.Finite(t.Velocity.X) || !PhysicsNumbers.Finite(t.Velocity.Y) || !PhysicsNumbers.Finite(t.Velocity.Z) || t.Class < GroundTargetClass.AirDefense || t.Class >= GroundTargetClass.Car)
                    return false;
                if (artillery)
                    return t.Velocity.LengthSquared() <= .01f && IncrementalNavigation.Distance(origin, t.Position) >= MinimumRange && IncrementalNavigation.Distance(origin, t.Position) <= MaximumRange;
                return t.Class <= GroundTargetClass.OtherDefense && IncrementalNavigation.Distance(center, t.Position) <= DefenseRadius;
            }

            static bool Current(Session s, Member m)
            {
                if (m.Target != null && s.Refresh != null)
                    m.Target = s.Refresh(m.Target);
                return m.Target != null && s.Exists(m.Target.Id) && Eligible(m.Target, GroundArtilleryWeapons.State(m.Unit.Vehicle) != null, m.Unit.Vehicle.Mount.HullPosition, s.Center);
            }

            public static void Pump(InvasionWaveController w)
            {
                Session s;
                if (w == null || !Sessions.TryGetValue(w, out s))
                    return;
                if (w.State != InvasionWaveState.Active || GroundRaidRuntime.Retreating(w))
                {
                    s.Scheduler.Invalidate();
                    foreach (var m in s.Members)
                        Disarm(m);
                    return;
                }

                double now = w.simulation.SimulationTime;
                if (now < s.Last || s.Revision != w.terrainForRoutes.Revision)
                {
                    s.Scheduler.Invalidate();
                    s.Scan = null;
                    s.EscortTicket=null;s.EscortLegs.Clear();s.NextEscort=now;
                    s.Revision = w.terrainForRoutes.Revision;
                    s.NextScan = s.NextVolleyShot = now;
                    foreach (var m in s.Members)
                    {
                        m.Ticket = null;
                        m.Target = null;
                        m.Next = now;
                        Disarm(m);
                    }
                }

                s.Last = now;
                foreach (var m in s.Members)
                {
                    if (!Live(s, m))
                    {
                        if (m.Ticket != null)
                            s.Scheduler.Cancel(m.Ticket);
                        Disarm(m);
                        continue;
                    }

                    if (now >= m.NextValidation)
                    {
                        m.NextValidation = now + .25;
                        if (m.Target!=null&&!Current(s, m))
                        {
                            m.Target = null;
                            m.Next=now;
                            if (m.Ticket != null)
                                s.Scheduler.Cancel(m.Ticket);
                            m.Ticket = null;
                            Disarm(m);
                        }
                    }

                    if (m.Ticket != null && (m.Ticket.Done || m.Ticket.Cancelled))
                    {
                        if (m.Ticket.Error != null)
                            m.Next = now + 5;
                        m.Ticket = null;
                    }
                }

                if (s.Scan != null && (s.Scan.Done || s.Scan.Cancelled))
                {
                    if (s.Scan.Error != null)
                        s.NextScan = now + 5;
                    s.Scan = null;
                }

                if (s.Scan == null && now >= s.NextScan && s.Collect != null)
                {
                    s.NextScan = now + 2;
                    s.Scan = s.Scheduler.Submit(Scan(s));
                }

                foreach (var m in s.Members)
                {
                    if (!Live(s, m) || m.Ticket != null || now < m.Next)
                        continue;
                    var v = m.Unit.Vehicle;
                    var a = GroundArtilleryWeapons.State(v);
                    if(m.Target==null)continue;
                    if (a != null)
                    {
                        if (a.Ammunition <= 0)
                        {
                            Disarm(m);
                            continue;
                        }

                        if (v.Frame != null && now - m.AimSince > 3 && (!v.Frame.HasBallisticSolution || !v.Frame.TargetWithinElevationLimits || !v.Frame.TargetInRange))
                        {
                            m.RejectedId = m.Target.Id;
                            m.RejectedUntil = now + 8;
                            m.Target = null;
                            s.FrameRejects++;
                            Disarm(m);
                            s.NextScan = Math.Min(s.NextScan, now + .25);
                            continue;
                        }

                        if (v.Frame != null && v.Frame.AimAligned && v.Weapon.ReloadRemaining <= .01f && a.AuthorizedUntil <= now)
                        {
                            m.Next = now + .5;
                            m.Ticket = s.Scheduler.Submit(Arc(s, m));
                        }
                    }
                }

                ScheduleEscorts(s,now);
                PlanningFrameBudget.Pump(s.Scheduler);
                if (Trace != null && now >= s.NextTrace) { s.NextTrace = now + 15; Trace(Status(s)); }
            }

            static IEnumerator<int> Scan(Session s)
            {
                int revision = s.Revision;
                var shortlist = new List<GroundAttackTarget>();
                var scores = new List<double>();
                int offered = 0;
                Action<GroundAttackTarget> offer = t =>
                {
                    if (++offered > 8192 || t == null)
                        return;
                    bool usable = false;
                    foreach (var m in s.Members)
                        if (Live(s, m) && Eligible(t, GroundArtilleryWeapons.State(m.Unit.Vehicle) != null, m.Unit.Vehicle.Mount.HullPosition, s.Center))
                        {
                            usable = true;
                            break;
                        }

                    if (!usable)
                        return;
                    int at = 0;
                    double score = Score(s, t);
                    while (at < shortlist.Count && (scores[at] > score || scores[at] == score && shortlist[at].Id < t.Id))
                        at++;
                    if (at < 24)
                    {
                        shortlist.Insert(at, t);
                        scores.Insert(at, score);
                        if (shortlist.Count > 24)
                        {
                            shortlist.RemoveAt(24);
                            scores.RemoveAt(24);
                        }
                    }
                };
                int work = 0;
                using (var scan = s.Collect(offer))
                    while (scan.MoveNext())
                    {
                        if (++work > 20000)
                            yield break;
                        yield return 0;
                    }

                if (revision != s.Wave.terrainForRoutes.Revision)
                    yield break;
                s.Scans++;
                foreach (var m in s.Members)
                {
                    if (!Live(s, m))
                        continue;
                    var v = m.Unit.Vehicle;
                    bool artillery = GroundArtilleryWeapons.State(v) != null;
                    GroundAttackTarget best = null;
                    double score = double.MinValue;
                    foreach (var t in shortlist)
                    {
                        yield return 0;
                        if (t.Id == m.RejectedId && s.Wave.simulation.SimulationTime < m.RejectedUntil || !Eligible(t, artillery, v.Mount.HullPosition, s.Center) || !s.Exists(t.Id))
                            continue;
                        int claims = 0;
                        foreach (var other in s.Members)
                            if (other != m && other.Target != null && other.Target.Id == t.Id && Live(s, other))
                                claims++;
                        double value = Score(s, t) - IncrementalNavigation.Distance(v.Mount.HullPosition, t.Position) * .003 - claims * 8 + (m.Target != null && m.Target.Id == t.Id ? 15 : 0);
                        if (value > score)
                        {
                            score = value;
                            best = t;
                        }
                    }

                    if (revision != s.Wave.terrainForRoutes.Revision)
                        yield break;
                    if (best == null)
                    {
                        s.EmptyScans++;
                        if(m.Target!=null)
                        {
                            if(m.Ticket!=null)s.Scheduler.Cancel(m.Ticket);
                            m.Ticket=null;m.Next=s.Wave.simulation.SimulationTime;
                            m.Target=null;Disarm(m);
                        }
                        continue;
                    }

                    if(m.Target!=null&&m.Target.Id==best.Id)
                    {
                        m.Target=best;
                        continue;
                    }
                    if (m.Ticket != null)
                        s.Scheduler.Cancel(m.Ticket);
                    m.Ticket = null;
                    m.Target = best;
                    m.AimSince = s.Wave.simulation.SimulationTime;
                    m.NextLine = 0;
                    m.Next = s.Wave.simulation.SimulationTime;
                    Disarm(m);
                    if (artillery)
                    {
                        Vector3 origin = v.Frame != null ? v.Frame.MuzzleWorldPosition : v.Mount.HullPosition + v.Mount.TurretPivotOffset + v.Mount.GunPivotOffset;
                        if (!GroundArtilleryWeapons.Charge(v.Definition, origin, best.Position, s.Wave.simulation.Gravity))
                        {
                            s.ChargeFails++;
                            m.Target = null;
                            continue;
                        }
                    }
                }
            }

            static string Status(Session s)
            {
                var b = new System.Text.StringBuilder("GROUND ARTILLERY STATUS: members=").Append(s.Members.Count);
                foreach (var m in s.Members)
                {
                    var v = m.Unit.Vehicle; var a = GroundArtilleryWeapons.State(v);
                    b.Append(" | #").Append(v.Id).Append(a == null ? " escort" : " gun ammo=" + a.Ammunition + " shots=" + a.Shots).Append(Live(s, m) ? "" : " (out)");
                    if (m.Target != null) b.Append(" target=").Append(m.Target.Id).Append("@").Append(((int)IncrementalNavigation.Distance(v.Mount.HullPosition, m.Target.Position)).ToString()).Append("m");
                    else b.Append(" no target");
                    if (v.Frame != null && a != null) b.Append(" aligned=").Append(v.Frame.AimAligned).Append(" solution=").Append(v.Frame.HasBallisticSolution).Append(" inRange=").Append(v.Frame.TargetInRange).Append(" reload=").Append(v.Weapon.ReloadRemaining.ToString("F1"));
                }
                return b.Append(" | scans=").Append(s.Scans).Append(" emptyScans=").Append(s.EmptyScans).Append(" chargeFails=").Append(s.ChargeFails).Append(" frameRejects=").Append(s.FrameRejects).Append(" arcs=").Append(s.Arcs).Append(" solveFails=").Append(s.SolveFails).Append(" arcBlocked=").Append(s.ArcBlocked).Append(" authorized=").Append(s.Authorized).ToString();
            }

            static double Score(Session s, GroundAttackTarget t)
            {
                var facts = GroundTargetRouting.Facts(s.Wave, t.Id, t.Class);
                return GroundTargetRouting.Utility(facts.Kind, facts.PurchaseCost, 0, 0, false);
            }

            static IEnumerator<int> Arc(Session s, Member m)
            {
                var v = m.Unit.Vehicle;
                var a = GroundArtilleryWeapons.State(v);
                int revision = s.Revision, id = m.Target.Id;
                Vector3 origin = v.Frame.MuzzleWorldPosition, targetPosition = m.Target.Position;
                Vector3 velocity;
                float time;
                if (!GroundArtilleryWeapons.Solve(origin, m.Target.Position, m.Target.Velocity, Vector3.Zero, v.Definition.Projectile.MuzzleSpeed, s.Wave.simulation.Gravity, 0, 45, out velocity, out time, v.Definition))
                { s.SolveFails++; yield break; }
                int count = Math.Max(1, (int)Math.Ceiling(time / .3));
                if (count > 160)
                    yield break;
                s.Arcs++;
                var prev = origin;
                double length = 0;
                float radius = v.Definition.Projectile.Radius + (float)(s.Wave.simulation.Gravity.Length() * Math.Pow(time / count, 2) / 8) + .12f;
                for (int i = 1; i <= count; i++)
                {
                    var p = Ballistics.PositionAtTime(origin, velocity, s.Wave.simulation.Gravity, 0, time * i / count);
                    if (!Live(s, m) || m.Target == null || m.Target.Id != id || revision != s.Wave.terrainForRoutes.Revision || Vector3.DistanceSquared(m.Target.Position, targetPosition) > .01f || i <= count - Math.Max(1, count / LandingSegments) && !s.Clear(m.Unit, prev, p, id, radius))
                    {
                        s.ArcBlocked++;
                        m.Next = s.Wave.simulation.SimulationTime + 5;
                        m.RejectedId = id;
                        m.RejectedUntil = s.Wave.simulation.SimulationTime + 8;
                        m.Target = null;
                        Disarm(m);
                        s.NextScan = Math.Min(s.NextScan, s.Wave.simulation.SimulationTime + .25);
                        yield break;
                    }

                    length += Vector3.Distance(prev, p);
                    if (length > v.Definition.Projectile.MaxRange)
                        yield break;
                    prev = p;
                    yield return 0;
                }

                if (Live(s, m) && Current(s, m) && revision == s.Wave.terrainForRoutes.Revision && m.Target.Id == id && Vector3.DistanceSquared(m.Target.Position, targetPosition) < .01f && v.Frame.AimAligned && Vector3.DistanceSquared(origin, v.Frame.MuzzleWorldPosition) < .01f)
                {
                    a.AuthorizedTarget = id;
                    a.AuthorizedMuzzle = origin;
                    a.AuthorizedPoint=targetPosition;
                    a.AuthorizedAt=Math.Max(s.Wave.simulation.SimulationTime,s.NextVolleyShot);
                    a.AuthorizedUntil=a.AuthorizedAt+.4;
                    s.NextVolleyShot=a.AuthorizedAt+.45;
                    s.Authorized++;
                }
            }

            static void ScheduleEscorts(Session s,double now)
            {
                bool hasEscort=false,allReady=true;
                GroundAttackTarget threat=null;
                foreach(var member in s.Members)
                {
                    if(!Live(s,member)||GroundArtilleryStaging.GetRole(member.Unit.Vehicle)=="howitzer"||member.Unit.Vehicle.MobilityDisabled)
                        continue;
                    hasEscort=true;
                    if(member.Target!=null&&(threat==null||IncrementalNavigation.Distance(s.Center,member.Target.Position)<IncrementalNavigation.Distance(s.Center,threat.Position)))
                        threat=member.Target;
                    allReady&=member.Unit.Vehicle.Trigger;
                }
                int targetId=threat==null?0:threat.Id;
                if(s.EscortLegs.Count>0&&s.EscortThreat!=targetId)
                {s.EscortLegs.Clear();s.NextEscort=now;}
                if(!hasEscort||s.EscortLegs.Count>0||threat!=null&&allReady)return;
                if(s.EscortTicket!=null&&!s.EscortTicket.Done&&!s.EscortTicket.Cancelled)return;
                if(targetId!=s.LastPlannedThreat){s.NextEscort=now;s.LastPlannedThreat=targetId;}
                if(now<s.NextEscort)return;
                s.NextEscort=now+(threat==null?3:12);
                s.EscortTicket=s.Scheduler.Submit(PlanEscortFormation(s,threat));
            }

            static bool Available(Session s,Member member)
            {
                return Live(s,member)&&GroundArtilleryStaging.GetRole(member.Unit.Vehicle)!="howitzer"&&!member.Unit.Vehicle.MobilityDisabled;
            }

            static bool InsideFormation(Session s,Member member,Vector3 point)
            {
                float radius=member.Unit.Movement.Radius;
                return IncrementalNavigation.Distance(point,s.Center)+radius<=DefenseRadius-.25&&
                    IncrementalNavigation.Distance(point,member.Home)<=EscortLeash;
            }

            static bool ObstacleFree(Session s,List<Member> travelers,Member mover,Vector3 point)
            {
                if(!InsideFormation(s,mover,point))return false;
                foreach(var member in s.Members)
                {
                    if(!Live(s,member)||travelers.Contains(member))continue;
                    if(IncrementalNavigation.Distance(point,member.Unit.Vehicle.Mount.HullPosition)<
                       mover.Unit.Movement.Radius+member.Unit.Movement.Radius+s.Wave.settings.SpawnSeparation)
                        return false;
                }
                return true;
            }

            static bool PairClear(Session s,List<EscortLeg> legs)
            {
                if(legs.Count<2)return true;
                var a=legs[0];var b=legs[1];
                var start=a.Profile[0]-b.Profile[0];start.Y=0;
                var delta=a.Profile[a.Profile.Count-1]-b.Profile[b.Profile.Count-1]-start;delta.Y=0;
                float parameter=delta.LengthSquared()<.001f?0:Math.Max(0,Math.Min(1,-Vector3.Dot(start,delta)/delta.LengthSquared()));
                float spacing=a.Member.Unit.Movement.Radius+b.Member.Unit.Movement.Radius+s.Wave.settings.SpawnSeparation;
                return (start+parameter*delta).LengthSquared()>=spacing*spacing-.01f;
            }

            static IEnumerator<int> PlanEscortFormation(Session s,GroundAttackTarget threat)
            {
                int revision=s.Revision;
                var team=new List<Member>(2);
                foreach(var member in s.Members)if(Available(s,member))team.Add(member);
                if(team.Count==0)yield break;
                var forward=s.PatrolForward;
                if(threat!=null)
                {
                    var towards=threat.Position-s.Center;towards.Y=0;
                    if(towards.LengthSquared()>1)forward=Vector3.Normalize(towards);
                }
                var right=new Vector3(forward.Z,0,-forward.X);
                var checkpoints=new[]{forward*70,forward*70+right*45,right*45,-forward*45-right*35,-right*45};
                var offsets=new List<Vector3>(5);
                if(threat==null)
                {
                    if(s.PatrolIndex==0)
                    foreach(var member in team)
                    {
                        var post=member.Post-member.Home;post.Y=0;
                        if(post.LengthSquared()>100){offsets.Add(post);break;}
                    }
                    for(int i=0;i<checkpoints.Length;i++)offsets.Add(checkpoints[(s.PatrolIndex+i)%checkpoints.Length]);
                }
                else{offsets.Add(forward*110);offsets.Add(forward*70+right*38);offsets.Add(forward*70-right*38);}
                var planner=new IncrementalNavigation(s.Wave.terrainForRoutes,s.Wave.settings.Navigation);
                foreach(var shift in offsets)
                {
                    if(revision!=planner.Revision)yield break;
                    var legs=new List<EscortLeg>(2);
                    float longest=0;
                    int proposedShots=0;
                    foreach(var member in team)
                    {
                        var u=member.Unit;var start=u.Vehicle.Mount.HullPosition;
                        var goal=member.Home+shift;
                        if(!InsideFormation(s,member,goal))break;
                        var sample=new NavigationSample();
                        using(var work=planner.Sample(goal,u.Movement.Radius,sample))while(work.MoveNext())yield return 0;
                        if(!planner.Passable(sample))break;
                        goal.Y=sample.Value.Height;
                        if(threat!=null)
                        {
                            var mount=u.Vehicle.Mount;
                            var muzzle=goal+Vector3.UnitY*Math.Max(1,mount.TurretPivotOffset.Y+mount.GunPivotOffset.Y);
                            float range=GroundWeaponRuntime.CompatibleRange(u.Vehicle.Definition.Projectile,u.Vehicle)*.85f;
                            if(Vector3.Distance(muzzle,threat.Position)<=range&&s.Clear(u,muzzle,threat.Position,threat.Id,.1f))
                                proposedShots++;
                        }
                        var route=new IncrementalNavigation.SegmentResult();
                        s.Routes++;
                        using(var work=planner.Segment(start,goal,u.Movement.Radius,route))while(work.MoveNext())yield return 0;
                        if(!route.Success)break;
                        bool safe=true;
                        foreach(var point in route.Profile){if(!ObstacleFree(s,team,member,point)){safe=false;break;}yield return 0;}
                        if(!safe)break;
                        var delta=goal-start;
                        float length=(float)IncrementalNavigation.Distance(start,goal);
                        longest=Math.Max(longest,length);
                        legs.Add(new EscortLeg{Member=member,Profile=route.Profile,
                            Heading=length<.05f?u.Yaw:(float)Math.Atan2(delta.X,delta.Z)});
                    }
                    int currentShots=0;
                    foreach(var member in team)if(member.Unit.Vehicle.Trigger)currentShots++;
                    // Trading one clear lane for another creates shuttling. Require a net improvement.
                    if(legs.Count!=team.Count||threat!=null&&proposedShots<=currentShots||longest<2||!PairClear(s,legs))continue;
                    if(revision!=planner.Revision||threat!=null&&!s.Exists(threat.Id))yield break;
                    foreach(var leg in legs)
                        if(!Available(s,leg.Member)||Vector3.DistanceSquared(leg.Profile[0],leg.Member.Unit.Vehicle.Mount.HullPosition)>.01)yield break;
                    s.EscortLegs.AddRange(legs);
                    s.EscortProgress=s.EscortSpeed=0;s.EscortDistance=longest;
                    s.EscortThreat=threat==null?0:threat.Id;
                    if(threat==null)s.PatrolIndex=(s.PatrolIndex+1)%checkpoints.Length;
                    yield break;
                }
            }

            static Vector3 Along(List<Vector3> points,float progress)
            {
                float index=(points.Count-1)*progress;
                int previous=Math.Min(points.Count-2,(int)index);
                return Vector3.Lerp(points[previous],points[previous+1],index-previous);
            }

            // Fix50 (plan item 6): escorts no longer move as one rigid group that stops until every member is
            // aligned. Each escort turns while driving (pivoting only on sharp turns), runs at its own speed, and
            // keeps the pair spacing against the other escort's actual position. A leg that becomes invalid stops
            // only that escort; the formation move ends when every leg is done.
            public const float EscortWaitLimit = 2f;
            public static void StepEscorts(InvasionWaveController w,float dt)
            {
                Session s;
                if(!Sessions.TryGetValue(w,out s)||s.EscortLegs.Count==0)return;
                if(s.Revision!=w.terrainForRoutes.Revision||GroundRaidRuntime.Retreating(w))
                {s.EscortLegs.Clear();return;}
                bool holdingFire=s.EscortThreat!=0;
                foreach(var leg in s.EscortLegs)
                {
                    if(!Available(s,leg.Member)){s.EscortLegs.Clear();return;}
                    holdingFire&=leg.Member.Unit.Vehicle.Trigger;
                }
                if(holdingFire){s.EscortLegs.Clear();s.NextEscort=w.simulation.SimulationTime+3;return;}
                bool allDone=true,stuck=true;
                foreach(var leg in s.EscortLegs)
                {
                    if(leg.Done)continue;
                    var u=leg.Member.Unit;var v=u.Vehicle;
                    if(leg.Length<=0)leg.Length=Math.Max(.05f,PathLength(leg.Profile));
                    // Face the direction of travel on this leg (the remaining profile), not one fixed heading.
                    var here=Along(leg.Profile,leg.Progress);
                    var ahead=Along(leg.Profile,Math.Min(1,leg.Progress+Math.Max(.01f,2f/leg.Length)));
                    var dir=ahead-here;dir.Y=0;
                    float desired=dir.LengthSquared()>1e-4f?(float)Math.Atan2(dir.X,dir.Z):leg.Heading;
                    float before=u.Yaw;
                    u.Yaw=GroundLocalSteering.Turn(u.Yaw,desired,u.Movement.TurnRateDegrees,dt);
                    float turned=GroundLocalSteering.Wrap(u.Yaw-before);
                    if(Math.Abs(turned)>.0001f)
                        v.Mount.HullRotation=Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitY,turned)*v.Mount.HullRotation);
                    float target=GroundLocalSteering.TurnSpeed(u.Movement.Speed*EscortSpeedFactor,GroundLocalSteering.Wrap(desired-u.Yaw));
                    target=Math.Min(target,GroundLocalSteering.StoppingSpeed(u.Movement.Braking,(1-leg.Progress)*leg.Length)+.5f);
                    leg.Speed=GroundLocalSteering.Accelerate(leg.Speed,target,u.Movement.Acceleration,u.Movement.Braking,dt);
                    float progress=Math.Min(1,leg.Progress+Math.Max(0,leg.Speed)*dt/leg.Length);
                    var next=Along(leg.Profile,progress);
                    if(!InsideFormation(s,leg.Member,next)||
                       s.EscortClear!=null&&!s.EscortClear(u,v.Mount.HullPosition,next))
                    {leg.Done=true;leg.Speed=0;u.Speed=0;v.Mount.HullVelocity=Vector3.Zero;continue;}
                    // Pair spacing against where the other escorts actually are now.
                    bool clear=true;
                    foreach(var other in s.EscortLegs)
                    {
                        if(other==leg)continue;var o=other.Member.Unit;
                        float spacing=u.Movement.Radius+o.Movement.Radius+s.Wave.settings.SpawnSeparation;
                        double now=IncrementalNavigation.Distance(v.Mount.HullPosition,o.Vehicle.Mount.HullPosition);
                        double then=IncrementalNavigation.Distance(next,o.Vehicle.Mount.HullPosition);
                        if(then<spacing&&then<now){clear=false;break;}
                    }
                    allDone=false;
                    if(!clear)
                    {
                        leg.Speed=0;u.Speed=0;v.Mount.HullVelocity=Vector3.Zero;leg.Waiting+=dt;
                        u.MotionState="Defending artillery: giving way";
                        continue;
                    }
                    leg.Waiting=0;if(progress>leg.Progress)stuck=false;
                    v.Mount.HullVelocity=dt>0?(next-v.Mount.HullPosition)/dt:Vector3.Zero;v.Mount.HullPosition=next;
                    u.Speed=leg.Speed;u.HoldPosition=false;
                    v.Trigger=false;
                    u.MotionState=s.EscortThreat==0?"Defending artillery: formation patrol":"Defending artillery: formation intercept";
                    leg.Progress=progress;
                    if(progress>=1){leg.Done=true;u.Speed=0;v.Mount.HullVelocity=Vector3.Zero;}
                }
                bool waitedOut=false;foreach(var leg in s.EscortLegs)if(!leg.Done&&leg.Waiting>=EscortWaitLimit)waitedOut=true;
                if(allDone||waitedOut&&stuck)
                {
                    foreach(var leg in s.EscortLegs){leg.Member.Unit.Speed=0;leg.Member.Unit.Vehicle.Mount.HullVelocity=Vector3.Zero;}
                    s.EscortLegs.Clear();s.NextEscort=w.simulation.SimulationTime+(allDone?3:2);
                }
            }

            static float PathLength(List<Vector3> points)
            {
                float length=0;
                for(int i=1;i<points.Count;i++)length+=(float)IncrementalNavigation.Distance(points[i-1],points[i]);
                return length;
            }

            public static void Step(InvasionWaveController w, GroundUnitMotion u, float dt)
            {
                Session s;
                var m = Get(u);
                if (m == null || !Sessions.TryGetValue(w, out s))
                {
                    GroundArtilleryStaging.Hold(u);
                    return;
                }

                var v = u.Vehicle;
                u.HoldPosition = true;
                u.Speed = 0;
                v.Mount.HullVelocity = Vector3.Zero;
                var a = GroundArtilleryWeapons.State(v);
                if (!Live(s, m) || m.Target == null)
                {
                    Disarm(m);
                    u.MotionState = a != null && a.Ammunition <= 0 ? "Artillery: ammunition exhausted" : "Defending artillery position";
                    return;
                }

                if (a != null)
                {
                    m.Aim.EntityId = m.Target.Id;
                    m.Aim.Position = m.Target.Position;
                    m.Aim.Velocity = Vector3.Zero;
                    v.Target = m.Aim;
                    v.Trigger = GroundArtilleryWeapons.MayFire(v, w.simulation);
                    u.MotionState = a.Ammunition <= 0 ? "Artillery: ammunition exhausted" : v.Trigger ? "Bombarding" : "Artillery: aiming / reloading";
                    return;
                }

                float range = GroundWeaponRuntime.CompatibleRange(v.Definition.Projectile, v) * .85f;
                Vector3 origin = v.Frame != null ? v.Frame.MuzzleWorldPosition : v.Mount.HullPosition + Vector3.UnitY;
                bool inRange = Vector3.Distance(origin, m.Target.Position) <= range;
                if (w.simulation.SimulationTime >= m.NextLine || Vector3.DistanceSquared(origin, m.CheckedOrigin) > .25f || Vector3.DistanceSquared(m.Target.Position,m.CheckedTarget)>1)
                {
                    m.NextLine = w.simulation.SimulationTime + .25;
                    m.CheckedOrigin = origin;
                    m.CheckedTarget=m.Target.Position;
                    m.LineClear = s.Clear(u, origin, m.Target.Position, m.Target.Id, .1f);
                }

                bool clear = inRange && m.LineClear;
                m.Aim.EntityId = m.Target.Id;
                m.Aim.Position = m.Target.Position;
                m.Aim.Velocity = m.Target.Velocity;
                v.Target = clear ? m.Aim : null;
                v.Trigger = clear;
                u.MotionState = clear ? "Defending artillery: engaging" : "Defending artillery: holding";
            }
        }
    }
}
