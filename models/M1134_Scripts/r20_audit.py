import bpy,json,hashlib
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';data={}
for label,path in [('R18',R/'M1134_R19_Focused_Rebuild/Backup/M1134_R18_EDITABLE_UNCHANGED.blend'),('R19',O/'Backup/R19_UNCHANGED.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(path));rows=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH'or o.get('high_detail_source'):continue
  if o.get('group')not in ['Launcher','M240 mount','R19 Gun mount','Hull','Wheels']and 'hatch'not in o.name.lower():continue
  o.data.calc_loop_triangles();rows.append({'name':o.name,'group':o.get('group'),'triangles':len(o.data.loop_triangles),'signature':hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(v.uv)for v in a.data]for a in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest(),'bounds':list(o.dimensions),'material':[m.name for m in o.data.materials]})
 data[label]=rows
(O/'PRE_REBUILD_AUDIT.json').write_text(json.dumps(data,indent=2))
for label,rows in data.items():print(label,[(o['name'],o['triangles'])for o in rows if o['group']=='Launcher'])
