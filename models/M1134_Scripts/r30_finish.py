"""Bind the isolated atlas edits, export all LODs, independently reimport and inspect."""
import bpy,bmesh,json,sys,re,math,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;O=R/'M1134_R30_Loaded_Launcher';D=O/'CS2_Import';L.O=O;L.out=O/'Renders';L.funcs('r20_export.py',['stats']);stats=L.stats
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R30_BAKED_ENDS.blend'));regions=json.loads((O/'ATLAS_REGIONS.json').read_text());baseline=json.loads((O/'Work/BASELINE_COMPONENTS.json').read_text());superseded={r['name']for r in json.loads((O/'COMPONENT_REPLACEMENT_LEDGER.json').read_text())['removed_from_loaded_runtime']}
def gh(o):return hashlib.sha256(repr(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],list(o.matrix_world))).encode()).hexdigest()
preservation={}
for name,row in baseline.items():
 ob=bpy.data.objects[name];same=gh(ob)==row['geometry_hash'];assert same,('original geometry changed',name)
 preservation[name]={'geometry_and_transform_unchanged':True,'runtime':name not in superseded,'equivalent':'TOW loaded round exterior assemblies'if name in superseded else None}
def tileuv(o,rect):
 x,y,w,h=rect
 for v in o.data.uv_layers.active.data:v.uv=((x+v.uv.x*w)/1024,(1024-y-h+v.uv.y*h)/1024)
for o in L.runtime():
 if o.get('loaded_round'):tileuv(o,regions['Body'][0 if o['end']=='Front'else 1]);o.data.materials.clear();o.data.materials.append(bpy.data.materials['M1134_R29_Body'])
# Retain economical R29 distance geometry, add only tiny loaded-state discs.
for lod,n in [(1,8),(2,6)]:
 material=next(m for ob in bpy.context.scene.objects if ob.type=='MESH'and ob.get('LOD')==lod and not ob.get('high_detail_source')for m in ob.data.materials if m)
 for i,x in enumerate([.06,-.40]):
  for side,y,sign in [('Front',-.346,1),('Rear',-2.184,-1)]:
   r=.130;vs=[(x+r*math.cos(j*math.tau/n),y,3.015+r*math.sin(j*math.tau/n))for j in range(n)];face=tuple(reversed(range(n)))if sign==1 else tuple(range(n));ob=L.mesh(f'Loaded TOW {i+1} {side} LOD{lod}',vs,[face],material,group='R30 loaded rounds');ob['LOD']=lod;ob['R30_EXPORT']=True;ob['loaded_round']=i+1;ob['end']=side
   uv=ob.data.uv_layers.new(name='UV0_CS2')
   for f in ob.data.polygons:
    for li in f.loop_indices:
     p=ob.data.vertices[ob.data.loops[li].vertex_index].co;uv.data[li].uv=(.5+(p.x-x)/.38,.5+(p.z-3.015)/.38)
   tileuv(ob,regions[f'LOD{lod}'][0 if side=='Front'else 1])
