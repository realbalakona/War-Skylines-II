import bpy,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction'
for path in [O/'Work/R27_HIGH_READY.blend',O/'Work/R27_BAKED.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(path));boardnames={o.name for o in bpy.context.scene.objects if o.get('group')=='R27 tool carrier'and not o.get('high_detail_source')and'seated tab'not in o.name}
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  if (o.name in boardnames or o.get('R27_target')in boardnames)and not o.get('R27_board_final_seated'):
   for v in o.data.vertices:
    p=o.matrix_world@v.co;p.x-=.087-.3015873*(p.z-1.4);v.co=o.matrix_world.inverted()@p
   o.data.update();o['R27_board_final_seated']=True
  if 'tool carrier seated tab'in o.name or'tool carrier seated tab'in o.get('R27_target',''):
   for v in o.data.vertices:v.co.x=-1.345 if v.co.x<-.27 else v.co.x
   # Both endpoints are rebuilt against the exterior side plate, not hidden hull.
   ys=[v.co.y for v in o.data.vertices];z=o.data.vertices[0].co.z;vs=[(-1.322,min(ys),z),(-1.345,min(ys),z),(-1.345,max(ys),z),(-1.322,max(ys),z)]
   for v,p in zip(o.data.vertices,vs):v.co=p
   o.data.update()
 bpy.ops.wm.save_as_mainfile(filepath=str(path))
(O/'Work/TOOL_BOARD_SEATING.json').write_text(json.dumps({'fault':'tool carrier buried by the retained vertical Wheel clearance side plate; main hull-only fit was insufficient','correction':'restore vertical board back X=-1.345, front=-1.357 against actual exterior plate X=-1.321; two tabs seat on that plate','clearance_m':.024,'reference':'PP033/041/042'},indent=2))
