import bpy,ast,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
def tree(objects):
 vs=[];fs=[]
 for o in objects:
  start=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(start+i for i in f.vertices)for f in o.data.polygons)
 return BVHTree.FromPolygons(vs,fs)
t=tree(parts);bores=[]
for x in [.06,-.40]:
 hits=0
 for i in [-1,0,1]:
  for j in [-1,0,1]:hits+=t.ray_cast(Vector((x+i*.04,-.31,3.015+j*.04)),Vector((0,-1,0)),1.94)[0]is not None
 bores.append({'center_x_m':x,'through_rays':9,'obstructed':hits})
assert all(b['obstructed']==0 for b in bores),bores
contacts={}
for o in parts:
 if any(k in o.name.lower()for k in ['mirror bracket','guard welded','shackle transverse','rack full depth','loader hinge','mount cheek','carrier']):
  other=tree([p for p in parts if p!=o]);contacts[o.name]=min(other.find_nearest(o.matrix_world@v.co)[3]for v in o.data.vertices)
(O/'ATTACHMENT_AUDIT.json').write_text(json.dumps({'launcher_open_through_rays':bores,'minimum_vertex_to_other_surface_m':contacts,'note':'Proximity samples plus visual inspections; not a mechanical certification. Intentional mounting overlaps retained.'},indent=2))
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 a=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in a.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
studio();s.cycles.samples=16;s.render.resolution_x=1200;s.render.resolution_y=850
for name,target,offset,field in [('Mirror',(-1.48,1.55,2),(-5,4,2),.85),('Guard',(1.05,2.70,1.72),(4,6,2.5),1.2),('Pin',(.74,3.38,1.035),(3,6,2.5),1.10),('Retainers',(-1.45,-1.95,1.85),(-6,3,2),2.85),('Hinge',(.03,-3.04,2.20),(3,-7,4),1.2),('Gun_Mount',(.58,.28,2.5),(4,5,2.5),1.4)]:render('Attachment_'+name,target,offset,field)
print('Attachments inspected, both launcher bores open',bores,flush=True)
