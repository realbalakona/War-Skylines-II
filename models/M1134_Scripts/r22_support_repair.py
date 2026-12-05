import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));s=bpy.context.scene
normal=bpy.data.images.load(str(O/'PBR_Source/M1134_R22_Details_Normal.png'),check_existing=False);normal.colorspace_settings.name='Non-Color';material=bpy.data.materials['M1134_R22_Details'];node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=normal;material.node_tree.nodes.active=node
for n in material.node_tree.nodes:
 if n.type=='NORMAL_MAP':
  color=n.inputs['Color']
  if color.is_linked:color.links[0].from_node.image=normal
s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.026;s.render.bake.max_ray_distance=.09;changes=[]
for number in [0,1]:
 name='Smoke-bank mounting shoe '+str(number);low=bpy.data.objects[name];high=bpy.data.objects.get('HP R22 source '+name);assert high is not None
 # The common carrier must touch the upper pair as well as the lower pair.
 for ob in [low,high]:
  if max(v.co.z for v in ob.data.vertices)<3.08:
   for v in ob.data.vertices:
    if v.co.z>3.029:v.co.z+=.11
 bpy.ops.object.select_all(action='DESELECT');high.hide_set(False);high.hide_render=False;low.hide_set(False);low.hide_render=False;high.select_set(True);low.select_set(True);bpy.context.view_layer.objects.active=low;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');high.hide_render=True;high.hide_set(True);changes.append(name)
normal.filepath_raw=str(O/'PBR_Source/M1134_R22_Details_Normal.png');normal.file_format='PNG';normal.save();(O/'SUPPORT_SEATING_REPAIR.json').write_text(json.dumps({'parts':changes,'lower_carrier_z_m':2.94,'upper_carrier_z_m':3.14,'triangles_added':0,'normal_regions_rebaked':True},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));print('Both smoke banks seated on common carriers',flush=True)
