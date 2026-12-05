import bpy,ast,json,shutil
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';O.mkdir(exist_ok=True)
for f in ['Backup','Work','Renders','CS2_Import','PBR_Source','Verification','References']:(O/f).mkdir(exist_ok=True)
src=R/'M1134_R24_Tube_Guide_Repair/M1134_R24_EDITABLE.blend';backup=O/'Backup/R24_UNCHANGED.blend'
if not backup.exists():shutil.copy2(src,backup)
bpy.ops.wm.open_mainfile(filepath=str(backup));s=bpy.context.scene
for o in list(s.objects):
 if o.type=='MESH'and o.get('high_detail_source'):bpy.data.objects.remove(o,do_unlink=True)
inventory={}
for o in s.objects:
 if o.type=='MESH'and any(k in o.name.lower()for k in ['hood','exhaust','shoulder','tube','guide','rope','carrier']):
  inventory[o.name]={'vertices':[list(o.matrix_world@v.co)for v in o.data.vertices],'faces':[list(f.vertices)for f in o.data.polygons],'materials':[m.name for m in o.data.materials]}
(O/'MESH_AUDIT.json').write_text(json.dumps(inventory,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BASE.blend'))
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
out=O/'Renders';studio();s.cycles.samples=16;s.render.resolution_x=1100;s.render.resolution_y=800
for n,t,off,z in [('Shoulder',(-1.3,1.0,1.95),(-5,4,3),2.2),('Shoulder_Rear',(-1.3,.8,1.95),(-5,-3,3),2.2),('Launcher',(0,-1.25,3.02),(4,6,2),2.8),('Launcher_Rear',(0,-1.25,3.02),(-4,-6,2),2.8)]:render('Before_'+n,t,off,z)
