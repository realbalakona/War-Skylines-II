import bpy
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));s=bpy.context.scene;m=bpy.data.materials['M1134_R20_Details'];bs=m.node_tree.nodes.get('Principled BSDF');im=next(n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.label=='Normal');links=[(l.from_socket,l.to_socket)for l in bs.inputs['Normal'].links]
for l in list(bs.inputs['Normal'].links):m.node_tree.links.remove(l)
dest=m.node_tree.nodes.new('ShaderNodeTexImage');dest.image=im;m.node_tree.nodes.active=dest;s.render.engine='CYCLES';s.cycles.samples=4;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.cage_extrusion=.012;s.render.bake.max_ray_distance=.03
low=bpy.data.objects['Rotating substantial cupola upper rim'];high=[o for o in s.objects if o.name=='HP '+low.name or o.name.startswith('HP rim bolt')];bpy.ops.object.select_all(action='DESELECT');target=low.copy();target.data=low.data.copy();s.collection.objects.link(target);target.hide_set(False);target.select_set(True)
for o in high:o.hide_set(False);o.hide_render=False;o.select_set(True)
bpy.context.view_layer.objects.active=target;m.node_tree.nodes.active=dest;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');bpy.data.objects.remove(target,do_unlink=True)
for o in high:o.hide_set(True);o.hide_render=True
for a,b in links:m.node_tree.links.new(a,b)
m.node_tree.nodes.remove(dest);im.update();im.filepath_raw=str(O/'PBR_Source/M1134_R20_Details_Normal.png');im.file_format='PNG';im.save();raw=Path(im.filepath_raw).read_bytes();im.pack(data=raw,data_len=len(raw));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));print('Rim hardware rebaked with cage above complete 4 mm source relief',flush=True)