# Fresh bindings point only to new R30 files; high-detail source images stay packed.
cache={};mats={m for ob in bpy.context.scene.objects if ob.type=='MESH'and ob.get('R30_EXPORT')and not ob.get('high_detail_source')and ob.data.polygons for m in ob.data.materials if m}
for m in mats:
 m.name=m.name.replace('R29','R30');m.use_backface_culling=False
 for node in m.node_tree.nodes:
  if node.type!='TEX_IMAGE'or not node.image:continue
  hit=re.search(r'M1134_R29_(Body|Fittings|Wheels|LOD1|LOD2)_(BaseColor|Normal|Roughness|Metallic|Coat)',node.image.name);assert hit,(m.name,node.image.name)
  group,key=hit.groups();tag=(group,key);path=D/f'M1134_R30_{group}_{key}.png'
  if tag not in cache:
   im=bpy.data.images.load(str(path),check_existing=False);im.name=f'M1134_R30_{group}_{key}';im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';im.pack();cache[tag]=im
  node.image=cache[tag]
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Alpha'].default_value=1;p.inputs['Emission Strength'].default_value=0
for o in bpy.context.scene.objects:
 if o.type=='MESH'and o.get('R30_EXPORT')and not o.get('high_detail_source'):
  if any(len(f.vertices)>3 for f in o.data.polygons):
   L.select([o]);mod=o.modifiers.new('Final loaded-state triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
def runtime(lod):return[o for o in bpy.context.scene.objects if o.type=='MESH'and o.get('R30_EXPORT')and not o.get('high_detail_source')and o.get('LOD',0)==lod and o.data.polygons]
results={}
for lod in range(3):
 obs=runtime(lod);st=stats(obs);assert st['degenerate_triangles']==0
 assert st['triangles']==[6998,4162,1089][lod],st
 assert st['materials']==[3,1,1][lod],st
 L.select(obs);bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R30_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 results[str(lod)]={'source':st,'origins':{o.name:list(o.matrix_world.translation)for o in obs}}
 for o in obs:o.hide_render=lod!=0;o.hide_set(lod!=0)
(O/'PRESERVATION_VALIDATION.json').write_text(json.dumps(preservation,indent=2))
# Include high source maps and all dependent images in the editable file.
for im in bpy.data.images:
 if im.source=='FILE'and not im.packed_file:
  try:im.pack()
  except Exception:pass
bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R30_EDITABLE.blend'))
L.select(runtime(0));bpy.ops.export_scene.gltf(filepath=str(O/'M1134_R30_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
for lod in range(3):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R30_LOD{lod}.fbx'),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);assert st['triangles']==results[str(lod)]['source']['triangles'];assert st['materials']==[3,1,1][lod]
 assert max(abs(a-b)for a,b in zip(st['dimensions_m'],results[str(lod)]['source']['dimensions_m']))<1e-4
 maxorigin=max((o.matrix_world.translation-Vector(results[str(lod)]['origins'][o.name])).length for o in obs);assert maxorigin<1e-4
 badnormals=[];duplicates=[];seen=set()
 for o in obs:
  me=o.data;assert me.uv_layers;me.calc_tangents(uvmap=me.uv_layers.active.name)
  for q in me.loops:
   if not all(math.isfinite(v)for v in(*q.normal,*q.tangent))or q.tangent.length<.9 or abs(q.normal.dot(q.tangent))>.001:badnormals.append(o.name)
  for p in me.polygons:
   key=tuple(sorted(tuple(round(v,6)for v in o.matrix_world@me.vertices[i].co)for i in p.vertices))
   if key in seen:duplicates.append(o.name)
   seen.add(key)
 assert not badnormals and not duplicates,(badnormals,duplicates)
 for name in results[str(lod)]['origins']:assert bpy.data.objects.get(name)and len(bpy.data.objects[name].data.polygons),name
 imagechecks=[]
 for m in {m for o in obs for m in o.data.materials if m}:
  p=m.node_tree.nodes.get('Principled BSDF')
  for l in list(p.inputs['Alpha'].links):m.node_tree.links.remove(l)
  p.inputs['Alpha'].default_value=1;p.inputs['Emission Strength'].default_value=0
  for node in m.node_tree.nodes:
   if node.type=='TEX_IMAGE'and node.image:
    path=Path(bpy.path.abspath(node.image.filepath));assert path.is_file(),path;node.image.colorspace_settings.name='sRGB'if'BaseColor'in path.name else'Non-Color';imagechecks.append(str(path))
 # Occupancy checks distinguish the intentional loaded state from the old empty ports.
 rays=[]
 for x in [.06,-.40]:
  for side,origin,direction in [('Front',(x,0,3.015),(0,-1,0)),('Rear',(x,-2.5,3.015),(0,1,0))]:
   for dx,dz in [(0,0),(.08,0),(-.08,0),(0,.08),(0,-.08)]:
    v=Vector(origin)+Vector((dx,0,dz));hits=[]
    for o in obs:
     if not o.get('loaded_round'):continue
     bt=BVHTree.FromPolygons([o.matrix_world@a.co for a in o.data.vertices],[p.vertices[:]for p in o.data.polygons]);p,n,idx,d=bt.ray_cast(v,Vector(direction),2.5)
     if p is not None:hits.append((d,o.name,list(p)))
    assert hits,(lod,side,x,dx,dz,'loaded end missing');rays.append({'side':side,'x':x,'offset':[dx,dz],'nearest':min(hits)})
 results[str(lod)].update(reimport=st,max_origin_error_m=maxorigin,invalid_tangents=badnormals,duplicate_faces=duplicates,image_paths_verified=imagechecks,loaded_end_rays=rays,independent_factory_reimport=True)
 bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1;bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'))
 if lod==0:
  L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1800;L.s.render.resolution_y=1100
  for name,t,off,z in [('Front',(-.17,-.36,3.02),(-3,8,1.4),1.7),('Rear',(-.17,-2.2,3.02),(2,-7,1.4),1.7),('Main',(0,0,1.7),(-8,11,6),8.2),('Launcher',(-.1,-1.2,3),(-5,7,3),2.7)]:L.render('R30_'+name,t,off,z)
  L.s.render.resolution_x=800;L.s.render.resolution_y=600;L.render('R30_GameDistance',(0,0,1.7),(-8,11,10),17)
  normals=[n for m in{m for o in obs for m in o.data.materials if m}for n in m.node_tree.nodes if n.type=='NORMAL_MAP']
  for n in normals:n.inputs['Strength'].default_value=0
  L.s.render.resolution_x=1600;L.s.render.resolution_y=1000;L.render('R30_Front_NormalOff',(-.17,-.36,3.02),(-3,8,1.4),1.7)
(O/'FBX_VALIDATION.json').write_text(json.dumps(results,indent=2))
source=json.loads((O/'SOURCE_PRESERVATION.json').read_text());source['sha256_after']=hashlib.sha256(Path(source['path']).read_bytes()).hexdigest();assert source['sha256_before']==source['sha256_after'];(O/'SOURCE_PRESERVATION.json').write_text(json.dumps(source,indent=2))
print('R30_FRESH_FBX_COUNTS',{k:v['reimport']['triangles']for k,v in results.items()},flush=True)
