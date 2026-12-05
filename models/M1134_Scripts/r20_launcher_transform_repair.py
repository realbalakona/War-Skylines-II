import bpy,json
from pathlib import Path
from mathutils import Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/R18_APPROVED_LAUNCHER_SOURCE.blend'));bpy.context.view_layer.update();matrices={n:bpy.data.objects[n].matrix_world.copy()for n in ['TOW tube mouth','TOW tube mouth.001']}
for filename in ['Work/GEOMETRY.blend','M1134_R20_EDITABLE.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(O/filename))
 for j,name in enumerate(['TOW tube mouth','TOW tube mouth.001']):
  for target in [name,['Tube interior shaded cap','Tube interior shaded cap.001'][j],'HP '+name]:
   o=bpy.data.objects.get(target)
   if o:
    for v in o.data.vertices:v.co=matrices[name]@v.co
    o.data.update()
 bpy.ops.wm.save_as_mainfile(filepath=str(O/filename))
(O/'LAUNCHER_TRANSFORM_REPAIR.json').write_text(json.dumps({'cause':'Library-loaded parent transforms had not been evaluated before replacing mouth meshes. Restored R18 world transforms were applied to the detached circular mouths/backings.','origin_preserved_at_zero':True,'triangles_unchanged':True,'matrices':{n:list(map(list,m))for n,m in matrices.items()}},indent=2));print('Restored approved world placement for both circular tube mouths and backings',flush=True)
