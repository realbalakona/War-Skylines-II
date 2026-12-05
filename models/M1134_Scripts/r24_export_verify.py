import bpy,ast,json,hashlib,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';P=O/'PBR_Source';D=O/'CS2_Import';out=O/'Renders';sys.path.insert(0,str(R/'Scripts'))
from r24_checks import tube_checks,scale,smoke_hatch_clearance
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r20_export.py',['stats','select','source_image']);funcs('r23_build.py',['sig']);funcs('r21_verify.py',['bvh','crosses','clearances']);funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED.blend'));s=bpy.context.scene;parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];a=json.loads((O/'BUILD_VALIDATION.json').read_text())
for name,signature in a['protected_signatures'].items():assert sig(bpy.data.objects[name])==signature,name
pre=stats(parts);assert pre['triangles']<7000 and pre['degenerate_triangles']==0;tube_checks(parts);smoke_hatch_clearance(parts)
for im in bpy.data.images:
 if im.source=='FILE':
  path=P/Path(bpy.path.abspath(im.filepath)).name
  if not path.exists():path=D/path.name
  if path.exists():raw=path.read_bytes();im.filepath=str(path);im.pack(data=raw,data_len=len(raw));im.filepath=bpy.path.relpath(str(path))
 # Generated new bake images must also be packed in the editable source.
 elif im.name.startswith('M1134_R24_Details'):
  path=P/(im.name+'.png')
  if path.exists():raw=path.read_bytes();im.pack(data=raw,data_len=len(raw))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R24_EDITABLE.blend'))
bindings=[];cache={}
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   old=n.image;path=D/Path(bpy.path.abspath(old.filepath)).name;assert path.is_file(),path;key=(str(path),old.colorspace_settings.name)
   if key not in cache:im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name=old.colorspace_settings.name;cache[key]=im
   n.image=cache[key]
 bs=m.node_tree.nodes.get('Principled BSDF');base=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);stem=Path(base.filepath).name.removesuffix('_BaseColor.png');maps={'BaseColor':Path(base.filepath).name,'Normal':Path(normal.filepath).name,'MaskMap':stem+'_MaskMap.png','ControlMask':stem+'_ControlMask.png','Emissive':stem+'_Emissive.png'};assert all((D/f).is_file()for f in maps.values());bindings.append({'material':m.name,'maps':maps,'profile':'existing metallic/coat/gloss; actual CS2 shader unverified','double_sided_required':m.name=='M1134_R24_Details'})
(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2));select(parts)
for o in parts:
 if not any(m.type=='TRIANGULATE'for m in o.modifiers):o.modifiers.new('Final export triangles','TRIANGULATE')
bpy.ops.export_scene.fbx(filepath=str(D/'M1134_R24_LOD0.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
bpy.ops.export_scene.gltf(filepath=str(O/'M1134_R24_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'M1134_R24_LOD0.fbx'),use_image_search=False);parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];post=stats(parts);assert post['triangles']==pre['triangles']and post['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(pre['dimensions_m'],post['dimensions_m']))<1e-4
materials=[]
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 bs=m.node_tree.nodes.get('Principled BSDF');rec={'material':m.name}
 for key in ['Base Color','Normal','Roughness','Metallic']:
  im=source_image(bs.inputs[key]);assert im and len(im.pixels)>0;path=Path(bpy.path.abspath(im.filepath)).resolve();assert path.is_file()and path.is_relative_to(D.resolve());rec[key]={'file':path.name,'resolution':list(im.size)}
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':assert n.space=='TANGENT'and n.inputs['Strength'].default_value==1 and n.inputs['Color'].links[0].from_node.image.colorspace_settings.name=='Non-Color'
 materials.append(rec)
result={'source':pre,'FBX_reimport':post,'protected_exact_source_meshes_UVs_transforms_material_names':len(a['protected_signatures']),'bore_checks':tube_checks(parts),'smoke_hatch_clearance':smoke_hatch_clearance(parts),'main_launcher_hatch_clearance':clearances(parts),'materials':materials,'game_import_tested':False}
(O/'FINAL_FBX_VALIDATION.json').write_text(json.dumps(result,indent=2));(O/'SCALE_MEASUREMENTS.json').write_text(json.dumps(scale(parts),indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));print('R24 actual FBX verified',post['triangles'],'triangles / eight bores clear',flush=True)
studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=28;s.render.resolution_x=1800;s.render.resolution_y=1200
views=[('Guide',(0,2.5,1.87),(3,5,2.5),1.13),('Smoke',(.99,-.85,3.10),(4,4,2.6),1.35),('Cable',(.41,-1.15,2.42),(5,3,1.6),1.25),('Full',(0,0,1.65),(8,11,6.5),8.8)]
for name,target,off,field in views:render('FBX_'+name,target,off,field)
bank=a['banks'][0];c=sum((Vector(v)for v in bank['centers_m']),Vector())/4;axis=Vector(bank['axis_unchanged']);target=c+axis*.14;render('FBX_Bore_Axial',target,axis*4,.50)
# Render the same cropped areas from the preserved R23 input for evidence only.
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R23_LOD0_ONLY.blend'));studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=28;s.render.resolution_x=1800;s.render.resolution_y=1200
for name,t,off,field in views:
 if name!='Full':render('Before_'+name,t,off,field)
render('Before_Bore_Axial',target,axis*4,.50)
print('R24 final FBX comparison crops ready',flush=True)
