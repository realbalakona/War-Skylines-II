"""Select intended runtime meshes, export, independently reimport and validate."""
import bpy,bmesh,ast,json,math,sys,hashlib
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
import r29_checks as C
O=L.O;D=O/'CS2_Import';V=O/'Verification'
for filename,names in [('r20_export.py',['stats']),('r24_checks.py',['bounds','scale'])]:L.funcs(filename,names)
stats=L.stats;bounds=L.bounds;scale=L.scale
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'));s=bpy.context.scene;s.unit_settings.system='METRIC';s.unit_settings.scale_length=1;results={};cleanup=[]
# Bind export images by their semantic map names, not stale packed source paths.
import re
cache={}
materials={m for o in s.objects if o.type=='MESH'and o.get('R29_EXPORT')and not o.get('high_detail_source')and len(o.data.polygons)for m in o.data.materials if m}
for m in materials:
 for node in m.node_tree.nodes:
  if node.type!='TEX_IMAGE'or not node.image:continue
  hit=re.search(r'M1134_R29_(Body|Fittings|Wheels|LOD1|LOD2)_(BaseColor|Normal|Roughness|Metallic|Coat)',node.image.name)
  assert hit,(m.name,node.image.name)
  group,key=hit.groups();tag=(group,key);file=D/f'M1134_R29_{group}_{key}.png';assert file.is_file(),file
  if tag not in cache:
   im=bpy.data.images.load(str(file),check_existing=False);im.name=f'M1134_R29_{group}_{key}_DELIVERED';im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';im['R29_final_runtime']=True;raw=file.read_bytes();im.pack(data=raw,data_len=len(raw));cache[tag]=im
  node.image=cache[tag]
for lod in range(3):
 obs=[o for o in s.objects if o.type=='MESH'and o.get('R29_EXPORT')and o.get('LOD',0)==lod and not o.get('high_detail_source')and len(o.data.polygons)]
 for o in obs:
  bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bad=[f for f in bm.faces if f.calc_area()<1e-11];seenfaces=set()
  for face in bm.faces:
   key=tuple(sorted(tuple(round(x,7)for x in v.co)for v in face.verts))
   if key in seenfaces and face not in bad:bad.append(face)
   seenfaces.add(key)
  if bad:
   cleanup.append({'LOD':lod,'object':o.name,'deleted_degenerate_or_duplicate_faces':len(bad),'before_triangles':L.tri(o)})
   bmesh.ops.delete(bm,geom=bad,context='FACES')
  # Preserve custom split normals by avoiding a write when already triangulated/clean.
  if bad or any(len(f.vertices)>3 for f in o.data.polygons):bm.to_mesh(o.data);o.data.update()
  bm.free();o.hide_render=False;o.hide_set(False)
 if lod==0:C.checkpoint('R29_PreExport_Cleaned',render=True)
 st=stats(obs);assert st['degenerate_triangles']==0
 if lod==0:assert st['triangles']<=7000
 L.select(obs);p=D/f'M1134_R29_LOD{lod}.fbx';bpy.ops.export_scene.fbx(filepath=str(p),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 results[str(lod)]={'source':st,'objects':len(obs),'origins':{o.name:list(o.location)for o in obs},'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
 for o in obs:o.hide_render=lod!=0;o.hide_set(lod!=0)
(O/'EXPORT_CLEANUP_LEDGER.json').write_text(json.dumps(cleanup,indent=2))
ledger=json.loads((O/'CUMULATIVE_GEOMETRY_LEDGER.json').read_text());ledger.append({'stage':'Final FBX cleanup','changes':cleanup});(O/'CUMULATIVE_GEOMETRY_LEDGER.json').write_text(json.dumps(ledger,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'))
for lod in range(3):
 bpy.ops.wm.read_factory_settings(use_empty=True);p=D/f'M1134_R29_LOD{lod}.fbx';bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);e=results[str(lod)]['source'];assert st['triangles']==e['triangles'];assert st['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(st['dimensions_m'],e['dimensions_m']))<1e-4
 origins=max((Vector(results[str(lod)]['origins'][o.name])-o.location).length for o in obs);assert origins<1e-4;invalid=[];dot=0;loops=0;duplicate=[];seen={}
 for o in obs:
  me=o.data;assert me.uv_layers;me.calc_tangents(uvmap=me.uv_layers.active.name)
  for loop in me.loops:
   loops+=1;dot=max(dot,abs(loop.normal.dot(loop.tangent)))
   if not all(math.isfinite(x)for x in loop.normal)or not all(math.isfinite(x)for x in loop.tangent)or loop.tangent.length<.9:invalid.append(o.name)
  for f in me.polygons:
   key=tuple(sorted(tuple(round(x,6)for x in o.matrix_world@me.vertices[i].co)for i in f.vertices))
   if key in seen:duplicate.append([seen[key],o.name])
   seen[key]=o.name
 assert not invalid and dot<.001
 mats=[]
 for m in {m for o in obs for m in o.data.materials if m}:
  bs=m.node_tree.nodes.get('Principled BSDF');row={'name':m.name,'images':[]}
  if bs:
   for l in list(bs.inputs['Alpha'].links):m.node_tree.links.remove(l)
   bs.inputs['Alpha'].default_value=1;bs.inputs['Emission Strength'].default_value=0
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:
    im=n.image;file=Path(bpy.path.abspath(im.filepath));assert file.exists(),file;raw=im.colorspace_settings.name;im.colorspace_settings.name='sRGB'if'BaseColor'in file.name else'Non-Color';row['images'].append({'path':str(file),'size':list(im.size),'raw_import_color_space':raw,'inspection_color_space':im.colorspace_settings.name})
  mats.append(row)
 assert not duplicate,duplicate
 results[str(lod)].update(reimport=st,max_origin_error_m=origins,invalid_tangents=invalid,max_normal_dot_tangent=dot,tangent_loops=loops,duplicate_faces_across_parts=duplicate,materials=mats,independent_factory_reimport=True)
 bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1
 bpy.ops.wm.save_as_mainfile(filepath=str(V/f'LOD{lod}_FBX_Reimport.blend'))
 if lod==0:
  C.checkpoint('R29_Final_FBX_Reimport',render=True)
  (O/'SCALE_MEASUREMENTS.json').write_text(json.dumps(scale(obs),indent=2));(O/'TRIANGLES_BY_OBJECT.json').write_text(json.dumps([{'name':o.name,'group':o.get('group','Other'),'triangles':len(o.data.polygons),'vertices':len(o.data.vertices)}for o in obs],indent=2))
(O/'FBX_VALIDATION.json').write_text(json.dumps(results,indent=2));print('FINAL_FBX_ROUNDTRIPS',{k:v['reimport']['triangles']for k,v in results.items()},flush=True)

