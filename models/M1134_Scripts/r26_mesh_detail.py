import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair'
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R25_Final/Verification/LOD0_FBX_Reimport.blend'))
d={}
for name in ['Upper shoulder armor.007','Continuous angular welded hull','Rear tube collar','TOW dark inner sleeve','ETS pitched twin enclosure','Receiver supported cradle','M240B shaped lower receiver']:
 o=bpy.data.objects[name];d[name]={'verts':[list(o.matrix_world@v.co)for v in o.data.vertices],'faces':[{'v':list(p.vertices),'n':list(p.normal),'uv':[list(o.data.uv_layers.active.data[i].uv)for i in p.loop_indices]}for p in o.data.polygons]}
(O/'Work/MESH_DETAIL.json').write_text(json.dumps(d,indent=2))
print('DETAIL',[(n,len(x['verts']),len(x['faces']))for n,x in d.items()])
