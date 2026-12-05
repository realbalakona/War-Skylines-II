import bpy,bmesh,ast,json,math,sys,shutil
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';D=O/'CS2_Import';P=O/'PBR_Source';out=O/'Renders';sys.path.insert(0,str(R/'Scripts'))
from r24_checks import tube_checks,scale,smoke_hatch_clearance
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
import hashlib
funcs('r20_export.py',['stats','select','source_image']);funcs('r23_build.py',['sig']);funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/CORRECTED.blend'));s=bpy.context.scene;parts=[o for o in s.objects if o.type=='MESH'];audit=json.loads((O/'BUILD_VALIDATION.json').read_text())
for n,h in audit['protected'].items():assert sig(bpy.data.objects[n])==h,n
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 if m.name.startswith('M1134_R25_'):
  nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
  for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic')]:
   im=bpy.data.images.load(str(D/f'{m.name}_{key}.png'),check_existing=True);im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';n=nt.nodes.new('ShaderNodeTexImage');n.image=im
   if key=='Normal':nn=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(n.outputs[0],nn.inputs['Color']);nt.links.new(nn.outputs[0],bs.inputs[socket])
   else:nt.links.new(n.outputs[0],bs.inputs[socket])
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   f=D/Path(bpy.path.abspath(n.image.filepath)).name;assert f.exists(),f;im=bpy.data.images.load(str(f),check_existing=False);im.colorspace_settings.name=n.image.colorspace_settings.name;n.image=im
runtime=parts;results={};all_lods={};bindings=[]
for index,m in enumerate(sorted({sl.material for o in parts for sl in o.material_slots if sl.material},key=lambda x:x.name)):
 bs=m.node_tree.nodes.get('Principled BSDF');base=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);oldstem=Path(base.filepath).name.removesuffix('_BaseColor.png');stem=f'M1134_R25_M{index:02d}';mapping={'BaseColor':Path(base.filepath),'Normal':Path(normal.filepath),'MaskMap':D/f'{oldstem}_MaskMap.png','ControlMask':D/f'{oldstem}_ControlMask.png','Emissive':D/f'{oldstem}_Emissive.png'}
 for key in ['Roughness','Metallic','Coat']:
  path=D/f'{oldstem}_{key}.png'
  if path.exists():mapping[key]=path
 for key,path in mapping.items():shutil.copy2(path,D/f'{stem}_{key}.png')
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   key=next((key for key,path in mapping.items()if Path(n.image.filepath).name==path.name),None)
   if key:
    color=n.image.colorspace_settings.name;im=bpy.data.images.load(str(D/f'{stem}_{key}.png'),check_existing=False);im.colorspace_settings.name=color;n.image=im
 m.name=stem
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 bs=m.node_tree.nodes.get('Principled BSDF');base=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);stem=Path(base.filepath).name.removesuffix('_BaseColor.png');bindings.append({'material':m.name,'BaseColor':Path(base.filepath).name,'Normal':Path(normal.filepath).name,'MaskMap':stem+'_MaskMap.png','ControlMask':stem+'_ControlMask.png','Emissive':stem+'_Emissive.png'})
(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2))
for lod in [0,1,2]:
 objects=[]
 for src in runtime:
  if lod==0:o=src
  else:
   n=len(src.data.loop_triangles)if src.data.loop_triangles else len(src.data.polygons)*2;important=any(k in src.name.lower()for k in ['tube','guide','hood','exhaust','mirror','lamp','gun','hull','tire','rim','carrier'])
   if lod==2 and n<20 and not important:continue
   o=src.copy();o.data=src.data.copy();s.collection.objects.link(o);o.name=src.name+f'_LOD{lod}';o['LOD']=lod
   if n>12:
    bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Component silhouette reduction','DECIMATE');mod.ratio=max((.38 if lod==1 else .14),6/n if important else 4/n);mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  objects.append(o)
 for o in objects:
  o.data=o.data.copy()
  bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Export triangulation','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name);bm=bmesh.new();bm.from_mesh(o.data);bad=[f for f in bm.faces if f.calc_area()<1e-11]
  if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
  bm.to_mesh(o.data);bm.free()
 expected=stats(objects);assert lod!=0 or expected['triangles']<7000;select(objects)
 bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R25_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,bake_anim=False,use_custom_props=True)
 all_lods[lod]=objects;results[lod]={'source':expected}
 for o in objects:
  if lod:o.hide_render=True;o.hide_set(True)
for im in bpy.data.images:
 if im.source=='FILE':
  path=Path(bpy.path.abspath(im.filepath))
  if path.exists():raw=path.read_bytes();im.pack(data=raw,data_len=len(raw));im.filepath=bpy.path.relpath(str(path))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R25_EDITABLE.blend'))
for lod in [0,1,2]:
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R25_LOD{lod}.fbx'),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);assert st['triangles']==results[lod]['source']['triangles']and st['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(st['dimensions_m'],results[lod]['source']['dimensions_m']))<1e-4
 for m in {sl.material for o in obs for sl in o.material_slots if sl.material}:
  for node in m.node_tree.nodes:
   if node.type=='TEX_IMAGE'and node.image:assert Path(bpy.path.abspath(node.image.filepath)).is_file()
 results[lod]['reimport']=st;results[lod]['texture_paths_resolve']=True;bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'))
 if lod==0:
  results[lod]['smoke_bores']=tube_checks(obs);(O/'SCALE_MEASUREMENTS.json').write_text(json.dumps(scale(obs),indent=2))
 if '--verify-only'in sys.argv:continue
 studio();s.cycles.samples=24;s.render.resolution_x=1500;s.render.resolution_y=1100
 render(f'LOD{lod}_Full',(0,0,1.65),(8,11,6.5),8.8)
 if lod==0:
  for n,t,off,z in [('Shoulder',(-1.3,1.,1.95),(-5,4,3),2.2),('Shoulder_Rear',(-1.3,.8,1.95),(-5,-3,3),2.2),('Launcher',(0,-1.25,3.02),(4,6,2),2.8),('Launcher_Rear',(0,-1.25,3.02),(-4,-6,2),2.8),('Guide',(0,2.5,1.87),(3,5,2.5),1.13),('Underside',(0,0,1),(5,-7,-4),8.5),('Opposite',(0,0,1.65),(-8,11,6.5),8.8)]:render('Final_'+n,t,off,z)
(O/'FBX_VALIDATION.json').write_text(json.dumps({'LODs':results,'editor_tested':False,'ingame_tested':False},indent=2));print('R25 VERIFIED',{k:v['reimport']['triangles']for k,v in results.items()},flush=True)
