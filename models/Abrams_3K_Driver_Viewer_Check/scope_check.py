from pathlib import Path
import bpy,json,hashlib,csv
from mathutils.bvhtree import BVHTree
D=Path(__file__).resolve().parent;P=D.parent/'Abrams_3K_Roof_and_LOD'
def get(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False);result={};trees={}
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  m=o.data;m.calc_loop_triangles();pts=[o.matrix_world@v.co for v in m.vertices];trees[o.name]=BVHTree.FromPolygons(pts,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True);rows=[]
  for t in m.loop_triangles:
   v=[tuple(round(float(x),6) for x in (*pts[m.loops[i].vertex_index],*m.corner_normals[i].vector,*m.uv_layers.active.data[i].uv)) for i in t.loops]
   rows.append(min(tuple(v[j:]+v[:j]) for j in (0,1,2)))
  result[o.name]=hashlib.sha256(repr(sorted(rows)).encode()).hexdigest()
 contacts={n:bool(tree.overlap(trees['Driver_hatch'])) for n,tree in trees.items() if n.startswith('Driver_periscope_glass') and 'Driver_hatch' in trees}
 return result,contacts
scope={}
for var in ('APS','NoAPS'):
 for lod in range(3):
  f=f'FBX/{var}/M1A2Abrams_{var}_LOD{lod}.fbx'
  prev,pc=get(P/f);new,nc=get(D/f);assert prev.keys()==new.keys()
  delta=sorted(n for n in prev if prev[n]!=new[n]);assert len(delta)==(3 if lod==0 else 0) and all(n.startswith('Driver_periscope_glass') for n in delta)
  if lod==0:assert len(nc)==3 and all(nc.values()) and not any(pc.values())
  scope[f]={'changedObjects':delta,'beforeHatchContact':pc,'afterHatchContact':nc}
(D/'geometry_delta.json').write_text(json.dumps(scope,indent=2))

