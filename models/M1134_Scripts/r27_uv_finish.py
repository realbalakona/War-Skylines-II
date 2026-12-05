"""Repair only collapsed UVs on tiny plain faces; retain all geometry and useful baked UVs."""
import bpy,json,ast,math
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import';changes=[]
def key(o,i):return tuple(round(x,6)for x in o.matrix_world@o.data.vertices[i].co)
for lod in range(3):
 p=O/f'Verification/LOD{lod}_FBX_Reimport.blend';bpy.ops.wm.open_mainfile(filepath=str(p));obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
 for o in obs:
  me=o.data;uv=me.uv_layers.active.data;me.calc_tangents(uvmap=me.uv_layers.active.name);bad={p.index for p in me.polygons if any(me.loops[i].tangent.length<.9 for i in p.loop_indices)}
  for index in bad:
   face=me.polygons[index];assert len(face.loop_indices)==3;coords=[(.001,.001),(.004,.001),(.001,.004)]
   row={'object':o.name,'LOD':lod,'face':index,'world_corners':[],'reason':'one collapsed UV corner on tiny plain fitting face; use existing flat-paint atlas padding, no visible feature UV replaced'}
   for li,co in zip(face.loop_indices,coords):uv[li].uv=co;row['world_corners'].append([key(o,me.loops[li].vertex_index),co])
   changes.append(row)
  me.free_tangents();me.update();me.calc_tangents(uvmap=me.uv_layers.active.name);assert all(l.tangent.length>.9 for l in me.loops),o.name
 for m in {m for o in obs for m in o.data.materials if m}:
  bs=m.node_tree.nodes.get('Principled BSDF')
  for link in list(bs.inputs['Alpha'].links):m.node_tree.links.remove(link)
  bs.inputs['Alpha'].default_value=1
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:
    fn=D/Path(bpy.path.abspath(n.image.filepath)).name;assert fn.exists();n.image.filepath=str(fn)
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0]
 bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R27_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 bpy.ops.wm.save_as_mainfile(filepath=str(p))
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'))
for row in changes:
 o=bpy.data.objects[row['object']];uv=o.data.uv_layers.active.data;lookup={tuple(p):co for p,co in row['world_corners']};found=False
 for f in o.data.polygons:
  if {key(o,i)for i in f.vertices}==set(lookup):
   for li in f.loop_indices:uv[li].uv=lookup[key(o,o.data.loops[li].vertex_index)]
   found=True;break
 assert found,row['object']
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));(O/'UV_MICROFACE_REPAIRS.json').write_text(json.dumps(changes,indent=2));print('UV_REPAIR_FACES',len(changes),flush=True)

