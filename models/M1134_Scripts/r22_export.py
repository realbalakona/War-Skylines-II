import bpy,bmesh,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';A=R/'M1134_R21_Hatch_Relationship';D=O/'CS2_Import';P=O/'PBR_Source';V=O/'Verification';V.mkdir(exist_ok=True)
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select','source_image']],type_ignores=[]),'helpers','exec'))
t=ast.parse((R/'Scripts/r20_lower_lods.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='islands'],type_ignores=[]),'islands','exec'))
def parts():return[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')and o.get('LOD',0)==0]
def native(objects):
 cache={}
 for m in {slot.material for o in objects for slot in o.material_slots if slot.material}:
  if not m.use_nodes:continue
  for node in m.node_tree.nodes:
   if node.type=='TEX_IMAGE'and node.image:
    old=node.image;path=D/Path(bpy.path.abspath(old.filepath)).name;assert path.is_file(),path;key=(str(path),old.colorspace_settings.name)
    if key not in cache:im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name=old.colorspace_settings.name;cache[key]=im
    node.image=cache[key]
def export(objects,lod):
 select(objects)
 for o in objects:
  if not any(m.type=='TRIANGULATE'for m in o.modifiers):o.modifiers.new('Final export triangles','TRIANGULATE')
 bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R22_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 if lod==0:bpy.ops.export_scene.gltf(filepath=str(O/'M1134_R22_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
def verify(lod,expected):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R22_LOD{lod}.fbx'),use_image_search=False);p=[o for o in bpy.context.scene.objects if o.type=='MESH'];a=stats(p);assert a['triangles']==expected['triangles']and a['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(a['dimensions_m'],expected['dimensions_m']))<1e-4
 for im in bpy.data.images:
  if im.source=='FILE':path=Path(bpy.path.abspath(im.filepath)).resolve();assert path.is_file()and path.is_relative_to(D.resolve()),path
 a['all_native_textures_resolved']=True;bpy.ops.wm.save_as_mainfile(filepath=str(V/f'LOD{lod}_FBX_Reimport.blend'));return a
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'));runtime=parts();expected=stats(runtime);assert expected['triangles']<7000
major=[o.name for o in runtime if o.get('reference')and not o.get('high_detail_source')];major+=['Rear ramp recessed gasket','Rear red lens','Rear red lens.001'];major=list(dict.fromkeys(major));native(runtime)
bindings=[]
for m in {slot.material for o in runtime for slot in o.material_slots if slot.material}:
 bs=m.node_tree.nodes.get('Principled BSDF');bc=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);stem=Path(bc.filepath).name.removesuffix('_BaseColor.png')
 fields={'BaseColor':Path(bc.filepath).name,'Normal':Path(normal.filepath).name,'MaskMap':stem+'_MaskMap.png','ControlMask':stem+'_ControlMask.png','Emissive':stem+'_Emissive.png'};assert all((D/f).is_file()for f in fields.values());bindings.append({'material':m.name,'maps':fields,'profile':'opaque metallic/coat/gloss; engine assignment untested'})
(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2));export(runtime,0);result={'0':verify(0,expected)}
for lod in [1,2]:
 source=A/f'CS2_Import/M1134_R21_OPEN_LOD{lod}.fbx'
 if not source.is_file():source=O/f'Backup/R21_OPEN_LOD{lod}.fbx'
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(source),use_image_search=False);s=bpy.context.scene
 for ob in list(s.objects):
  if ob.type=='MESH'and any(ob.name.startswith(k)for k in ['Sight covered face','Sight lower dark window','Sight circular bezel','Sight face recessed panel']):bpy.data.objects.remove(ob,do_unlink=True)
 # Remove only matching disconnected islands from the inherited joined hull.
 removed=0
 for ob in list(s.objects):
  if ob.type!='MESH'or not ob.name.startswith('M1134_R20_Inherited_LOD'):continue
  ids=set()
  for island in islands(ob.data):
   ps=[ob.data.vertices[i].co for i in island];lo=[min(v[i]for v in ps)for i in range(3)];hi=[max(v[i]for v in ps)for i in range(3)]
   fairlead=lo[0]>-.405 and hi[0]<.405 and lo[1]>2.28 and hi[1]<2.84 and lo[2]>1.68 and hi[2]<2.22
   gasket=lo[0]>-.99 and hi[0]<.99 and lo[1]>-3.42 and hi[1]<-3.39 and hi[1]>-3.406 and lo[2]>.60 and hi[2]<2.04
   latch=lo[0]>.14 and hi[0]<.42 and lo[1]>-3.53 and hi[1]<-3.44 and lo[2]>1.20 and hi[2]<1.38
   if fairlead or gasket or latch:ids.update(island);removed+=1
  bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.verts[i]for i in ids],context='VERTS');bm.to_mesh(ob.data);bm.free()
 with bpy.data.libraries.load(str(O/'M1134_R22_EDITABLE.blend'),link=False)as(src,dst):dst.objects=[name for name in major if name in src.objects]
 for ob in dst.objects:
  if ob is None:continue
  if lod==2 and any(k in ob.name.lower()for k in ['grab','handle','spring','eye','connection','cable return','hinge']):continue
  s.collection.objects.link(ob);ob.hide_set(False);ob.hide_render=False;ob['LOD']=lod;ob.data=ob.data.copy();ob.data.calc_loop_triangles();n=len(ob.data.loop_triangles)
  if n>12 and not any(k in ob.name for k in ['hatch','smoke launch','protective sensor door']):
   bpy.context.view_layer.objects.active=ob;mod=ob.modifiers.new('Major fitting selective reduction','DECIMATE');mod.ratio=max(.58 if lod==1 else .38,4/n);mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  ob.name=ob.name+f'_R22_LOD{lod}'
 objects=[o for o in s.objects if o.type=='MESH'];native(objects)
 for ob in objects:
  bpy.context.view_layer.objects.active=ob;mod=ob.modifiers.new('Explicit low LOD triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name);bm=bmesh.new();bm.from_mesh(ob.data);bad=[f for f in bm.faces if f.calc_area()<1e-11];seen=set()
  for f in bm.faces:
   key=tuple(sorted(tuple(round(v.co[i],7)for i in range(3))for v in f.verts))
   if key in seen and f not in bad:bad.append(f)
   seen.add(key)
  if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
  bm.to_mesh(ob.data);bm.free();ob.data.update()
 expected=stats(objects);export(objects,lod);result[str(lod)]=verify(lod,expected);result[str(lod)]['replaced_inherited_islands']=removed
(O/'FINAL_FBX_VALIDATION.json').write_text(json.dumps({'LODs':result,'CS2_editor_tested':False},indent=2));print('R22 final FBX counts',{k:v['triangles']for k,v in result.items()},flush=True)
# Keep all actual exported LODs in the editable file, hidden individually.
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'));s=bpy.context.scene
for lod in [1,2]:
 with bpy.data.libraries.load(str(V/f'LOD{lod}_FBX_Reimport.blend'),link=False)as(src,dst):dst.objects=list(src.objects)
 c=bpy.data.collections.new(f'LOD{lod} matching final FBX');s.collection.children.link(c)
 for ob in dst.objects:
  if ob and ob.type=='MESH':c.objects.link(ob);ob.hide_render=True;ob.hide_set(True)
 c.hide_render=True;c.hide_viewport=True
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'))
