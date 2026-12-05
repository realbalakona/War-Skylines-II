import bpy,ast,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair'
def funcs(path,names):
 t=ast.parse(path.read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),str(path),'exec'),globals())
helper=O/'Audit_Clearance/audit.py'
if not helper.exists():helper=Path(__file__).parent/'r26_clearance_helpers.py'
funcs(helper,['verts','tree','segdist','pair'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));parts={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
pairs=[('M240B contoured fixed stock','Documented open hatch lid'),('M240B shaped lower receiver','Receiver supported cradle'),('M240B shaped lower receiver','Receiver supported cradle.001'),('Rounded lower mount cheek','Cupola curved rim gun flange'),('Cupola curved rim gun flange','Rotating substantial cupola upper rim')]
checks=[pair(*p)for p in pairs]
assert checks[0]['minimum_surface_distance_m']>.10 and checks[0]['edge_crossings']==0
assert checks[1]['edge_crossings']>0 and checks[2]['edge_crossings']>0,checks[1:3]
# Actual triangle shape equality for all eight approved wheel assemblies.
def geom(o):return sorted(tuple(sorted(tuple(round(x,4)for x in o.matrix_world@o.data.vertices[i].co)for i in p.vertices))for p in o.data.polygons)
wheel={o.name:geom(o)for o in parts.values()if o.get('group')=='Wheels'}
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R25_Final/Verification/LOD0_FBX_Reimport.blend'));same={o.name:wheel[o.name]==geom(o)for o in bpy.context.scene.objects if o.name in wheel};assert all(same.values())
(O/'ATTACHMENT_AND_WHEEL_CHECKS.json').write_text(json.dumps({'clearances':checks,'wheel_triangles_unchanged':same},indent=2));print('DETAIL_CHECKS',checks,flush=True)
funcs(R/'Scripts/r8_render_verify.py',['studio','render']);funcs(R/'Scripts/r22_finalize.py',['lighting']);out=O/'Renders'
views=[('Shoulder',(1.25,1.35,1.92),(6,-5,3),2.5),('Corner',(1.04,2.95,1.05),(5,7,1),2),('Rims',(-.17,-2.25,3.01),(-3,-6,1.8),1.55),('Racks',(-1.45,-1.8,1.8),(-7,3,2),3.8)]
for version,source in [('R25',R/'M1134_R25_Final/Verification/LOD0_FBX_Reimport.blend'),('R26',O/'Verification/LOD0_FBX_Reimport.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(source));studio();s.cycles.samples=16;s.render.resolution_x=1400;s.render.resolution_y=1000
 gray=bpy.data.materials.new('Diagnostic gray no textures or AO');gray.use_nodes=True;bs=gray.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.22,.22,.22,1);bs.inputs['Roughness'].default_value=.65;s.view_layers[0].material_override=gray
 for name,t,off,z in views:render(version+'_Gray_'+name,t,off,z)
 if version=='R26':
  s.view_layers[0].material_override=None
  for name,t,off,z in views:render('R26_'+name,t,off,z)
  render('R26_Mount',(.80,.54,2.65),(4,5,2),1.25)
  render('R26_SidePanels',(-1.30,-.15,1.40),(-8,2,1),1.55)
  s.render.resolution_x=2200;s.render.resolution_y=1600;s.cycles.samples=32
  render('R26_Full',(0,0,1.65),(8,11,5.8),8.3)
