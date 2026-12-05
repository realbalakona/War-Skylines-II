import bpy,ast,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';out=O/'Renders';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R20_Rebuild/Verification/LOD0_FBX_Reimport.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'];lid=[o for o in parts if o.name=='Documented open hatch lid'];launcher=[o for o in parts if o.get('group')=='Launcher']
def bounds(o):
 p=[o.matrix_world@v.co for v in o.data.vertices];return {'min':[min(v[i]for v in p)for i in range(3)],'max':[max(v[i]for v in p)for i in range(3)]}
def bvh(objects):
 vs=[];fs=[]
 for o in objects:
  off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
 return BVHTree.FromPolygons(vs,fs)
def crosses(objects,target):
 hits=0
 for o in objects:
  for e in o.data.edges:
   a,b=[o.matrix_world@o.data.vertices[i].co for i in e.vertices];d=b-a
   if d.length>1e-7 and target.ray_cast(a+d.normalized()*1e-6,d.normalized(),max(0,d.length-2e-6))[0]is not None:hits+=1
 return hits
lb=bvh(lid);tb=bvh(launcher);distance=[]
for o in lid:
 for p in o.data.polygons:
  vs=[o.matrix_world@o.data.vertices[i].co for i in p.vertices]
  for i in range(1,len(vs)-1):
   for j in range(11):
    for k in range(11-j):
     x=vs[0]+(vs[i]-vs[0])*(j/10)+(vs[i+1]-vs[0])*(k/10);distance.append(tb.find_nearest(x)[3])
apertures={}
for o in parts:
 if o.name.startswith('TOW tube mouth'):
  vs=[o.matrix_world@v.co for v in o.data.vertices];c=sum(vs,Vector())/len(vs);direction=Vector((0,1,0));hit=lb.ray_cast(c,direction,10)[0];apertures[o.name]={'center':list(c),'bounds':bounds(o),'centerline_hits_lid':hit is not None}
data={'lid':bounds(lid[0]),'launcher':{o.name:bounds(o)for o in launcher},'tube_mouths':apertures,'lid_edges_cross_launcher':crosses(lid,tb),'launcher_edges_cross_lid':crosses(launcher,lb),'sampled_surface_clearance_m':min(distance)}
(O/'R20_RELATIONSHIP_AUDIT.json').write_text(json.dumps(data,indent=2));print(json.dumps({k:v for k,v in data.items()if k!='launcher'},indent=2),flush=True)
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1100
gray=bpy.data.materials.new('Relationship neutral gray');gray.use_nodes=True;gray.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.21,.235,.245,1);gray.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.72;s.view_layers[0].material_override=gray
for name,ofs in [('Front',(0,10,0)),('Side',(10,0,0)),('Top',(0,0,10)),('ThreeQuarter',(8,11,6.5))]:render('R20_'+name,(0,-.65,2.65),ofs,3.8)
print('Audit renders complete',flush=True)
