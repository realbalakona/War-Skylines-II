import bpy,json,sys
from pathlib import Path
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R/'M1134_R30_Loaded_Launcher'
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend'))
u={}
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.get('high_detail_source') or not o.data.polygons:continue
 lod=o.get('LOD',0)
 for m in o.data.materials:
  if not m:continue
  name=m.name
  k=name if lod==0 else f'LOD{lod}'
  if not o.data.uv_layers:continue
  me=o.data;uv=me.uv_layers.active.data;me.calc_loop_triangles()
  u.setdefault(k,[])
  for t in me.loop_triangles:
   if me.materials[t.material_index]!=m:continue
   u[k].append([list(uv[i].uv)for i in t.loops])
(O/'Work/UV_OCCUPANCY.json').write_text(json.dumps(u))
