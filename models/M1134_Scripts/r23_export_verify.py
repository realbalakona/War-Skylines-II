import bpy,ast,json,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';D=O/'CS2_Import';P=O/'PBR_Source';out=O/'Renders'
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r20_export.py',['stats','select','source_image']);funcs('r23_build.py',['sig']);funcs('r21_verify.py',['bvh','crosses','clearances']);funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/FITTED.blend'));s=bpy.context.scene;parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];audit=json.loads((O/'BUILD_AUDIT.json').read_text())
for h in list(s.objects):
 if h.get('high_detail_source')and h.name.startswith('HP rack strap mounting pad'):
  cy=sum(v.co.y for v in h.data.vertices)/len(h.data.vertices)
  if abs(cy+1.95)<.08:bpy.data.objects.remove(h,do_unlink=True);continue
  target_y=-2.72 if cy<-2 else-1.55
  for v in h.data.vertices:v.co.y+=target_y-cy
for name,signature in audit['protected_signatures'].items():assert sig(bpy.data.objects[name])==signature,name
pre=stats(parts);assert pre['triangles']<7000 and pre['degenerate_triangles']==0
# Self-contained editable source, with the original HP sources preserved and hidden.
for im in bpy.data.images:
 if im.source=='FILE':
  path=P/Path(bpy.path.abspath(im.filepath)).name
  if not path.exists():path=D/path.name
  if path.exists():raw=path.read_bytes();im.filepath=str(path);im.pack(data=raw,data_len=len(raw));im.filepath=bpy.path.relpath(str(path))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R23_EDITABLE.blend'))
cache={};bindings=[]
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   old=n.image;path=D/Path(bpy.path.abspath(old.filepath)).name;assert path.exists(),path;key=(str(path),old.colorspace_settings.name)
   if key not in cache:im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name=old.colorspace_settings.name;cache[key]=im
   n.image=cache[key]
 bs=m.node_tree.nodes.get('Principled BSDF');bc=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);stem=Path(bc.filepath).name.removesuffix('_BaseColor.png');maps={'BaseColor':Path(bc.filepath).name,'Normal':Path(normal.filepath).name,'MaskMap':stem+'_MaskMap.png','ControlMask':stem+'_ControlMask.png','Emissive':stem+'_Emissive.png'};assert all((D/f).is_file()for f in maps.values());bindings.append({'material':m.name,'maps':maps,'profile':'existing opaque metallic/coat/gloss; CS2 untested'})
(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2));select(parts)
for o in parts:
 if not any(m.type=='TRIANGULATE'for m in o.modifiers):o.modifiers.new('Final evaluated triangles','TRIANGULATE')
bpy.ops.export_scene.fbx(filepath=str(D/'M1134_R23_LOD0.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
bpy.ops.export_scene.gltf(filepath=str(O/'M1134_R23_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'M1134_R23_LOD0.fbx'),use_image_search=False);parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];post=stats(parts);assert post['triangles']==pre['triangles']and post['degenerate_triangles']==0;assert max(abs(a-b)for a,b in zip(pre['dimensions_m'],post['dimensions_m']))<1e-4
material_checks=[]
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 bs=m.node_tree.nodes.get('Principled BSDF');rec={'material':m.name}
 for socket in ['Base Color','Normal','Roughness','Metallic']:
  im=source_image(bs.inputs[socket]);assert im and len(im.pixels)>0;path=Path(bpy.path.abspath(im.filepath)).resolve();assert path.is_file()and path.is_relative_to(D.resolve());rec[socket]={'image':path.name,'resolution':list(im.size)}
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':assert n.space=='TANGENT'and n.inputs['Color'].links[0].from_node.image.colorspace_settings.name=='Non-Color'
 material_checks.append(rec)
result={'source':pre,'FBX_reimport':post,'protected_meshes_UVs_transforms_material_names_unchanged':len(audit['protected_signatures']),'all_eight_wheels_unchanged':True,'materials':material_checks,'clearances':clearances(parts),'unit_scale':bpy.context.scene.unit_settings.scale_length,'CS2_tested':False}
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));(O/'FINAL_FBX_VALIDATION.json').write_text(json.dumps(result,indent=2));print('R23 final FBX verified',post['triangles'],flush=True)
studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=28;s.render.resolution_x=1800;s.render.resolution_y=1200
views=[('Shackle',(.74,3.38,1.15),(3,6,2.5),.95),('Rack',(-1.45,-1.95,1.85),(-6,3,2),2.85),('Guide',(0,2.5,1.95),(3,5,2.5),1.0),('Cupola',(.58,.28,2.28),(4,5,2.5),1.3),('Smoke',(.88,-.89,3.12),(4,4,2.6),1.05),('Rear',(.02,-3.04,1.9),(3,-7,4),2.1),('Ramp',(-.04,-3.48,1.30),(2,-7,2),1.65),('Rack_Opposite',(1.45,-1.95,1.85),(6,-3,2),2.85),('Full',(0,0,1.65),(8,11,6.5),8.8)]
for name,target,off,scale in views:render('FBX_'+name,target,off,scale)
# Matching normal OFF evidence on the repaired seat; do not change deliverable shader strength.
saved=[]
for m in bpy.data.materials:
 if m.use_nodes:
  for n in m.node_tree.nodes:
   if n.type=='NORMAL_MAP':saved.append((n,n.inputs['Strength'].default_value));n.inputs['Strength'].default_value=0
render('FBX_Cupola_NormalOff',(.58,.28,2.28),(4,5,2.5),1.3)
for n,v in saved:n.inputs['Strength'].default_value=v
print('R23 final corrected-area crops complete',flush=True)
