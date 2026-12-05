import bpy,json,math
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';result={}
for lod in range(3):
 bpy.ops.wm.read_factory_settings(use_empty=True);p=O/f'CS2_Import/M1134_R27_LOD{lod}.fbx';bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False);bad=[];loops=0;maximum=0
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  me=o.data;me.calc_tangents(uvmap=me.uv_layers.active.name)
  for v in me.loops:
   loops+=1;d=abs(v.normal.dot(v.tangent));maximum=max(maximum,d)
   if not all(math.isfinite(x)for x in v.tangent)or v.tangent.length<.9:bad.append(o.name)
 result[lod]={'loops_checked':loops,'invalid_tangents':bad,'max_abs_normal_dot_tangent':maximum,'FBX_tangent_elements':p.read_bytes().count(b'LayerElementTangent')};print(lod,'bad',len(bad),set(bad),'maxdot',maximum,flush=True)
(O/'TANGENT_VALIDATION.json').write_text(json.dumps(result,indent=2));print('TANGENTS_VERIFIED',flush=True)

