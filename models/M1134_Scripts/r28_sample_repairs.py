import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_READY_FOR_BAKE.blend'));fixed={}
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 if o.name.startswith('HP R28 tread block')and not o.get('R28_winding_fixed'):
  for p in o.data.polygons:p.flip()
  o.data.update();o['R28_winding_fixed']=True
 if (o.name.startswith('Wheel_')and o.name.endswith('Rim'))or(o.name.startswith('HP R28 round Wheel_')and o.name.endswith('Rim')):
  ishigh=bool(o.get('high_detail_source'));profiles=[(d,r,128)for d,r in[(.178,.29),(.18,.275),(.16,.255),(.145,.245),(.06,.17),(.06,.125),(.13,.105),(.13,.08)]]if ishigh else[(.178,.29,24),(.178,.275,24),(.15,.255,12),(.055,.145,8),(.125,.085,8)];c=Vector(((-1 if'Wheel_L'in o.name else 1)*1.2,2.05,.55))if ishigh else o.location.copy();axis=Vector((-1,0,0))if'Wheel_L'in o.name else Vector((1,0,0));rings=[]
  for i,(d,r,n)in enumerate(profiles):rings.extend([i]*n)
  normals=[]
  for face in o.data.polygons:
   indices=[rings[i]for i in face.vertices];course=min(indices)
   for li in face.loop_indices:
    world=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co;radial=world-c-axis*(world-c).dot(axis);radial.normalize()
    if course==len(profiles)-1:normal=axis
    else:
     dd=profiles[course+1][0]-profiles[course][0];dr=profiles[course+1][1]-profiles[course][1];normal=(axis*(-dr)+radial*dd).normalized()
    normals.append(o.matrix_world.to_3x3().inverted()@normal)
  o.data.normals_split_custom_set(normals);fixed[o.name]=len(normals)
(O/'SAMPLE_DIAGNOSIS_REPAIRS.json').write_text(json.dumps({'tread':'source block top faces were inward; corrected winding','lens':'Generated coordinates changed after source join; freeze original normalized coordinates before combining','rim':'analytic circumferential smooth normals, hard manufactured profile-course boundaries','rim_loop_normals':fixed},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_READY_FOR_BAKE.blend'))
