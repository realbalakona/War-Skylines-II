import bpy,math,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';p=O/'M1134_R27_EDITABLE.blend';bpy.ops.wm.open_mainfile(filepath=str(p));done=[]
for o in bpy.context.scene.objects:
 if o.type=='MESH'and o.get('LOD')==2 and o.name.startswith('Wheel_')and not o.get('high_detail_source')and not o.get('LOD2_ground_phase_corrected'):
  bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o;o.rotation_euler.rotate_axis('X',math.pi/6);bpy.ops.object.transform_apply(location=False,rotation=True,scale=False);o['LOD2_ground_phase_corrected']=True;done.append(o.name)
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'))or o.get('LOD',0)!=0;o.hide_set(o.hide_render)
bpy.ops.wm.save_as_mainfile(filepath=str(p));(O/'LOD2_WHEEL_PHASE.json').write_text(json.dumps({'changed':done,'rotation_degrees':30,'reason':'six-sided tire polygon needs a downward vertex for ground contact; rigid wheel roll only, no center/scale/radius changes; UV and normal bake rotate with rigid wheel'},indent=2))
