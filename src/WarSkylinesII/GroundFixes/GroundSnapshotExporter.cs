using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using GroundInvasion;
using WorldAdapter=WarSkylinesII.GroundIntegration.GroundWorldAdapter;
using WarSkylinesII.Navigation;
using static WarSkylinesII.GroundIntegration.GroundWorldAdapter;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundWorldAdapter
    {
     // Fix49: nested by the patcher inside GroundWorldAdapter (reads its indexed sites). Exports a
     // GroundSnapshot of the loaded city when the player has placed a request file:
     //   %USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\ModsData\WarSkylinesII\GroundSnapshots\REQUEST.txt
     // It runs at the start of the next ground search, inside the 2 ms planning budget, writes
     // ground-snapshot_<time>.wsgs (+ .txt summary) next to the request, and records the request's
     // timestamp in REQUEST.txt.done so the same request is exported once. Nothing is deleted.
     internal static class GroundSnapshotExporter
     {
      public const float DefaultCell=16f,MinimumCell=4f,MaximumCell=64f;
      public static string Folder{get{return Path.Combine(UnityEngine.Application.persistentDataPath,"ModsData","WarSkylinesII","GroundSnapshots");}}

      public static IEnumerator<int> RunIfRequested(WorldAdapter w,Action<string> phase)
      {
       string folder,request,marker;
       try{folder=Folder;request=Path.Combine(folder,"REQUEST.txt");marker=request+".done";}catch{yield break;}
       if(!File.Exists(request))yield break;
       string stamp=File.GetLastWriteTimeUtc(request).Ticks.ToString(CultureInfo.InvariantCulture);
       if(File.Exists(marker)&&File.ReadAllText(marker).Trim()==stamp)yield break;
       float cell=DefaultCell;
       foreach(var line in File.ReadAllLines(request))
       {
        var t=line.Trim();float value;
        if(t.StartsWith("cell=",StringComparison.OrdinalIgnoreCase)&&float.TryParse(t.Substring(5),NumberStyles.Float,CultureInfo.InvariantCulture,out value))cell=Math.Max(MinimumCell,Math.Min(MaximumCell,value));
       }
       string name="ground-snapshot_"+DateTime.Now.ToString("yyyyMMdd_HHmmss",CultureInfo.InvariantCulture);
       string path=Path.Combine(folder,name+".wsgs");
       var result=new string[1];
       using(var work=Export(w,path,name,cell,phase,result))while(work.MoveNext())yield return 0;
       if(result[0]!=null)
       {
        File.WriteAllText(marker,stamp);
        File.WriteAllText(Path.Combine(folder,name+".txt"),result[0]);
        WarSkylinesII.WarLog.Info("GROUND SNAPSHOT EXPORTED: "+result[0].Replace(Environment.NewLine," "));
       }
      }

      public static IEnumerator<int> Export(WorldAdapter w,string path,string label,float cell,Action<string> phase,string[] summary)
      {
       var watch=Stopwatch.StartNew();long work=0;
       var bounds=WorldAdapter.GroundRaidMapDriver.Bounds(w);
       if(bounds==null){WarSkylinesII.WarLog.Warn("GROUND SNAPSHOT: map bounds unavailable");yield break;}
       var s=new GroundSnapshot{Label=label,Created=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture),Source="War Skylines II ground snapshot exporter (Fix49)",MinX=bounds.MinX,MinZ=bounds.MinZ,Cell=cell};
       s.NodesX=(int)Math.Floor((bounds.MaxX-bounds.MinX)/cell)+1;s.NodesZ=(int)Math.Floor((bounds.MaxZ-bounds.MinZ)/cell)+1;
       long nodes=(long)s.NodesX*s.NodesZ;
       if(s.NodesX<2||s.NodesZ<2||nodes>16L*1024*1024){WarSkylinesII.WarLog.Warn("GROUND SNAPSHOT: grid too large ("+s.NodesX+"x"+s.NodesZ+"); use a larger cell");yield break;}
       s.Heights=new float[nodes];s.Depths=new float[nodes];int failed=0;
       for(int z=0;z<s.NodesZ;z++)
       {
        for(int x=0;x<s.NodesX;x++)
        {
         int i=x+z*s.NodesX;float h,d;Vector3 n;
         if(w.Surface(new Vector3(s.MinX+x*cell,0,s.MinZ+z*cell),out h,out n,out d)){s.Heights[i]=h;s.Depths[i]=d;}
         else{s.Heights[i]=float.NaN;s.Depths[i]=0;failed++;}
         if(++work%512==0){phase("exporting ground snapshot: terrain "+(int)(100.0*i/nodes)+"%");yield return 0;}
        }
       }
       var city=new HashSet<int>();foreach(var site in w.CitySites){city.Add(site.Id);s.City.Add(site.Position);}
       foreach(var site in w.Defenses)s.Protected.Add(site.Position);
       phase("exporting ground snapshot: buildings");yield return 0;
       foreach(var site in w.byId.Values)
       {
        s.Boxes.Add(new GroundSnapshotBox{Center=site.Box.Center,HalfExtents=site.Box.HalfExtents,Rotation=site.Box.Rotation,Defense=site.Defense,City=city.Contains(site.Id)});
        if(++work%512==0)yield return 0;
       }
       phase("exporting ground snapshot: roads");
       using(var roads=((RoadNetwork)(object)w.Roads).ExportSegments(s.RoadPoints,s.RoadA,s.RoadB,s.RoadHalfWidth))while(roads.MoveNext())yield return 0;
       phase("exporting ground snapshot: writing file");yield return 0;
       string partial=path+".partial";
       using(var stream=File.Create(partial))s.Write(stream);
       File.Move(partial,path);
       summary[0]="file="+path+Environment.NewLine+"grid="+s.NodesX+"x"+s.NodesZ+" cell="+cell+" unknownNodes="+failed+Environment.NewLine+
        "bounds="+s.MinX+","+s.MinZ+" .. "+s.MaxX+","+s.MaxZ+Environment.NewLine+"buildings="+s.Boxes.Count+" citySites="+s.City.Count+" protected="+s.Protected.Count+Environment.NewLine+
        "roadPoints="+s.RoadPoints.Count+" roadSegments="+s.RoadA.Count+Environment.NewLine+"exportMs="+watch.ElapsedMilliseconds+" bytes="+new FileInfo(path).Length;
      }
     }
    }
}
