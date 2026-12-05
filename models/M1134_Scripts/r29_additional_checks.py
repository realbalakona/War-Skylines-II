"""Compare the actual R28 and fresh R29 sources, plus delivered shading bindings."""
import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;R=L.R
def snapshot():
 return {o.name:{'origin':list(o.location),'bounds':[[min((o.matrix_world@v.co)[a]for v in o.data.vertices),max((o.matrix_world@v.co)[a]for v in o.data.vertices)]for a in range(3)],'triangles':L.tri(o)}for o in L.runtime()}
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R28_Visual_Correction/M1134_R28_EDITABLE.blend'));old=snapshot()
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));new=snapshot();wheel={};preserved={}
for name,before in old.items():
 if name.startswith('Wheel_'):
  after=new[name];error=max(abs(a-b)for a,b in zip(before['origin'],after['origin']));assert error<1e-6
  wheel[name]={'before':before,'after':after,'origin_error_m':error,'bound_deltas_m':[[b-a for a,b in zip(x,y)]for x,y in zip(before['bounds'],after['bounds'])]}
 # Proportions and repaired major meshes have not been rebuilt during R29.
 if name in ['Continuous angular welded hull','Documented open hatch lid','M240B contoured fixed stock','M240B shaped lower receiver','ETS pitched twin enclosure']:
  after=new[name];assert before['triangles']==after['triangles'];assert max(abs(a-b)for x,y in zip(before['bounds'],after['bounds'])for a,b in zip(x,y))<1e-6;preserved[name]=True
materials=[]
for m in {m for o in L.runtime()for m in o.data.materials if m}:
 nt=m.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');normal=p.inputs['Normal'].links[0].from_node;assert normal.type=='NORMAL_MAP'and normal.space=='TANGENT';im=normal.inputs['Color'].links[0].from_node.image;assert im.colorspace_settings.name=='Non-Color';assert normal.inputs['Strength'].default_value==1
 assert p.inputs['Emission Strength'].default_value==0;assert p.inputs['Transmission Weight'].default_value==0
 bc=p.inputs['Base Color'].links[0].from_node.image;assert bc.colorspace_settings.name=='sRGB';bindings=[]
 for node in nt.nodes:
  if node.type=='TEX_IMAGE'and node.image:
   f=Path(bpy.path.abspath(node.image.filepath));assert f.is_file();bindings.append({'image':node.image.name,'file':str(f),'color_space':node.image.colorspace_settings.name,'loaded_size':list(node.image.size)})
 materials.append({'material':m.name,'normal_space':normal.space,'normal_image':im.name,'strength':1,'UV':normal.uv_map or 'active mesh UV','emission':0,'transmission':0,'bindings':bindings})
registry=json.loads((O/'PRESERVATION_REGISTRY.json').read_text());restored={name:new[name]for name in registry};assert all(x['triangles']>0 for x in restored.values())
(O/'INDEPENDENT_SOURCE_COMPARISON.json').write_text(json.dumps({'old_nonempty_components':len(old),'final_nonempty_components':len(new),'old_nonempty_missing':sorted(set(old)-set(new)),'protected_major_mesh_bounds_preserved':preserved,'wheel_origins':wheel,'restored_components':restored,'delivered_material_pipeline':materials},indent=2))
assert not set(old)-set(new)
print('R29_SOURCE_ORIGINS_PRESERVATION_AND_MATERIAL_PIPELINE_PASSED',flush=True)
