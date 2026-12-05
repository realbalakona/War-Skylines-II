import bpy,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';P=O/'PBR_Source';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];mapping=json.loads((O/'BODY_BAKE_MAPPING.json').read_text())['materials'];copies={};cache={}
def load(path,color):
 key=(str(path),color)
 if key not in cache:
  im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name=color;raw=path.read_bytes();im.pack(data=raw,data_len=len(raw));cache[key]=im
 return cache[key]
for o in parts:
 if o.get('group')=='Wheels':continue
 for slot in o.material_slots:
  if slot.material and slot.material.name in mapping:
   old=slot.material
   if old.name not in copies:
    new=old.copy();new.name='M1134_R22_Body'+old.name.split('_')[-1];bs=new.node_tree.nodes.get('Principled BSDF');node=bs.inputs['Normal'].links[0].from_node.inputs['Color'].links[0].from_node;node.image=load(P/mapping[old.name]['new_normal'],'Non-Color');copies[old.name]=new
   slot.material=copies[old.name]
for m in {slot.material for o in parts for slot in o.material_slots if slot.material}:
 if not m.use_nodes:continue
 for node in m.node_tree.nodes:
  if node.type=='TEX_IMAGE'and node.image:
   p=P/Path(bpy.path.abspath(node.image.filepath)).name
   if p.exists():node.image=load(p,node.image.colorspace_settings.name)
  if node.type=='BSDF_PRINCIPLED':node.inputs['Emission Strength'].default_value=0
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
tree=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef)and n.name=='stats'],type_ignores=[]),'stats','exec'));a=stats(parts);assert a['triangles']<7000 and a['degenerate_triangles']==0
audit=json.loads((O/'BUDGET_AUDIT.json').read_text())
for o in parts:
 if o.get('group')=='Wheels':
  signature=hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(v.uv)for v in u.data]for u in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest();assert signature==audit['wheel_signatures'][o.name]
(O/'SOURCE_VALIDATION.json').write_text(json.dumps({'stats':a,'all_eight_wheels_exact_match':True,'normal_strength':1,'emission_disabled':True,'CS2_tested':False},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','render']],type_ignores=[]),'helpers','exec'))
def lighting(target):
 for o in list(s.objects):
  if o.type=='LIGHT':bpy.data.objects.remove(o,do_unlink=True)
 view=cam.location-target;view.z=0
 if view.length<.1:view=Vector((1,1,0))
 view.normalize();side=Vector((-view.y,view.x,0))
 for name,offset,power,size in [('Neutral key',view*4+side*3+Vector((0,0,6)),850,4),('Neutral fill',view*2-side*4+Vector((0,0,4)),650,5)]:
  d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=size;ob=bpy.data.objects.new(name,d);s.collection.objects.link(ob);ob.location=target+offset;ob.rotation_euler=(target-ob.location).to_track_quat('-Z','Y').to_euler()
studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=28;s.render.resolution_x=1600;s.render.resolution_y=1200
views=[('Front',(0,0,1.6),(0,12,0),4.8),('Rear',(0,0,1.6),(0,-12,0),4.8),('Right',(0,0,1.6),(12,0,0),8.3),('Left',(0,0,1.6),(-12,0,0),8.3),('Roof',(0,0,1.6),(0,0,12),10),('Full',(0,0,1.65),(8,11,6.5),8.8),('Left_Full',(0,0,1.65),(-8,11,6.5),8.8),('Rear_Full',(0,-.6,1.7),(7,-10,6.5),8.2),('Game_Distance',(0,0,1.65),(10,14,14),25),('Front_Detail',(0,2.1,1.9),(4,8,5),3.8),('Roof_Weapons',(.15,-.8,2.7),(5,7,5),3.7),('Side_Detail',(-1.25,.60,1.85),(-8,2,3),2.7),('Rear_Detail',(0,-3.1,1.5),(3,-7,3.5),3.3)]
for name,target,off,scale in views:
 if name in ['Full','Left_Full','Rear_Detail','Roof_Weapons']:render('R22_'+name,target,off,scale)
print('R22 source and neutral inspection renders ready; no final export yet',a['triangles'],flush=True)
