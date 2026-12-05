"""Export intended R27 meshes only; independent factory-scene FBX roundtrips."""
import bpy,bmesh,ast,json,math,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import';V=O/'Verification';V.mkdir(exist_ok=True)
for file,names in [('r20_export.py',['stats','select']),('r24_checks.py',['bounds','scale'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
def remesh_project(o,vs,fs):
 old=o.data;old.calc_loop_triangles();tri=list(old.loop_triangles);bt=BVHTree.FromPolygons([v.co for v in old.vertices],[list(p.vertices)for p in tri],all_triangles=True);uvs=old.uv_layers.active.data;me=bpy.data.meshes.new(o.name+' distant silhouette');me.from_pydata(vs,[],fs);me.update();uv=me.uv_layers.new(name='UV0_CS2')
 for m in old.materials:me.materials.append(m)
 for p in me.polygons:
  hit,no,idx,dist=bt.find_nearest(p.center);f=tri[idx];a,b,c=[old.vertices[i].co for i in f.vertices];ua,ub,uc=[Vector((*uvs[i].uv,0))for i in f.loops]
  for li in p.loop_indices:
   point=me.vertices[me.loops[li].vertex_index].co;uv.data[li].uv=barycentric_transform(point,a,b,c,ua,ub,uc).xy
 o.data=me

def distant_web(o,lod):
 sign=-1 if 'rack -1'in o.name else 1;row=0 if 'row 0'in o.name else 1;count=14 if row==0 else 20;radius=.061 if row==0 else.042;z0,z1=(1.915,2.065)if row==0 else(1.625,1.775);n=8 if lod==1 or row==0 else 4;vs=[];fs=[];width=2.34/count
 for j in range(count):
  yc=-3.12+(j+.5)*width;zc=(z0+z1)/2;base=len(vs);vs.extend((sign*1.535,yc+radius*math.cos(k*math.tau/n),zc+radius*math.sin(k*math.tau/n))for k in range(n));vs.extend((sign*1.535,yc+dy,zz)for dy,zz in[(width/2,z1),(-width/2,z1),(-width/2,z0),(width/2,z0)])
  for q in range(4):
   for k in range(n//4):fs.append(tuple(base+x for x in[n+q,(q*n//4+k)%n,(q*n//4+k+1)%n]))
   fs.append(tuple(base+x for x in[n+q,((q+1)*n//4)%n,n+(q+1)%4]))
 if sign<0:fs=[tuple(reversed(f))for f in fs]
 remesh_project(o,vs,fs)

def distant_smoke(o):
 c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);vs=[o.matrix_world.inverted()@(c+a*d+r*(math.cos(j*math.tau/4)*u+math.sin(j*math.tau/4)*v))for d,r in[(0,.042),(.235,.042),(.235,.038)]for j in range(4)];fs=[(i*4+j,(i+1)*4+j,(i+1)*4+(j+1)%4,i*4+(j+1)%4)for i in range(2)for j in range(4)];remesh_project(o,vs,fs)

def safe_surface(old,new,tolerance):
 a=BVHTree.FromPolygons([v.co for v in old.vertices],[p.vertices[:]for p in old.polygons]);b=BVHTree.FromPolygons([v.co for v in new.vertices],[p.vertices[:]for p in new.polygons])
 for mesh,other in [(old,b),(new,a)]:
  for v in mesh.vertices:
   hit=other.find_nearest(v.co)
   if hit is None or hit[3]>tolerance:return False
  for face in mesh.polygons:
   hit=other.find_nearest(face.center)
   if hit is None or hit[3]>tolerance:return False
 return True

def distant_wheel(o,lod):
 c=o.location.copy();axis=Vector((-1,0,0))if c.x<0 else Vector((1,0,0));u=Vector((0,1,0));v=axis.cross(u);n=8 if lod==1 else 6
 profiles=([(-.17,.47),(-.11,.55),(.11,.55),(.173,.505),(.177,.4),(.16,.265)]if lod==1 else[(-.17,.47),(-.11,.55),(.11,.55),(.173,.505),(.16,.265)])if '_Tire'in o.name else[(.178,.29),(.17,.255),(.045,.135),(.112,.08)]
 vs=[o.matrix_world.inverted()@(c+axis*x+r*(math.cos(j*math.tau/n)*u+math.sin(j*math.tau/n)*v))for x,r in profiles for j in range(n)];fs=[(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j)for k in range(len(profiles)-1)for j in range(n)]
 if '_Rim'in o.name:fs.append(tuple(range((len(profiles)-1)*n,len(profiles)*n)))
 remesh_project(o,vs,fs)
 for face in o.data.polygons:
  local=o.matrix_world@face.center-c;radial=local-axis*local.dot(axis)
  if len(face.vertices)==4 and face.normal.dot(o.matrix_world.to_3x3().inverted()@radial)<0:face.flip()
  face.use_smooth=len(face.vertices)==4
 o.data.update()

bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_BAKED.blend'));s=bpy.context.scene;s.unit_settings.system='METRIC';s.unit_settings.scale_length=1
runtime=[o for o in s.objects if o.type=='MESH'and o.get('R27_EXPORT')and not o.get('high_detail_source')];results=json.loads((O/'FBX_VALIDATION.json').read_text()) if '--lower-only'in sys.argv else{};ledger=[]
for label in ['Body','Fittings','Wheels']:
 expected='M1134_R27_'+label;used={m for o in runtime for m in o.data.materials if m and m.name.startswith(expected)}
 assert len(used)==1,(label,[m.name for m in used]);actual=next(iter(used));old=bpy.data.materials.get(expected)
 if old and old!=actual:old.name=expected+'_unused_source'
 actual.name=expected
for o in runtime:
 o['LOD']=0;o.hide_render=False;o.hide_set(False)
for im in {n.image for o in runtime for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.image}:
 candidate=D/Path(bpy.path.abspath(im.filepath)).name
 if candidate.exists():im.filepath=str(candidate)
for lod in range(3):
 if lod==0 and '--lower-only'in sys.argv:continue
 objects=[]
 for src in runtime:
  src.data.calc_loop_triangles();n=len(src.data.loop_triangles);name=src.name.lower();critical=any(k in name for k in ['continuous angular','enclosure','sight housing','hatch lid','gun flange','mount cheek','cradle','m240b','receiver','closed driver','driver angled vision','driver viewer','forged front towing shackle','shackle transverse pin','mirror housing','mirror bracket','tow tube','rear tube collar','dark inner sleeve','carrier','cable guide','winch rope','wheel_','tire','rim','smoke bank','smoke folded','perforated','circular','tool carrier','bent rack','rack foot','retaining rod'])
  # Retain real perforations, folded smoke carriers and all sixteen open muzzles.
  protected=any(k in name for k in ['perforated','circular web','smoke bank','smoke folded','retaining rod','pitched twin enclosure','tow tube','rear tube collar','dark inner sleeve'])
  essential=src.get('group')in ['Hull','Driver','Launcher','R20 Cupola','R20 Mount']or any(k in name for k in ['sensor door','smoke','perforated','rack','mirror','carrier','wheel_'])
  if lod and src.get('group')=='R20 Gun'and not any(k in name for k in ['barrel','stock','lower receiver','heat shield','flash suppressor']):continue
  if lod and any(k in name for k in ['operating handle','lock handle','mount pivot recessed cap','foot washer','spring envelope','grab handle']):continue
  if lod==2 and any(k in name for k in ['wheel opening folded lip','forged front towing shackle','shackle transverse pin','continuous formed lamp guard','guard welded foot','antenna whip','antenna foot','wire cutter']):continue
  if lod==1 and n<=12 and max(src.dimensions)<.2 and not essential and not any(k in name for k in ['guard','lens','yoke','lamp','pivot']):continue
  if lod==2 and max(src.dimensions)<.5 and not essential and src.get('group')not in ['R20 Lights','R20 Lens','Underbody']:continue
  if lod:
   o=src.copy();o.data=src.data.copy();s.collection.objects.link(o);o.name=src.name+f'_LOD{lod}';o['LOD']=lod;o['source_name']=src.name
   if 'continuous perforated web'in name:distant_web(o,lod)
   if lod==2 and 'smoke bank'in name and 'tube'in name:distant_smoke(o)
   if 'wheel_'in name:distant_wheel(o,lod)
   protected=protected or 'wheel_'in name or src.get('group')in ['Hull','Driver','Launcher','R20 Cupola','R20 Mount','R21 Cupola seat','R20 Lights','R20 Lens','R27 launcher'] or any(k in name for k in ['guard','hatch','cupola','mirror','wire cutter'])
   if not protected and n>4:
    ratio=(.35 if lod==1 else .17)if 'wheel_'in name else(.36 if lod==1 else .12)
    if critical and 'wheel_'not in name:ratio=max(ratio,.45 if lod==1 else .25)
    original=o.data.copy()
    bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Local LOD silhouette reduction','DECIMATE');mod.ratio=max(ratio,4/n);mod.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    if not safe_surface(original,o.data,.012 if lod==1 else .025):o.data=original
  else:o=src
  o.hide_render=False;o.hide_set(False);bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Final triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  bm=bmesh.new();bm.from_mesh(o.data);bad=[f for f in bm.faces if f.calc_area()<1e-11]
  if bad:
   bmesh.ops.delete(bm,geom=bad,context='FACES');bm.to_mesh(o.data);o.data.update()
  bm.free();objects.append(o)
  if lod==0:ledger.append({'name':o.name,'group':o.get('group','Other'),'triangles':len(o.data.polygons),'vertices':len(o.data.vertices)})
 st=stats(objects);assert lod!=0 or st['triangles']<=7000;assert st['degenerate_triangles']==0
 select(objects);path=D/f'M1134_R27_LOD{lod}.fbx'
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 results[str(lod)]={'source':st,'objects':len(objects),'object_origins':{o.name:list(o.location)for o in objects},'reduction':'component-local; true rack holes and open smoke muzzles retained; small distant fittings omitted'if lod else'LOD0 triangulated evaluated output'}
 for o in objects:
  if lod:o.hide_render=True;o.hide_set(True)
for im in bpy.data.images:
 if im.source=='FILE'and Path(bpy.path.abspath(im.filepath)).exists()and not im.packed_file:im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'))
if ledger:(O/'TRIANGLES_BY_OBJECT.json').write_text(json.dumps(ledger,indent=2))
for lod in range(3):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/f'M1134_R27_LOD{lod}.fbx'),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);expected=results[str(lod)]['source'];assert st['triangles']==expected['triangles'];assert st['degenerate_triangles']==0
 assert max(abs(x-y)for x,y in zip(st['dimensions_m'],expected['dimensions_m']))<1e-4
 mats=[];missing=[]
 for m in {m for o in obs for m in o.data.materials if m}:
  row={'material':m.name,'images':[]};bs=m.node_tree.nodes.get('Principled BSDF')
  if bs:
   bs.inputs['Emission Strength'].default_value=0
   for link in list(bs.inputs['Alpha'].links):m.node_tree.links.remove(link)
   bs.inputs['Alpha'].default_value=1
  for node in m.node_tree.nodes:
   if node.type=='TEX_IMAGE'and node.image:
    im=node.image;path=Path(bpy.path.abspath(im.filepath));row['images'].append({'file':str(path),'exists':path.exists(),'raw_import_colorspace':im.colorspace_settings.name,'resolution':list(im.size)})
    if not path.exists():missing.append(str(path))
    if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB';row['images'][-1]['authoring_colorspace']='sRGB' # FBX importer routes image alpha and may tag the shared image Non-Color; explicitly restore color interpretation for authoring verification.
   if node.type=='NORMAL_MAP':assert node.space=='TANGENT'
  mats.append(row)
 assert not missing,missing
 uv_bad=[o.name for o in obs if not o.data.uv_layers];assert not uv_bad
 finite=all(math.isfinite(x)for o in obs for v in o.data.vertices for x in v.co);assert finite
 dup=0
 for o in obs:
  seen=set()
  for p in o.data.polygons:
   key=tuple(sorted(tuple(round(x,6)for x in o.matrix_world@o.data.vertices[i].co)for i in p.vertices))
   if key in seen:dup+=1
   seen.add(key)
 origins=max((Vector(results[str(lod)]['object_origins'][o.name])-o.location).length for o in obs);assert origins<1e-4
 results[str(lod)].update(reimport=st,materials=mats,duplicate_faces_within_objects=dup,finite_vertices=finite,missing_UVs=uv_bad,max_object_origin_error_m=origins,axis='Blender reimport +Y front/+Z up; FBX -Z forward/Y up conversion')
 bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1
 bpy.ops.wm.save_as_mainfile(filepath=str(V/f'LOD{lod}_FBX_Reimport.blend'))
 if lod==0:(O/'SCALE_MEASUREMENTS.json').write_text(json.dumps(scale(obs),indent=2))
(O/'FBX_VALIDATION.json').write_text(json.dumps(results,indent=2));print('R27_REIMPORT', {k:v['reimport']['triangles']for k,v in results.items()},flush=True)


