"""Seat the nonfunctional dark interior proxy behind the insert, not above its silhouette."""
import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED.blend'));o=bpy.data.objects['R24 guide rear recess'];target_z=1.802+.180-.040;current=sum(v.co.z for v in o.data.vertices)/len(o.data.vertices);delta=target_z-current
for v in o.data.vertices:v.co.z+=delta
a=json.loads((O/'BUILD_VALIDATION.json').read_text())
for name in a['high_sources'][o.name]:
 h=bpy.data.objects[name]
 for v in h.data.vertices:v.co.z+=delta
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED.blend'));print('Rear recess seated inside guide; rigid translation, no rebake required',delta,flush=True)
