import bpy,ast,json,math,numpy as np
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/FITTED.blend'));s=bpy.context.scene;audit=json.loads((O/'BUILD_AUDIT.json').read_text());webs=[o for o in s.objects if o.type=='MESH'and o.name.startswith('Rack perforated channel web')and not o.get('high_detail_source')];high=[];copies=[];material=bpy.data.materials['M1134_R23_Details']
for ob in s.objects:
 if ob.type=='MESH':ob.hide_render=True
for low in webs:
 h=bpy.data.objects[audit['source_names'][low.name][0]];targetx=sum(v.co.x for v in low.data.vertices)/len(low.data.vertices);oldx=sum(v.co.x for v in h.data.vertices)/len(h.data.vertices)
 for v in h.data.vertices:v.co.x+=targetx-oldx
 copy=low.copy();copy.data=low.data.copy();s.collection.objects.link(copy);copy.hide_set(False);copy.hide_render=False;copies.append(copy);h.hide_render=False;h.hide_set(False);high.append(h)
bpy.ops.object.select_all(action='DESELECT')
for c in copies:c.select_set(True)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;target.data.materials.clear();tmp=bpy.data.materials.new('R23 rack region bake target');tmp.use_nodes=True;target.data.materials.append(tmp)
s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.06;s.render.bake.max_ray_distance=.16;node=tmp.node_tree.nodes.new('ShaderNodeTexImage');tmp.node_tree.nodes.active=node
ims={}
for k in ['Normal','BaseColor','Roughness','Metallic','Coat','AO']:
 im=bpy.data.images.load(str(P/f'M1134_R23_Details_{k}.png'),check_existing=False);im.colorspace_settings.name='sRGB'if k=='BaseColor'else'Non-Color';ims[k]=im
saved=[]
for m in {mat for h in high for mat in h.data.materials if mat}:
 out=m.node_tree.nodes.get('Material Output');bs=m.node_tree.nodes.get('Principled BSDF');old=out.inputs['Surface'].links[0].from_socket;em=m.node_tree.nodes.new('ShaderNodeEmission');saved.append((m,out,bs,old,em))
for k,im in ims.items():
 node.image=im;bpy.ops.object.select_all(action='DESELECT')
 for h in high:h.select_set(True)
 target.select_set(True);bpy.context.view_layer.objects.active=target
 for m,out,bs,old,em in saved:
  if k in ['Normal','AO']:m.node_tree.links.new(old,out.inputs['Surface'])
  else:
   socket={'BaseColor':'Base Color','Roughness':'Roughness','Metallic':'Metallic','Coat':'Coat Weight'}[k]
   for link in list(em.inputs['Color'].links):m.node_tree.links.remove(link)
   if bs.inputs[socket].is_linked:m.node_tree.links.new(bs.inputs[socket].links[0].from_socket,em.inputs['Color'])
   else:
    val=bs.inputs[socket].default_value;em.inputs['Color'].default_value=tuple(val)if hasattr(val,'__len__')else(val,val,val,1)
   m.node_tree.links.new(em.outputs[0],out.inputs['Surface'])
 bpy.ops.object.bake(type=k.upper()if k in ['Normal','AO']else'EMIT',normal_space='TANGENT');im.filepath_raw=str(P/f'M1134_R23_Details_{k}.png');im.file_format='PNG';im.save()
for m,out,bs,old,em in saved:m.node_tree.links.new(old,out.inputs['Surface']);m.node_tree.nodes.remove(em)
bpy.data.objects.remove(target,do_unlink=True)
for n in material.node_tree.nodes:
 if n.type=='TEX_IMAGE'and n.label in ims:n.image=ims[n.label]
# Author the flat interior backing from known photographed paint/frame/vision boundaries.
# The exterior recess and window sidewalls remain geometry; this is shallow interior relief.
size=2048;t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'footprint','exec'))
data={}
for k,im in ims.items():arr=np.empty(size*size*4,np.float32);im.pixels.foreach_get(arr);data[k]=arr.reshape(size,size,4)
for j in range(8):
 o=bpy.data.objects['Interior vision cover '+str(j)];ang=j*math.tau/8;u=np.array([-math.sin(ang),math.cos(ang),0]);origin=np.array([.58,.28,2.27])
 def fill(y,x,p):
  local=p-origin;xx=local@u;zz=local[:,2];glass=(abs(xx)<.128)&(abs(zz)<.054);data['BaseColor'][y,x,:3]=(.37,.285,.155);data['BaseColor'][y[glass],x[glass],:3]=(.032,.043,.041);data['Roughness'][y,x,:3]=.65;data['Roughness'][y[glass],x[glass],:3]=.23;data['Metallic'][y,x,:3]=0;data['Coat'][y,x,:3]=0;data['Normal'][y,x,:3]=(.5,.5,1)
 footprint(o,fill)
# Close the cut end of the visible wire/cable (three evaluated triangles).
cable=bpy.data.objects['Visible supported cable'];old=cable.data;n=5;vs=[tuple(v.co)for v in old.vertices];fs=[tuple(f.vertices)for f in old.polygons]+[tuple(range(len(vs)-n,len(vs)))];me=bpy.data.meshes.new('Supported cable with solid cut end');me.from_pydata(vs,[],fs);me.materials.append(material);uv=me.uv_layers.new(name='UV0_CS2')
for i,l in enumerate(old.loops):uv.data[i].uv=old.uv_layers.active.data[i].uv
for i,loop in enumerate(me.polygons[-1].loop_indices):uv.data[loop].uv=(.998+.0007*math.cos(i*math.tau/n),.998+.0007*math.sin(i*math.tau/n))
cable.data=me
for k,arr in data.items():
 if k=='BaseColor':arr[-8:,-8:,:3]=(.072,.078,.069)
 elif k=='Normal':arr[-8:,-8:,:3]=(.5,.5,1)
 elif k=='Metallic':arr[-8:,-8:,:3]=.55
 elif k=='Roughness':arr[-8:,-8:,:3]=.51
 elif k=='Coat':arr[-8:,-8:,:3]=0
 ims[k].pixels.foreach_set(arr.ravel());ims[k].update();ims[k].save()
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
(O/'REGION_REPAIR.json').write_text(json.dumps({'rack_web_HP_sources_fitted_to_new_x_m':1.535,'rack_region_six_maps_rebaked':True,'cupola_interior_backing':'reference-derived paint/vision boundaries; exterior recess stays geometric','supported_cable_solid_end_triangles_added':3,'normal_strength':1},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/FITTED.blend'));print('R23 local rack/interior/cable repair complete',flush=True)
