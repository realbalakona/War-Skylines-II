import bpy,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';D=O/'CS2_Import';out=O/'Renders'
tree=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','source_image']],type_ignores=[]),'helpers','exec'))
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));audit=json.loads((O/'BUILD_AUDIT.json').read_text());sign={o.name:hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in a.data]for a in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest()for o in bpy.context.scene.objects if o.type=='MESH'and o.get('group')in ['Hull','Wheels']};assert sign==audit['protected_geometry_signature']
expected=[audit['triangles']]+[json.loads((O/'LOWER_LOD_BUILD.json').read_text())[str(i)]['triangles']for i in [1,2]];result={}
for lod in [0,1,2]:
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/('M1134_R20_LOD'+str(lod)+'.fbx')),use_image_search=False);parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];a=stats(parts);print('Actual native FBX',lod,a['triangles'],'expected',expected[lod],'degenerate',a['degenerate_triangles'],flush=True);assert a['triangles']==expected[lod]and a['degenerate_triangles']==0
 paths=[]
 for im in bpy.data.images:
  if im.source=='FILE':p=Path(bpy.path.abspath(im.filepath)).resolve();assert p.is_file()and p.is_relative_to(D.resolve()),str(p);paths.append({'image':p.name,'size':list(im.size)})
 if lod==0:
  assert a['triangles']<7000
  for o in parts:
   if 'reflector lens'in o.name or'D profile amber optic'in o.name:assert sum(p.normal.y for p in o.data.polygons)/len(o.data.polygons)>.9
 a['all_images_resolved_from_native_folder']=True;a['images']=paths;result[str(lod)]=a;bpy.ops.wm.save_as_mainfile(filepath=str(O/('Verification/LOD'+str(lod)+'_FBX_Reimport.blend')))
(O/'FINAL_FBX_VALIDATION.json').write_text(json.dumps({'LODs':result,'hull_wheels_exact_source_match':True,'CS2_editor_tested':False},indent=2))
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));s=bpy.context.scene
def bvh(objects):
 vs=[];fs=[]
 for o in objects:
  offset=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(offset+i for i in p.vertices)for p in o.data.polygons)
 return BVHTree.FromPolygons(vs,fs)
def crossings(o,target):
 hits=0
 for e in o.data.edges:
  a,b=[o.matrix_world@o.data.vertices[i].co for i in e.vertices];v=b-a;length=v.length
  if length<1e-7:continue
  direction=v.normalized();hit=target.ray_cast(a+direction*.000001,direction,max(0,length-.000002))[0]
  if hit is not None:hits+=1
 return hits
launcher=[o for o in s.objects if o.type=='MESH'and o.get('group')=='Launcher'];lid=bpy.data.objects['Documented open hatch lid'];checks={'lid_edges_crossing_launcher':crossings(lid,bvh(launcher))};assert checks['lid_edges_crossing_launcher']==0
checks['gun_edges_crossing_lid']=sum(crossings(o,bvh([lid]))for o in s.objects if o.type=='MESH'and o.get('group')=='R20 Gun');assert checks['gun_edges_crossing_lid']==0
for side in ['R','L']:
 guard=bpy.data.objects[side+' continuous formed lamp guard'];targets=[o for o in s.objects if o.type=='MESH'and o.name.startswith(side+' ')and any(k in o.name for k in ['reflector lens','amber optic','rounded headlamp bowl','indicator frame','upper housing','marker mounting housing'])];checks[side+'_guard_edges_crossing_optics_or_casings']=crossings(guard,bvh(targets));assert checks[side+'_guard_edges_crossing_optics_or_casings']==0
(O/'CLEARANCE_VALIDATION.json').write_text(json.dumps(checks,indent=2))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'render_helpers','exec'));studio();s.cycles.samples=36;s.render.resolution_x=1600;s.render.resolution_y=1200
render('FBX_Gun_Mount',(.93,.57,2.65),(-6,2,1.6),1.0)
render('FBX_Gun_Side',(.93,.57,2.74),(-6,1,.7),1.7)
render('FBX_Cupola_Open',(.60,.25,2.66),(4,5,2.5),1.8)
render('FBX_Left_Lights',(-1.15,2.70,1.79),(-3,7,2),1.05)
render('FBX_Right_Lights',(1.15,2.70,1.79),(3,7,2),1.05)
render('FBX_Right_Lights_Rear',(1.15,2.70,1.79),(3,-6,2),1.1)
render('FBX_Full',(0,0,1.65),(8,11,6.5),8.8)
render('FBX_Game_Distance',(0,0,1.65),(10,14,14),25)
for o in s.objects:
 if o.type=='MESH':o.hide_render=o.get('group')!='Launcher'
render('FBX_Launcher_Isolated',(0,-1.15,3.05),(5,8,4),2.4)
for o in s.objects:
 if o.type=='MESH':o.hide_render=False
gray=bpy.data.materials.new('Neutral gray no AO texture');gray.use_nodes=True;gray.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.23,.25,.25,1);gray.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.75;s.view_layers[0].material_override=gray
for side,sgn in [('R',1),('L',-1)]:
 for view,offset in [('Front',(0,8,0)),('Side',(sgn*8,0,0)),('Top',(0,0,8))]:render('Gray_'+side+'_'+view,(sgn*1.15,2.70,1.79),offset,1.5)
s.view_layers[0].material_override=None
for lod in [1,2]:
 bpy.ops.wm.open_mainfile(filepath=str(O/('Verification/LOD'+str(lod)+'_FBX_Reimport.blend')));studio();s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1200;render('LOD'+str(lod)+'_Game_Distance',(0,0,1.65),(10,14,14),25)
print('Native-texture FBX verification and inspection renders complete',flush=True)
