import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_ALL_LODS_EDITABLE.blend'));s={}
for o in bpy.context.scene.objects:
 if o.type=='MESH'and (o.get('LOD')==1 or o.name=='M1134_R20_Inherited_LOD1'):
  o.data.calc_loop_triangles();s[o.name]=len(o.data.loop_triangles)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(O/'CS2_Import/M1134_R20_LOD1.fbx'),use_image_search=False);d={}
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.data.calc_loop_triangles();d[o.name]=len(o.data.loop_triangles)
print('DIFF',[(n,t,d.get(n))for n,t in s.items()if d.get(n)!=t]);print('ADDITIONAL',[(n,t)for n,t in d.items()if n not in s])
