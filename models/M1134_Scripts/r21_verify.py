import bpy,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';D=O/'CS2_Import';out=O/'Renders';build=json.loads((O/'BUILD_VALIDATION.json').read_text())
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='stats'],type_ignores=[]),'stats','exec'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'render','exec'))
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
def clearances(parts):
 lid=[o for o in parts if o.name=='Documented open hatch lid'];launcher=[o for o in parts if o.get('group')=='Launcher'];gun=[o for o in parts if o.get('group')in ['R20 Gun','R20 Mount']];lb=bvh(lid);tb=bvh(launcher);gb=bvh(gun);r={'lid_edges_cross_launcher':crosses(lid,tb),'launcher_edges_cross_lid':crosses(launcher,lb),'gun_edges_cross_lid':crosses(gun,lb),'lid_edges_cross_gun':crosses(lid,gb)};rays={};near=[]
 for o in parts:
  if o.name.startswith('TOW tube mouth'):
   pts=[o.matrix_world@v.co for v in o.data.vertices];center=sum(pts,Vector())/len(pts);blocked=0;count=0
   for x in range(-10,11):
    for z in range(-10,11):
     if x*x+z*z>100:continue
     p=center+Vector((x*.0122,.02,z*.0122));count+=1;blocked+=lb.ray_cast(p,Vector((0,1,0)),20)[0]is not None
   rays[o.name]={'aperture_samples':count,'forward_rays_hitting_lid':blocked}
 for o in lid:
  o.data.calc_loop_triangles()
  for tri in o.data.loop_triangles:
   vs=[o.matrix_world@o.data.vertices[i].co for i in tri.vertices]
   for j in range(9):
    for k in range(9-j):near.append(tb.find_nearest(vs[0]+(vs[1]-vs[0])*(j/8)+(vs[2]-vs[0])*(k/8))[3])
 r['tube_aperture_rays']=rays;r['sampled_lid_launcher_clearance_m']=min(near)
 assert all(r[k]==0 for k in ['lid_edges_cross_launcher','launcher_edges_cross_lid','gun_edges_cross_lid','lid_edges_cross_gun'])
 assert all(v['forward_rays_hitting_lid']==0 for v in rays.values())
 return r
result={}
for pose in ['OPEN','CLOSED']:
 for lod in [0,1,2]:
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R21_{pose}_LOD{lod}.fbx'),use_image_search=False);parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];a=stats(parts);expect=build['exports'][f'{pose}_LOD{lod}'];assert a['triangles']==expect['triangles']and a['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(a['dimensions_m'],expect['dimensions_m']))<1e-4
  for m in {slot.material for o in parts for slot in o.material_slots if slot.material}:
   if m.use_nodes:
    for node in m.node_tree.nodes:
     if node.type=='TEX_IMAGE'and node.image:
      p=Path(bpy.path.abspath(node.image.filepath)).resolve();assert p.is_file()and p.is_relative_to(D.resolve()),p
  a['native_image_paths_resolve']=True
  if lod==0:a['clearance_checks']=clearances(parts)
  result[f'{pose}_LOD{lod}']=a;bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Verification/{pose}_LOD{lod}_FBX_Reimport.blend'));print('Verified',pose,lod,a['triangles'],flush=True)
  if lod!=0:continue
  studio();s.cycles.samples=32;s.render.resolution_x=1400;s.render.resolution_y=1100
  gray=bpy.data.materials.new('Neutral gray no AO texture');gray.use_nodes=True;gray.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.21,.235,.245,1);gray.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.72;s.view_layers[0].material_override=gray
  for name,ofs in [('Front',(0,10,0)),('Side',(10,0,0)),('Top',(0,0,10))]:render(f'R21_{pose}_{name}',(0,-.65,2.65),ofs,3.8)
  s.view_layers[0].material_override=None
  render(f'R21_{pose}_Full',(0,0,1.65),(8,11,6.5),8.8)
  render(f'R21_{pose}_Game_Distance',(0,0,1.65),(10,14,14),25)
  render(f'R21_{pose}_Cupola',(.60,.25,2.55),(4,5,3.5),1.7)
  # Perspective comparison shows the complete relationship, without isolating either assembly.
  cam.data.type='PERSP';cam.data.lens=110;target=Vector((0,-.50,2.55));cam.location=(.2,14,2.3);cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();lighting(target);s.render.filepath=str(out/f'R21_{pose}_Reference_Front.png');bpy.ops.render.render(write_still=True)
(O/'FINAL_FBX_VALIDATION.json').write_text(json.dumps({'exports':result,'CS2_editor_tested':False,'reference_camera_not_calibrated':True},indent=2))
# Keep the editable files self-contained and retain the actual lower-LOD geometry in hidden collections.
for pose in ['OPEN','CLOSED']:
 bpy.ops.wm.open_mainfile(filepath=str(O/f'M1134_R21_{pose}_EDITABLE.blend'));s=bpy.context.scene
 for lod in [1,2]:
  with bpy.data.libraries.load(str(O/f'Verification/{pose}_LOD{lod}_FBX_Reimport.blend'),link=False)as(src,dst):dst.objects=list(src.objects)
  col=bpy.data.collections.new(f'LOD{lod} - matching export');s.collection.children.link(col)
  for o in dst.objects:
   if o.type=='MESH':col.objects.link(o);o.hide_set(True);o.hide_render=True
  col.hide_render=True;col.hide_viewport=True
 for im in bpy.data.images:
  if im.source!='FILE':continue
  path=O/'PBR_Source'/Path(bpy.path.abspath(im.filepath)).name
  if path.is_file():
   im.filepath=str(path);raw=path.read_bytes();im.pack(data=raw,data_len=len(raw))
 bpy.ops.wm.save_as_mainfile(filepath=str(O/f'M1134_R21_{pose}_EDITABLE.blend'))
print('R21 actual FBX reimports, clearance checks and editable LODs complete',flush=True)
