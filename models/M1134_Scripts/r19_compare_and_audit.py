import bpy,ast,json,hashlib,math
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';out=O/'Renders'
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'render_helpers','exec'))
def signature():
 return {o.name:hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in l.data]for l in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest()for o in bpy.context.scene.objects if o.type=='MESH'and o.get('group')in ['Hull','Wheels']}
bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/M1134_R18_EDITABLE_UNCHANGED.blend'));before=signature();studio();s.cycles.samples=40;s.render.resolution_y=1050
for m in bpy.data.materials:
 if m.use_nodes:
  bs=m.node_tree.nodes.get('Principled BSDF')
  if bs:bs.inputs['Emission Strength'].default_value=0
render('Before_Lamp',(-1.15,2.70,1.87),(-3,7,2),1.18)
render('Before_Gun',(.93,.57,2.61),(-6,1,.7),1.65)
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));after=signature();assert before==after
(O/'PROTECTED_GEOMETRY.json').write_text(json.dumps({'editable_Hull_Wheels_vertices_faces_UVs_transforms_exact_match':True,'objects':before,'backup_sha256':hashlib.sha256((O/'Backup/M1134_R18_EDITABLE_UNCHANGED.blend').read_bytes()).hexdigest()},indent=2))
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));studio();s.cycles.samples=48;s.render.resolution_y=1050
render('After_Lamp',(-1.15,2.70,1.87),(-3,7,2),1.18)
render('After_Gun',(.93,.57,2.61),(-6,1,.7),1.65)
render('After_Full',(0,0,1.65),(8,11,5),8.8)
render('After_Game_Distance',(0,0,1.65),(10,14,14),29)
# Opposite side and softer front fill reveal attachments rather than relying on a single view.
render('After_Gun_Opposite',(.93,.57,2.61),(6,1,.7),1.65)
# Inspection with a wire overlay, AO textures and all normal textures removed by material override.
m=bpy.data.materials.new('Wire geometry inspection AO disabled');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;bs=n.get('Principled BSDF');w=n.new('ShaderNodeWireframe');w.use_pixel_size=True;w.inputs['Size'].default_value=.65;mix=n.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.30,.32,.31,1);mix.inputs[2].default_value=(.02,.025,.025,1);l.new(w.outputs[0],mix.inputs[0]);l.new(mix.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.85;s.view_layers[0].material_override=m
render('Wire_Lamp',(-1.15,2.70,1.87),(-3,7,2),1.18)
render('Wire_Full',(0,0,1.65),(8,11,5),8.8)
s.view_layers[0].material_override=None
# Verify normal sockets and real texture data after actual FBX reimport, not only file existence.
materials={slot.material.name:slot.material for o in s.objects if o.type=='MESH'for slot in o.material_slots if slot.material};checks=[]
for name,m in materials.items():
 bs=m.node_tree.nodes.get('Principled BSDF');nm=bs.inputs['Normal'].links[0].from_node;assert nm.type=='NORMAL_MAP'and nm.space=='TANGENT';im=nm.inputs['Color'].links[0].from_node.image;assert im.colorspace_settings.name=='Non-Color';checks.append({'material':name,'normal_image':im.filepath,'tangent_space':True,'strength':nm.inputs['Strength'].default_value,'sample_RGBA':list(im.pixels[:4])})
(O/'FBX_TEXTURE_DATA_CHECK.json').write_text(json.dumps(checks,indent=2));print('Protected geometry exact; material normals checked after FBX reimport',flush=True)
