using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using GroundInvasion.Unity;
using static GroundInvasion.Unity.GroundVehicleVisual;

namespace GroundInvasion.Unity
{
    partial class GroundVehicleVisual
    {
     // Fix48: nested by the patcher inside GroundVehicleVisual (private access to its asset cache).
     // GroundVehicleVisual shares one parsed model (meshes, textures, material) per model directory, but
     // destroys it when the last vehicle using it is disposed - i.e. after every wave - so each new wave
     // re-read model.json (up to 2 MB) and rebuilt meshes and textures on the main thread at deployment.
     // Warmup holds one extra reference per model for the session, so the asset survives between waves,
     // and loads it during the search (one model per step) instead of inside the deployment frame.
     internal static class GroundModelWarmup
     {
      static readonly HashSet<string> Held=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      public static int Loaded,Reused,Reloaded,Failed;

      public static bool IsHeld(string directory)
      {
       if(string.IsNullOrEmpty(directory))return false;
       string full=Path.GetFullPath(directory);GroundVehicleVisual.Asset asset;
       return Held.Contains(full)&&GroundVehicleVisual.Cache.TryGetValue(full,out asset)&&Valid(asset);
      }

      // Ensures the model's shared asset exists and holds one session reference to it.
      public static bool Hold(string directory)
      {
       if(string.IsNullOrEmpty(directory))return false;
       string full;
       try{full=Path.GetFullPath(directory);}catch{Failed++;return false;}
       GroundVehicleVisual.Asset asset;
       bool cached=GroundVehicleVisual.Cache.TryGetValue(full,out asset);
       if(cached&&!Valid(asset))
       {
        // Unity unloaded the meshes (e.g. an asset unload between saves): forget the stale entry.
        GroundVehicleVisual.Cache.Remove(full);Held.Remove(full);cached=false;Reloaded++;
       }
       if(cached&&Held.Contains(full)){Reused++;return true;}
       if(!cached)
       {
        if(!File.Exists(Path.Combine(full,"model.json"))){Failed++;return false;}
        try{asset=GroundVehicleVisual.ReadAsset(full,null);}
        catch(Exception error){Failed++;Debug.LogWarning("GroundInvasion: model warm-up failed for "+Path.GetFileName(full)+": "+error.GetBaseException().Message);return false;}
        GroundVehicleVisual.Cache.Add(full,asset);Loaded++;
       }
       else Reused++;
       asset.References++;Held.Add(full);
       return true;
      }

      static bool Valid(GroundVehicleVisual.Asset asset)
      {
       if(asset==null)return false;
       if(asset.Meshes!=null)foreach(var mesh in asset.Meshes)if(mesh==null)return false;
       // Texture slots may legitimately be empty, so only meshes are checked.
       return true;
      }
     }
    }
}
