import bpy,json,sys
from pathlib import Path
from mathutils import Vector
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R/'M1134_R30_Loaded_Launcher'
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend'))
rows=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.get('high_detail_source') or o.get('LOD',0)!=0 or not o.data.polygons: continue
 o.data.calc_loop_triangles()
 if any(k in o.name.lower() for k in ['ets','tow','launcher','bore','tube','enclosure']):
  vs=[o.matrix_world@v.co for v in o.data.vertices]
  rows.append(dict(name=o.name,triangles=len(o.data.loop_triangles),verts=len(vs),group=o.get('group'),bounds=[[min(v[k] for v in vs),max(v[k] for v in vs)]for k in range(3)],materials=[m.name for m in o.data.materials if m]))
(O/'Work/LAUNCHER_INVENTORY.json').write_text(json.dumps(rows,indent=2))
for r in rows: print(r)
