import bpy,ast,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';out=O/'Renders'
for file,names in [('r24_checks.py',['tree']),('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_HIGH_READY.blend'));parts=[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')];alltree,owners=tree(parts);result={}
for o in parts:
 if not o.name.startswith('R27 smoke bank')or'tube'not in o.name:continue
 c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);hits=[]
 for i,j in [(0,0),(-1,0),(1,0),(0,-1),(0,1)]:
  origin=c+a*.237+u*(i*.018)+v*(j*.018);hit,no,idx,dist=alltree.ray_cast(origin,-a,.245);hits.append([owners[idx][0],round(dist,5)]if hit else['OPEN',None])
 result[o.name]=hits
(O/'Work/PREBAKE_BORE_DIAGNOSIS.json').write_text(json.dumps(result,indent=2));print(result,flush=True)
import sys
if '--check-only'in sys.argv:raise SystemExit(0)
studio();s.render.engine='CYCLES';s.cycles.samples=8;s.render.resolution_x=1250;s.render.resolution_y=1000
for name,t,off,z in [('Smoke',(1,-.6,3),(6,5,2),1.7),('SmokeRear',(1,-.7,3),(5,-6,2),1.7),('Full',(0,0,1.7),(8,11,6),8.5)]:render('Geometry_QA_'+name,t,off,z)

