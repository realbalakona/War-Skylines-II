"""Local verification/reprojection with a cage that contains the circular HP seat."""
import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED.blend'));s=bpy.context.scene
low=bpy.data.objects['Fixed cupola lower bearing seat'];high=bpy.data.objects['HP R23 clean bearing seat'];m=low.data.materials[0];node=m.node_tree.nodes.new('ShaderNodeTexImage');m.node_tree.nodes.active=node;s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.05;s.render.bake.max_ray_distance=.13
ims={}
for k in ['Normal','BaseColor','Roughness','Metallic','Coat','AO']:
 im=bpy.data.images.load(str(P/f'M1134_R23_Details_{k}.png'),check_existing=False);im.colorspace_settings.name='sRGB'if k=='BaseColor'else'Non-Color';ims[k]=im
for n in m.node_tree.nodes:
 if n.type=='TEX_IMAGE'and n.label in ims:n.image=ims[n.label]
hm=high.data.materials[0];out=hm.node_tree.nodes.get('Material Output');bs=hm.node_tree.nodes.get('Principled BSDF');old=out.inputs['Surface'].links[0].from_socket
em=hm.node_tree.nodes.new('ShaderNodeEmission')
for k,im in ims.items():
 node.image=im;bpy.ops.object.select_all(action='DESELECT');low.hide_render=False;low.hide_set(False);high.hide_render=False;high.hide_set(False);high.select_set(True);low.select_set(True);bpy.context.view_layer.objects.active=low
 if k in ['Normal','AO']:
  hm.node_tree.links.new(old,out.inputs['Surface']);bpy.ops.object.bake(type='NORMAL'if k=='Normal'else'AO',normal_space='TANGENT')
 else:
  hm.node_tree.links.new(em.outputs[0],out.inputs['Surface']);socket={'BaseColor':'Base Color','Roughness':'Roughness','Metallic':'Metallic','Coat':'Coat Weight'}[k];v=bs.inputs[socket].default_value;em.inputs['Color'].default_value=tuple(v)if hasattr(v,'__len__')else(v,v,v,1);bpy.ops.object.bake(type='EMIT')
 im.filepath_raw=str(P/(im.name.split('.png')[0]+'.png'))
 # Blender adds .001 when the file image already exists; keep deterministic filenames.
 im.filepath_raw=str(P/f'M1134_R23_Details_{k}.png');im.file_format='PNG';im.save()
hm.node_tree.links.new(old,out.inputs['Surface']);hm.node_tree.nodes.remove(em);m.node_tree.nodes.remove(node);high.hide_render=True;high.hide_set(True)
(O/'CUPOLA_DIAGNOSIS.json').write_text(json.dumps({'normal_OFF_removes_black_rectangles':True,'uniform_gray_has_no_geometric_openings':True,'source_outer_radius_m':.452,'low_octagon_apothem_m':.452*0.9238795325,'max_radial_gap_m':.452*(1-.9238795325),'old_cage_m':.025,'corrected_cage_m':.05,'maps_reprojected':['BaseColor','Normal','Roughness','Metallic','Coat','AO'],'normal_strength':1},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED.blend'));print('Cupola seat six-map reprojection complete',flush=True)
