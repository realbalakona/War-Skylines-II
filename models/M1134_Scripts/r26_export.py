import bpy,bmesh,ast,json,sys,math,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair';D=O/'CS2_Import';out=O/'Renders';sys.path.insert(0,str(R/'Scripts'))
from r24_checks import tube_checks,scale
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r20_export.py',['stats','select']);funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/CORRECTED.blend'));s=bpy.context.scene;runtime=[o for o in s.objects if o.type=='MESH']
# A collar faces outwards toward the rear, a liner faces into the bore.
for o in runtime:
 if o.name.startswith('Rear tube collar'):
  for p in o.data.polygons:
   if (o.matrix_world.to_3x3()@p.normal).y>0:p.flip()
  o.data.update()
for im in bpy.data.images:
 if im.source=='FILE'and Path(bpy.path.abspath(im.filepath)).parent==D:
  if any(k in Path(im.filepath).stem for k in ['Normal','MaskMap','Roughness','Metallic','ControlMask']):im.colorspace_settings.name='Non-Color'
results={};bindings=[]
for m in {m for o in runtime for m in o.data.materials if m}:
 bs=m.node_tree.nodes.get('Principled BSDF')
 if bs:bs.inputs['Emission Strength'].default_value=0
 bindings.append({'material':m.name,'maps':m.name+'_{BaseColor,Normal,MaskMap,ControlMask,Emissive}.png'})
(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2))
for lod in [0,1,2]:
 objects=[]
 for src in runtime:
  if lod==0:o=src
  else:
   src.data.calc_loop_triangles();n=len(src.data.loop_triangles);important=any(k in src.name.lower()for k in ['tube','guide','hood','exhaust','mirror','lamp','gun','hull','tire','rim','carrier'])
   if lod==2 and n<20 and not important:continue
   o=src.copy();o.data=src.data.copy();s.collection.objects.link(o);o.name=src.name+f'_LOD{lod}';o['LOD']=lod
   if n>12:
    bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Component silhouette reduction','DECIMATE');mod.ratio=max(.38 if lod==1 else .14,6/n if important else 4/n);mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  objects.append(o)
 for o in objects:
  o.data=o.data.copy();bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Export triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  bm=bmesh.new();bm.from_mesh(o.data);bad=[f for f in bm.faces if f.calc_area()<1e-11]
  if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
  bm.to_mesh(o.data);bm.free()
 st=stats(objects);assert lod!=0 or st['triangles']<7000,st['triangles'];select(objects)
 bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R26_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 results[lod]={'source':st}
 for o in objects:
  if lod:o.hide_render=True;o.hide_set(True)
for im in bpy.data.images:
 if im.source=='FILE':
  path=Path(bpy.path.abspath(im.filepath))
  if path.exists():raw=path.read_bytes();im.pack(data=raw,data_len=len(raw));im.filepath=bpy.path.relpath(str(path))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R26_EDITABLE.blend'))
for lod in [0,1,2]:
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R26_LOD{lod}.fbx'),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs)
 assert st['triangles']==results[lod]['source']['triangles']and st['degenerate_triangles']==0
 assert max(abs(x-y)for x,y in zip(st['dimensions_m'],results[lod]['source']['dimensions_m']))<1e-4
 for m in {m for o in obs for m in o.data.materials if m}:
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:assert Path(bpy.path.abspath(n.image.filepath)).exists(),n.image.filepath
 results[lod]['reimport']=st;bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'))
 if lod==0:
  results[lod]['smoke_bores']=tube_checks(obs);(O/'SCALE_MEASUREMENTS.json').write_text(json.dumps(scale(obs),indent=2))
(O/'FBX_VALIDATION.json').write_text(json.dumps(results,indent=2));print('R26_FBX_VERIFIED',{k:v['reimport']['triangles']for k,v in results.items()},flush=True)
if '--verify-only'in sys.argv:raise SystemExit(0)
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));studio();s.cycles.samples=24;s.render.resolution_x=1600;s.render.resolution_y=1100
for name,t,off,z in [('Shoulder',(1.25,1.35,1.92),(6,-5,3),2.5),('Corner',(1.04,2.95,1.05),(5,7,1),2),('Rims',(-.17,-2.25,3.01),(-3,-6,1.8),1.55),('Racks',(-1.45,-1.8,1.8),(-7,3,2),3.8),('Mount',(.80,.54,2.65),(4,5,2),1.25),('SidePanels',(-1.30,-.15,1.40),(-8,2,1),1.55),('Full',(0,0,1.65),(8,11,5.8),8.3)]:render('R26_'+name,t,off,z)
