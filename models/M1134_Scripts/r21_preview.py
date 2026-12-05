import bpy,ast,math,json
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';out=O/'Renders'
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R20_Rebuild/Verification/LOD0_FBX_Reimport.blend'));s=bpy.context.scene
def world_edit(o,T,reflect=False):
 o.data=o.data.copy();local=o.matrix_world.inverted()@T@o.matrix_world
 o.data.transform(local)
 if reflect:
  for p in o.data.polygons:p.flip()
 o.data.update()
reflect=Matrix.Diagonal((-1,1,1,1))
for o in s.objects:
 if o.type=='MESH'and o.get('group')=='Launcher':world_edit(o,reflect,True)
lidnames=['Documented open hatch lid','Hatch inner operating handle','Hatch visible inner retaining strap']
q=Matrix.Rotation(math.radians(100),4,'X');oldp=Vector((.58,-.11,2.407));hy=.37*math.sin(.72);newp=Vector((.58,.28-hy,2.287));scale=Matrix.Diagonal((.37/.412,.37/.468,1,1));T=Matrix.Translation(newp)@q@Matrix.Translation((0,hy-(.37/.468)*.309,0))@scale@q.inverted()@Matrix.Translation(-oldp)
for o in s.objects:
 if o.type!='MESH':continue
 if o.name in lidnames:world_edit(o,T)
 elif o.name.startswith('Hatch fixed hinge ear')or o.name.startswith('Hatch hinge pin'):world_edit(o,Matrix.Translation(newp-oldp)@Matrix.Translation(oldp)@Matrix.Diagonal((.37/.412,1,1,1))@Matrix.Translation(-oldp))
gunpose=Matrix.Translation((.58,.28,0))@Matrix.Rotation(math.radians(20),4,'Z')@Matrix.Translation((-.58,-.28,0))
for o in s.objects:
 if o.type=='MESH'and(o.get('group')in ['R20 Mount','R20 Gun']or o.name=='Rotating substantial cupola upper rim'):world_edit(o,gunpose)
from mathutils.bvhtree import BVHTree
def tree(objects):
 vs=[];fs=[]
 for o in objects:
  off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
 return BVHTree.FromPolygons(vs,fs)
lid=bpy.data.objects['Documented open hatch lid'];lb=tree([lid]);gun=[o for o in s.objects if o.get('group')=='R20 Gun'];n=0
for o in gun:
 for e in o.data.edges:
  a,b=[o.matrix_world@o.data.vertices[i].co for i in e.vertices];d=b-a
  if d.length>1e-7 and lb.ray_cast(a+d.normalized()*1e-6,d.normalized(),d.length-2e-6)[0]is not None:n+=1
print('Gun/lid crossings',n,flush=True)
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1100
gray=bpy.data.materials.new('Relationship neutral gray');gray.use_nodes=True;gray.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.21,.235,.245,1);gray.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.72;s.view_layers[0].material_override=gray
for name,ofs in [('Front',(0,10,0)),('Side',(10,0,0)),('Top',(0,0,10)),('ThreeQuarter',(8,11,6.5))]:render('R21_Test_'+name,(0,-.65,2.65),ofs,3.8)
s.view_layers[0].material_override=None
render('R21_Test_Full',(0,0,1.65),(8,11,6.5),8.8)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/RELATIONSHIP_TEST.blend'))
