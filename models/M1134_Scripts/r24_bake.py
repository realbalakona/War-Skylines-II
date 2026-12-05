import bpy,ast,json
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));s=bpy.context.scene;audit=json.loads((O/'BUILD_VALIDATION.json').read_text());affected=[bpy.data.objects[n]for n in audit['affected']];high_for={k:[bpy.data.objects[n]for n in v]for k,v in audit['high_sources'].items()};size=1024;temp=[]
for o in affected:
 bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o
 for layer in list(o.data.uv_layers):o.data.uv_layers.remove(layer)
 o.data.uv_layers.new(name='UV0_CS2');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.05,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
for o in affected:o.select_set(True)
bpy.context.view_layer.objects.active=affected[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=.012);bpy.ops.object.mode_set(mode='OBJECT')
for o in s.objects:
 if o.type=='MESH':o.hide_render=True
copies=[];high=[]
for index,o in enumerate(affected):
 off=Vector((index%8*5,index//8*5,10));low=o.copy();low.data=o.data.copy();s.collection.objects.link(low);low.matrix_world=Matrix.Translation(off)@o.matrix_world;low.hide_set(False);low.hide_render=False;copies.append(low);temp.append(low)
 for src in high_for[o.name]:
  h=src.copy();h.data=src.data.copy();s.collection.objects.link(h);h.matrix_world=Matrix.Translation(off)@src.matrix_world;h.hide_set(False);h.hide_render=False;high.append(h);temp.append(h)
bpy.ops.object.select_all(action='DESELECT')
for o in copies:o.select_set(True)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;temp=high+[target];target.data.materials.clear();targetmat=bpy.data.materials.new('R24 bake receiver');targetmat.use_nodes=True;target.data.materials.append(targetmat)
s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.cage_extrusion=.025;s.render.bake.max_ray_distance=.08
t=ast.parse((R/'Scripts/r22_bake.py').read_text());nodes=t.body;start=next(i for i,n in enumerate(nodes)if isinstance(n,ast.FunctionDef)and n.name=='image');end=next(i for i,n in enumerate(nodes[start:],start)if isinstance(n,ast.For)and ast.unparse(n.target)=='ob'and ast.unparse(n.iter)=='list(temp)');code=ast.unparse(ast.Module(body=nodes[start:end],type_ignores=[])).replace('M1134_R22_Details','M1134_R24_Details');exec(compile(code,'R24 local map bake','exec'),globals())
for ob in list(temp):
 if ob.name in bpy.data.objects:bpy.data.objects.remove(ob,do_unlink=True)
m=bpy.data.materials.new('M1134_R24_Details');m.use_nodes=True;m.use_backface_culling=False;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0
for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 n=nt.nodes.new('ShaderNodeTexImage');n.image=ims[key];n.label=key
 if key=='Normal':normal=nt.nodes.new('ShaderNodeNormalMap');normal.uv_map='UV0_CS2';nt.links.new(n.outputs[0],normal.inputs['Color']);nt.links.new(normal.outputs[0],bs.inputs[socket])
 else:nt.links.new(n.outputs[0],bs.inputs[socket])
for o in affected:o.data.materials.clear();o.data.materials.append(m)
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
(O/'BAKE_VALIDATION.json').write_text(json.dumps({'affected_parts':len(affected),'atlas':[1024,1024],'padding_px':12,'maps':list(ims),'normal_space':'Tangent +Y','normal_strength':1,'AO_separate':True,'method':'local exploded selected-to-active; original protected maps unmodified'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED.blend'));print('R24 local bake complete',flush=True)
