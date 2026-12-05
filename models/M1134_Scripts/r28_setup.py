import bpy,ast,json,hashlib,shutil,math
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R28_Visual_Correction';A=R/'M1134_R27_Photo_Correction'
for folder in ['Work','Renders','References','PBR_Source','CS2_Import','Verification','Comparisons']:(O/folder).mkdir(parents=True,exist_ok=True)
source=A/'M1134_R27_EDITABLE.blend';h=hashlib.sha256(source.read_bytes()).hexdigest();assert h=='01fb04b132cdeabde30a842446f5dc5e70742190c56615bd5a500e5e06fabf2d',h
if not (O/'Work/R27_READONLY.blend').exists():shutil.copy2(source,O/'Work/R27_READONLY.blend')
shutil.copy2(A/'Work/HIGH_DETAIL_SOURCES.json',O/'Work/SOURCE_PAIRS.json');(O/'SOURCE_HASHES.json').write_text(json.dumps({str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,R/'M1134_R26_Defect_Repair/M1134_R26_EDITABLE.blend']},indent=2));bpy.ops.wm.open_mainfile(filepath=str(source));s=bpy.context.scene
for o in list(s.objects):
 if o.type in ['LIGHT','CAMERA']or(o.type=='MESH'and not o.get('high_detail_source')and(o.get('LOD',0)!=0 or not len(o.data.polygons))):bpy.data.objects.remove(o,do_unlink=True)
parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
for o in parts:o.hide_set(False);o.hide_render=False;o['R28_EXPORT']=True
fixes=[]
for o in s.objects:
 if o.name.startswith('HP R27 recessed mirror pane Mirror housing'):
  before=[list(o.matrix_world.to_3x3()@p.normal)for p in o.data.polygons]
  for p in o.data.polygons:
   if (o.matrix_world.to_3x3()@p.normal).y>0:p.flip()
  o.data.update();fixes.append({'name':o.name,'before':before,'after':[list(o.matrix_world.to_3x3()@p.normal)for p in o.data.polygons]})
(O/'P0_MIRROR_SOURCE_CORRECTION.json').write_text(json.dumps(fixes,indent=2));s.unit_settings.scale_length=1;bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_START.blend'));print('R28_CANONICAL_SNAPSHOT',h,flush=True)
