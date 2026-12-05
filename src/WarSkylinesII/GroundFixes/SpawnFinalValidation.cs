using System;
using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    public sealed class SpawnFinalValidation
    {
        public bool Valid,Changed;
        public string Failure;

        public IEnumerator<int> Check(IncrementalNavigation nav,IncrementalWavePlan plan,InvasionWaveSettings settings,
            IList<Vector3> city,IList<Vector3> protectedSites)
        {
            Valid=Changed=false;Failure=null;
            int revision=nav.Revision;
            using(var validation=CheckGeometry(nav,plan,settings,city,protectedSites))
            while(revision==nav.Revision)
            {
                if(!validation.MoveNext())
                {
                    if(revision==nav.Revision){Valid=Failure==null;yield break;}
                    break;
                }
                yield return 0;
            }
            Changed=true;
            Failure="Geometry changed during final verification";
        }

        IEnumerator<int> CheckGeometry(IncrementalNavigation nav,IncrementalWavePlan plan,InvasionWaveSettings settings,
            IList<Vector3> city,IList<Vector3> protectedSites)
        {
            if(city.Count==0||plan.Units.Count==0){Failure="No current city or formation to verify";yield break;}
            bool hasCityApproach=plan.ArtilleryStaging;
            float minimum=plan.ArtilleryStaging?ArtilleryFallback.MinimumDistance:new SpawnPlacementSettings().MinimumDistance;
            foreach(var slot in plan.Units)
            {
                if(slot.Route==null||slot.Route.Count<2){Failure="Formation member has no route";yield break;}
                var seed=slot.Route[0];
                var ground=new NavigationSample();
                using(var sample=nav.Sample(seed,slot.Movement.Radius,ground))while(sample.MoveNext())yield return 0;
                if(!nav.Passable(ground)||Math.Abs(seed.Y-ground.Value.Height)>.1)
                {Failure="Spawn footprint or surface height changed";yield break;}
            }
            for(int i=0;i<plan.Units.Count;i++)
            for(int j=i+1;j<plan.Units.Count;j++)
            {
                var a=plan.Units[i];var b=plan.Units[j];
                if(IncrementalNavigation.Distance(a.Route[0],b.Route[0])<a.Movement.Radius+b.Movement.Radius+settings.SpawnSeparation)
                {Failure="Formation no longer has separated spawn positions";yield break;}
            }
            for(int group=0;group<2;group++)
            foreach(var point in group==0?city:protectedSites)
            {
                if(group==0&&IncrementalNavigation.Distance(point,plan.Objective)<=220)hasCityApproach=true;
                foreach(var slot in plan.Units)
                    if(IncrementalNavigation.Distance(slot.Route[0],point)<minimum+slot.Movement.Radius)
                    {Failure="Spawn is too close to a current city asset";yield break;}
                yield return 0;
            }
            if(!hasCityApproach){Failure="Approach no longer leads to the city";yield break;}

            foreach(var slot in plan.Units)
            {
                if(plan.ArtilleryStaging)
                {
                    if(slot.Role=="howitzer")
                    {
                        var origin=slot.Route[0];
                        double range=IncrementalNavigation.Distance(origin,plan.Objective);
                        if(range<GroundArtilleryWeapons.MinimumEngagementRange||
                           range+slot.Movement.Radius>GroundArtilleryWeapons.MaximumEngagementRange||
                           Math.Abs(plan.Objective.Y-origin.Y)>range*.5)
                        {Failure="Battery target moved outside the usable staging range";yield break;}
                    }
                    if(slot.ForwardPost.HasValue)
                    {
                        var connector=new IncrementalNavigation.SegmentResult();
                        using(var work=nav.Segment(slot.Route[0],slot.ForwardPost.Value,slot.Movement.Radius,connector))
                            while(work.MoveNext())yield return 0;
                        if(!connector.Success)slot.ForwardPost=null;
                    }
                    continue;
                }

                for(int i=1;i<slot.Route.Count;i++)
                {
                    var segment=new IncrementalNavigation.SegmentResult();
                    using(var work=nav.Segment(slot.Route[i-1],slot.Route[i],slot.Movement.Radius,segment))
                        while(work.MoveNext())yield return 0;
                    if(!segment.Success){Failure="Final route blocked or surface changed at leg "+i;yield break;}
                }
            }
        }
    }
}
