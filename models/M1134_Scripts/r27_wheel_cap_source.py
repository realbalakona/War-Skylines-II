import bpy,bmesh
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';p=O/'Work/R27_BAKED.blend';bpy.ops.wm.open_mainfile(filepath=str(p))
for o in bpy.context.scene.objects:
 if not o.name.startswith('HP R27 round Wheel_')or not o.name.endswith('_Rim'):continue
 if o.get('R27_hubcap_closed'):continue
 bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();face=bm.faces.new([bm.verts[i]for i in range(len(bm.verts)-96,len(bm.verts))]);face.normal_update();axis=Vector(o['lathe_axis'])
 if (o.matrix_world.to_3x3()@face.normal).dot(axis)<0:face.normal_flip()
 face.smooth=False;bm.to_mesh(o.data);bm.free();o.data.update();o['R27_hubcap_closed']=True
bpy.ops.wm.save_as_mainfile(filepath=str(p))
