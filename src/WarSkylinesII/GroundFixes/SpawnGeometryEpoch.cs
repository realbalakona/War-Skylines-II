using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    // An object refresh publishes the same geometry periodically. Track actual footprint changes.
    // Fix47: also keeps a bounded log of the changed footprint boxes per revision, so persistent spawn
    // knowledge can be invalidated regionally. External invalidations (road republish) are global.
    public sealed class SpawnGeometryEpoch
    {
        struct Footprint
        {
            public Vector3 Position,Center,Extents,Min,Max;
            public Quaternion Rotation;
            public bool Defense;

            public bool Matches(Footprint other)
            {
                return Position==other.Position&&Center==other.Center&&Extents==other.Extents&&
                    Min==other.Min&&Max==other.Max&&Rotation==other.Rotation&&Defense==other.Defense;
            }
        }
        struct Change{public int Revision;public bool Global;public Vector3 Min,Max;}

        public const int MaximumLoggedChanges=8192,MaximumRegionsPerRevision=2048;
        Dictionary<int,Footprint> published=new Dictionary<int,Footprint>();
        Dictionary<int,Footprint> pending=new Dictionary<int,Footprint>();
        readonly List<Change> log=new List<Change>();
        int oldestLogged=int.MinValue;
        bool changed,rebuilding;
        public int Revision{get;private set;}

        public void Begin(){pending.Clear();changed=false;rebuilding=true;}
        public void Record(int id,Vector3 position,Vector3 center,Vector3 extents,Vector3 min,Vector3 max,Quaternion rotation,bool defense)
        {
            if(!rebuilding)return;
            var next=new Footprint{Position=position,Center=center,Extents=extents,Min=min,Max=max,Rotation=rotation,Defense=defense};
            Footprint older;
            changed|=!published.TryGetValue(id,out older)||!next.Matches(older);
            pending[id]=next;
        }
        public void Complete()
        {
            if(!rebuilding)return;
            if(changed||pending.Count!=published.Count)
            {
                unchecked{Revision++;}
                var regions=new List<Change>();
                foreach(var pair in pending)
                {
                    Footprint older;
                    if(published.TryGetValue(pair.Key,out older))
                    {
                        if(pair.Value.Matches(older))continue;
                        regions.Add(new Change{Revision=Revision,Min=older.Min,Max=older.Max});
                    }
                    regions.Add(new Change{Revision=Revision,Min=pair.Value.Min,Max=pair.Value.Max});
                }
                foreach(var pair in published)
                    if(!pending.ContainsKey(pair.Key))regions.Add(new Change{Revision=Revision,Min=pair.Value.Min,Max=pair.Value.Max});
                if(regions.Count>MaximumRegionsPerRevision)Append(new Change{Revision=Revision,Global=true});
                else foreach(var r in regions)Append(r);
            }
            var previous=published;published=pending;pending=previous;
            rebuilding=false;
        }
        public void Invalidate(){unchecked{Revision++;}Append(new Change{Revision=Revision,Global=true});}

        void Append(Change c)
        {
            log.Add(c);
            if(log.Count>MaximumLoggedChanges){int drop=log.Count-MaximumLoggedChanges/2;oldestLogged=log[drop-1].Revision;log.RemoveRange(0,drop);}
        }

        // Boxes changed after `revision`. False when a global change happened or the log was truncated.
        public bool ChangedSince(int revision,List<Vector3> minimums,List<Vector3> maximums)
        {
            if(revision==Revision)return true;
            if(revision<oldestLogged||revision>Revision)return false;
            foreach(var c in log)
            {
                if(c.Revision<=revision)continue;
                if(c.Global)return false;
                minimums.Add(c.Min);maximums.Add(c.Max);
            }
            return true;
        }
    }
}
