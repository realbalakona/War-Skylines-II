using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion
{
 // Fix44 spawn approach search, Fix45 thin-wall repair. One lazily sampled passability raster over
 // the start-goal box: every cell is sampled once through the authoritative footprint sampler.
 // Fix45: (1) every move also samples the ground between its two points (cached per move), so an
 // obstacle thinner than the gap between two cell footprints is seen by the search itself; (2) a cell
 // near a building-blocked centre (that cell and its neighbours) offers its passable third-of-a-cell
 // offset points as extra search nodes, so a narrow gap is usable wherever it lies relative to the grid.
 // The node path is string-pulled and every kept leg is proven with IncrementalNavigation.Segment; a
 // failing leg falls back to its node-to-node legs, and a failing node leg blocks that node (or move)
 // and repairs the search (bounded). Main-thread cooperative work.
 public sealed class SpawnRasterRoute
 {
  // Weighted Euclidean heuristic: an exact-optimal 9 km detour needs ~78k expansions on this grid;
  // 1.5x keeps it focused (string-pulling and Segment proofs still decide the actual route).
  public const float HeuristicWeight=1.5f;
  public const float CellSize=16f,MinimumPadding=300f,MaximumPadding=2000f,PaddingFraction=.2f,StepAllowance=.75f,MaximumLeg=1000f;
  public const int MaximumCellsPerAxis=1024,DefaultExpansions=60000,MaximumRepairs=8,YieldInterval=32;
  const int Slots=9; // node = cell*9 + slot; slot 0 = centre (or the exact endpoint), 1..8 = offsets
  public int Expansions,CellSamples,MoveSamples,ShiftedCells,Repairs,Legs,LegFallbacks,Width,Height;public float Cell,Padding;public string Failure;

  readonly IncrementalNavigation nav;readonly float radius,grade,spacing;readonly Vector3 start,goal;
  float minX,minZ,moveSpacing,moveRadius;int nx,nz,startCell,goalCell;
  // Node heights. NaN = impassable or blocked. Missing = not yet sampled.
  readonly Dictionary<int,float> heights=new Dictionary<int,float>();
  // Passable offset nodes of cells near buildings ("dense" cells: a building-blocked cell and its
  // eight neighbours), giving sample rows 1/3 cell apart on both sides of a wall.
  readonly Dictionary<int,List<int>> offsets=new Dictionary<int,List<int>>();
  readonly HashSet<int> dense=new HashSet<int>();
  readonly HashSet<long> blockedMoves=new HashSet<long>();
  // Per-move verdict of the samples between two node points (cached, symmetric).
  readonly Dictionary<long,bool> moves=new Dictionary<long,bool>();
  static readonly int[] OffsetX={-1,1,0,0,-1,1,-1,1},OffsetZ={0,0,-1,1,-1,-1,1,1};
  int work;

  SpawnRasterRoute(IncrementalNavigation nav,RoutePlannerSettings settings,Vector3 start,Vector3 goal,float radius)
  {
   this.nav=nav;this.start=start;this.goal=goal;this.radius=radius;
   var limits=settings??new RoutePlannerSettings();grade=(float)Math.Tan(limits.MaximumSlopeDegrees*Math.PI/180);spacing=limits.SegmentSampleSpacing;
  }

  public static IEnumerator<int> Find(IncrementalNavigation nav,RoutePlannerSettings settings,Vector3 start,Vector3 goal,float radius,
   IncrementalNavigation.Result result,int maximumExpansions,SpawnRasterRoute[] diagnostics=null)
  {
   var raster=new SpawnRasterRoute(nav,settings,start,goal,radius);
   if(diagnostics!=null&&diagnostics.Length>0)diagnostics[0]=raster;
   return raster.Run(result,Math.Max(1,maximumExpansions));
  }

  int Index(int x,int z){return x+z*nx;}
  int CellOf(Vector3 p){int x=(int)Math.Floor((p.X-minX)/Cell),z=(int)Math.Floor((p.Z-minZ)/Cell);if(x<0||z<0||x>=nx||z>=nz)return -1;return Index(x,z);}
  static int CellOfNode(int node){return node/Slots;}
  static int CentreNode(int cell){return cell*Slots;}
  Vector3 Location(int node,float y)
  {
   int cell=node/Slots,slot=node%Slots;
   if(slot==0&&cell==startCell)return start;if(slot==0&&cell==goalCell)return goal;
   int x=cell%nx,z=cell/nx;var p=new Vector3(minX+(x+.5f)*Cell,y,minZ+(z+.5f)*Cell);
   if(slot>0){p.X+=OffsetX[slot-1]*Cell/3;p.Z+=OffsetZ[slot-1]*Cell/3;}
   return p;
  }
  Vector3 Point(int node){float h;heights.TryGetValue(node,out h);var p=Location(node,h);if(node==CentreNode(startCell)||node==CentreNode(goalCell))return p;p.Y=h;return p;}
  static long Move(int a,int b){int lo=Math.Min(a,b),hi=Math.Max(a,b);return ((long)lo<<32)|(uint)hi;}
  bool Passable(int node){float h;return heights.TryGetValue(node,out h)&&!float.IsNaN(h);}

  // Samples a cell's centre once; the Y hint is the neighbour's surface so layered roads stay
  // continuous. A centre blocked by a building also samples the eight offset points once.
  IEnumerator<int> Ensure(int cell,float hint)
  {
   int centre=CentreNode(cell);if(heights.ContainsKey(centre))yield break;
   bool endpoint=cell==startCell||cell==goalCell;
   Vector3 p=Location(centre,hint);
   var sample=new NavigationSample();
   using(var w=nav.Sample(p,radius,sample))while(w.MoveNext())yield return 0;
   CellSamples++;
   float h=nav.Passable(sample)?sample.Value.Height:float.NaN;
   // Endpoints must stay on their own surface layer.
   if(endpoint&&!float.IsNaN(h)&&Math.Abs(h-p.Y)>.75f)h=float.NaN;
   heights[centre]=h;
   if(float.IsNaN(h)&&!endpoint&&sample.Known&&sample.Value.IsBuilding)
   {
    int cx=cell%nx,cz=cell/nx;
    for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){int x=cx+dx,z=cz+dz;if(x>=0&&z>=0&&x<nx&&z<nz)dense.Add(Index(x,z));}
    using(var w=EnsureOffsets(cell,hint))while(w.MoveNext())yield return 0;
   }
  }

  // Samples the eight offset points of a dense cell once (never for endpoint cells).
  IEnumerator<int> EnsureOffsets(int cell,float hint)
  {
   if(offsets.ContainsKey(cell)||cell==startCell||cell==goalCell)yield break;
   var list=new List<int>(8);offsets[cell]=list;
   for(int k=1;k<Slots;k++)
   {
    int node=CentreNode(cell)+k;var q=Location(node,hint);var moved=new NavigationSample();
    using(var w=nav.Sample(q,radius,moved))while(w.MoveNext())yield return 0;
    CellSamples++;
    float m=nav.Passable(moved)?moved.Value.Height:float.NaN;heights[node]=m;
    if(!float.IsNaN(m))list.Add(node);
   }
   if(list.Count>0)ShiftedCells++;
  }

  // Passable nodes of an (ensured) cell: the centre plus, for a dense cell, its offset nodes.
  void Nodes(int cell,List<int> output)
  {
   output.Clear();int centre=CentreNode(cell);
   if(Passable(centre))output.Add(centre);
   List<int> list;if(offsets.TryGetValue(cell,out list))foreach(int node in list)if(Passable(node))output.Add(node);
  }

  bool Step(int a,int b)
  {
   if(blockedMoves.Contains(Move(a,b)))return false;
   float ha=heights[a],hb=heights[b];if(float.IsNaN(ha)||float.IsNaN(hb))return false;
   return Math.Abs(hb-ha)<=grade*IncrementalNavigation.Distance(Point(a),Point(b))+StepAllowance;
  }

  // Footprint samples between two node points, at most moveSpacing apart (less than one footprint
  // diameter, so any obstacle crossing the move - which blocks a band at least 2r wide - is hit).
  // Each sample must be passable and within the height rule of its neighbour. Cached per move.
  IEnumerator<int> Between(int a,int b)
  {
   long key=Move(a,b);if(moves.ContainsKey(key))yield break;
   int lo=Math.Min(a,b),hi=Math.Max(a,b);var pa=Point(lo);var pb=Point(hi);
   double d=IncrementalNavigation.Distance(pa,pb);int count=Math.Max(0,(int)Math.Ceiling(d/moveSpacing)-1);
   bool clear=true;float previous=pa.Y;double step=d/(count+1);
   for(int i=1;i<=count&&clear;i++)
   {
    var q=Vector3.Lerp(pa,pb,(float)i/(count+1));
    // In-between samples use the same widened footprint as Segment's in-between samples.
    var sample=new NavigationSample();
    using(var w=nav.Sample(q,moveRadius,sample))while(w.MoveNext())yield return 0;
    MoveSamples++;
    if(!nav.Passable(sample)||Math.Abs(sample.Value.Height-previous)>grade*step+StepAllowance)clear=false;
    else previous=sample.Value.Height;
   }
   if(clear&&Math.Abs(pb.Y-previous)>grade*step+StepAllowance)clear=false;
   moves[key]=clear;
  }

  // A move between nodes of neighbouring cells needs both nodes passable, the height rule, and clear
  // ground between them. A diagonal also needs both corner cells' centres and all four sides of its
  // 2x2 block clear, so any wall separating the two cells is crossed by at least one sampled side.
  IEnumerator<int> MoveClear(int a,int b,Action<bool> verdict)
  {
   if(!Passable(a)||!Passable(b)||!Step(a,b)){verdict(false);yield break;}
   int ca=CellOfNode(a),cb=CellOfNode(b);int ax=ca%nx,az=ca/nx,bx=cb%nx,bz=cb/nx;
   if(ax!=bx&&az!=bz)
   {
    int c1=Index(bx,az),c2=Index(ax,bz);
    using(var w=Ensure(c1,heights[a]))while(w.MoveNext())yield return 0;
    using(var w=Ensure(c2,heights[a]))while(w.MoveNext())yield return 0;
    int n1=CentreNode(c1),n2=CentreNode(c2);
    if(!Passable(n1)||!Passable(n2)){verdict(false);yield break;}
    foreach(var side in new[]{Move(a,n1),Move(a,n2),Move(n1,b),Move(n2,b)})
    {
     int s1=(int)(side>>32),s2=(int)(uint)side;
     using(var w=Between(s1,s2))while(w.MoveNext())yield return 0;
     if(!moves[side]){verdict(false);yield break;}
    }
    verdict(true);yield break;
   }
   using(var w=Between(a,b))while(w.MoveNext())yield return 0;
   verdict(moves[Move(a,b)]);
  }

  struct Open{public int Node;public float F,G;}
  static void Push(List<Open> heap,Open e){heap.Add(e);int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(heap[p].F<=e.F)break;heap[i]=heap[p];i=p;}heap[i]=e;}
  static Open Pop(List<Open> heap){var first=heap[0];var e=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return first;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&heap[c+1].F<heap[c].F)c++;if(heap[c].F>=e.F)break;heap[i]=heap[c];i=c;}heap[i]=e;return first;}

  IEnumerator<int> Run(IncrementalNavigation.Result result,int maximumExpansions)
  {
   double distance=IncrementalNavigation.Distance(start,goal);
   Padding=(float)Math.Max(MinimumPadding,Math.Min(MaximumPadding,distance*PaddingFraction));
   minX=Math.Min(start.X,goal.X)-Padding;minZ=Math.Min(start.Z,goal.Z)-Padding;
   float spanX=Math.Abs(start.X-goal.X)+2*Padding,spanZ=Math.Abs(start.Z-goal.Z)+2*Padding;
   Cell=Math.Max(CellSize,Math.Max(spanX,spanZ)/MaximumCellsPerAxis);
   moveSpacing=Math.Max(1f,Math.Min(Cell*.5f,2*radius*.85f));moveRadius=radius+spacing*.5f;
   nx=Math.Max(1,Math.Min(MaximumCellsPerAxis,(int)Math.Ceiling(spanX/Cell)));nz=Math.Max(1,Math.Min(MaximumCellsPerAxis,(int)Math.Ceiling(spanZ/Cell)));Width=nx;Height=nz;
   startCell=CellOf(start);goalCell=CellOf(goal);
   if(startCell<0||goalCell<0){Fail(result,"RasterBounds");yield break;}
   using(var w=Ensure(startCell,start.Y))while(w.MoveNext())yield return 0;
   using(var w=Ensure(goalCell,goal.Y))while(w.MoveNext())yield return 0;
   if(!Passable(CentreNode(startCell))||!Passable(CentreNode(goalCell))){Fail(result,"EndpointBlocked");yield break;}

   var path=new List<int>();
   for(int attempt=0;;attempt++)
   {
    path.Clear();bool found=false;string failure=null;
    using(var search=AStar(path,maximumExpansions,result,r=>found=r,f=>failure=f))while(search.MoveNext())yield return 0;
    if(!found){Fail(result,failure??"RasterDisconnected");yield break;}
    var route=new List<Vector3>();int blocked=-1;long blockedMove=-1;
    using(var proof=Prove(path,route,(node,move)=>{blocked=node;blockedMove=move;}))while(proof.MoveNext())yield return 0;
    if(blocked<0&&blockedMove<0)
    {
     result.Route=route;result.Success=true;result.Failure="";
     result.Samples+=CellSamples+MoveSamples;yield break;
    }
    if(attempt>=MaximumRepairs){Fail(result,"RasterRepairLimit");yield break;}
    Repairs++;
    if(blocked>=0)heights[blocked]=float.NaN;else blockedMoves.Add(blockedMove);
    yield return 0;
   }
  }

  void Fail(IncrementalNavigation.Result result,string failure){Failure=failure;result.Success=false;result.Failure=failure;result.Samples+=CellSamples+MoveSamples;}

  IEnumerator<int> AStar(List<int> path,int maximumExpansions,IncrementalNavigation.Result result,Action<bool> found,Action<string> failure)
  {
   var g=new Dictionary<int,float>();var parent=new Dictionary<int,int>();var closed=new HashSet<int>();var open=new List<Open>();
   int origin=CentreNode(startCell),target=CentreNode(goalCell);var candidates=new List<int>(8);
   g[origin]=0;Push(open,new Open{Node=origin,G=0,F=HeuristicWeight*(float)IncrementalNavigation.Distance(start,goal)});
   while(open.Count>0)
   {
    if(Expansions>=maximumExpansions){failure("ExpansionBudget");found(false);yield break;}
    var e=Pop(open);float known;
    if(closed.Contains(e.Node)||g.TryGetValue(e.Node,out known)&&e.G>known)continue;
    if(!Passable(e.Node))continue;
    closed.Add(e.Node);Expansions++;result.Expanded++;
    if(++work%YieldInterval==0)yield return 0;
    if(e.Node==target)
    {
     for(int at=target;;){path.Add(at);int previous;if(!parent.TryGetValue(at,out previous))break;at=previous;}
     path.Reverse();found(true);yield break;
    }
    int cell=CellOfNode(e.Node);int x=cell%nx,z=cell/nx;var here=Point(e.Node);
    for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
    {
     if(dx==0&&dz==0)continue;int ax=x+dx,az=z+dz;if(ax<0||az<0||ax>=nx||az>=nz)continue;
     int neighbour=Index(ax,az);
     using(var w=Ensure(neighbour,heights[e.Node]))while(w.MoveNext())yield return 0;
     if(dense.Contains(neighbour))using(var w=EnsureOffsets(neighbour,heights[e.Node]))while(w.MoveNext())yield return 0;
     Nodes(neighbour,candidates);
     for(int c=0;c<candidates.Count;c++)
     {
      int next=candidates[c];if(closed.Contains(next))continue;
      bool allowed=false;
      using(var w=MoveClear(e.Node,next,v=>allowed=v))while(w.MoveNext())yield return 0;
      if(!allowed)continue;
      var there=Point(next);float cost=e.G+(float)IncrementalNavigation.Distance(here,there);
      float previousCost;if(g.TryGetValue(next,out previousCost)&&previousCost<=cost)continue;
      g[next]=cost;parent[next]=e.Node;
      Push(open,new Open{Node=next,G=cost,F=cost+HeuristicWeight*(float)IncrementalNavigation.Distance(there,goal)});
     }
    }
   }
   failure("RasterDisconnected");found(false);
  }

  // Raster line of sight between two path points over cell centres only (an offset node never
  // string-pulls; it stays a waypoint): every crossed cell centre known (sampled lazily), passable,
  // and each consecutive pair passing the same move rule as the search.
  IEnumerator<int> Sight(Vector3 a,Vector3 b,Action<bool> verdict)
  {
   double length=IncrementalNavigation.Distance(a,b);int steps=Math.Max(1,(int)Math.Ceiling(length/(Cell*.5f)));
   int previous=CellOf(a);if(previous<0||!Passable(CentreNode(previous))||IncrementalNavigation.Distance(Point(CentreNode(previous)),a)>.01){verdict(false);yield break;}
   for(int i=1;i<=steps;i++)
   {
    int cell=CellOf(Vector3.Lerp(a,b,(float)i/steps));if(cell<0){verdict(false);yield break;}
    if(cell==previous)continue;
    using(var w=Ensure(cell,heights[CentreNode(previous)]))while(w.MoveNext())yield return 0;
    bool allowed=false;
    using(var w=MoveClear(CentreNode(previous),CentreNode(cell),v=>allowed=v))while(w.MoveNext())yield return 0;
    if(!allowed){verdict(false);yield break;}
    previous=cell;
    if(++work%YieldInterval==0)yield return 0;
   }
   verdict(IncrementalNavigation.Distance(Point(CentreNode(previous)),b)<=.01);
  }

  IEnumerator<int> Prove(List<int> path,List<Vector3> route,Action<int,long> block)
  {
   route.Add(start);
   if(path.Count==1)
   {
    var only=new IncrementalNavigation.SegmentResult();
    using(var w=nav.Segment(start,goal,radius,only))while(w.MoveNext())yield return 0;
    if(!only.Success){block(-1,Move(path[0],path[0]));yield break;}
    Append(route,start,goal,only.Profile);yield break;
   }
   int from=0;
   while(from<path.Count-1)
   {
    // String-pull: extend while the raster still sees the next path point (bounded leg length).
    int to=from+1;
    while(to+1<path.Count&&IncrementalNavigation.Distance(Point(path[from]),Point(path[to+1]))<=MaximumLeg)
    {
     bool clear=false;
     using(var w=Sight(Point(path[from]),Point(path[to+1]),v=>clear=v))while(w.MoveNext())yield return 0;
     if(!clear)break;to++;
    }
    var a=Point(path[from]);var b=Point(path[to]);
    var leg=new IncrementalNavigation.SegmentResult();
    using(var w=nav.Segment(a,b,radius,leg))while(w.MoveNext())yield return 0;
    Legs++;
    if(leg.Success){Append(route,a,b,leg.Profile);from=to;continue;}
    // Fall back to the unsmoothed node-to-node legs of this span.
    LegFallbacks++;
    for(int k=from;k<to;k++)
    {
     var p=Point(path[k]);var q=Point(path[k+1]);
     var nodeLeg=new IncrementalNavigation.SegmentResult();
     using(var w=nav.Segment(p,q,radius,nodeLeg))while(w.MoveNext())yield return 0;
     Legs++;
     if(!nodeLeg.Success)
     {
      // Locate the failing sample; block the next node when the failure lies in its cell (never an
      // endpoint), otherwise forbid only this move.
      int samples=Math.Max(1,(int)Math.Ceiling(IncrementalNavigation.Distance(p,q)/Math.Max(.1f,spacing)))*2;
      var failed=Vector3.Lerp(p,q,Math.Min(1f,(float)nodeLeg.Profile.Count/samples));
      int nextCell=CellOfNode(path[k+1]);
      if(CellOf(failed)==nextCell&&nextCell!=goalCell&&nextCell!=startCell)block(path[k+1],-1);
      else block(-1,Move(path[k],path[k+1]));
      yield break;
     }
     Append(route,p,q,nodeLeg.Profile);
    }
    from=to;
   }
  }

  // Same representation as SpawnApproachPlanner.AcrossMap: a level leg keeps one waypoint,
  // otherwise the validated height profile is kept.
  static void Append(List<Vector3> route,Vector3 a,Vector3 b,List<Vector3> profile)
  {
   bool planar=true;
   for(int j=1;j<profile.Count-1&&planar;j++)if(Math.Abs(profile[j].Y-Vector3.Lerp(a,b,(float)j/(profile.Count-1)).Y)>.05f)planar=false;
   if(planar||profile.Count<2)route.Add(profile.Count>0?profile[profile.Count-1]:b);
   else for(int j=1;j<profile.Count;j++)route.Add(profile[j]);
  }
 }
}
