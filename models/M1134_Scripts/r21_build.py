"""Focused, reversible R20 to R21 relationship correction. Blender 5.3."""
import bpy,ast,math,json,hashlib,shutil
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';A=R/'M1134_R20_Rebuild';D=O/'CS2_Import';P=O/'PBR_Source';B=O/'Backup'
for p in [D,P,B,O/'Verification',O/'Work']:p.mkdir(parents=True,exist_ok=True)
if not(B/'R20_LOD0_UNCHANGED.blend').exists():
 shutil.copy2(A/'M1134_R20_EDITABLE.blend',B/'R20_LOD0_UNCHANGED.blend')
 for lod in [1,2]:shutil.copy2(A/f'CS2_Import/M1134_R20_LOD{lod}.fbx',B/f'R20_LOD{lod}_UNCHANGED.fbx')
 for name in ['CS2_IMPORT_STEPS.txt','MATERIAL_BINDINGS.json','NATIVE_TEXTURE_VALIDATION.json','REAL_WORLD_SCALE_VERIFICATION.txt']:shutil.copy2(A/name,O/name)
 for path in (A/'CS2_Import').glob('*.png'):shutil.copy2(path,D/path.name)
 for path in (A/'PBR_Source').iterdir():
  if path.is_file():shutil.copy2(path,P/path.name)
if(A/'M1134_R20_EDITABLE.blend').exists():assert hashlib.sha256((A/'M1134_R20_EDITABLE.blend').read_bytes()).digest()==hashlib.sha256((B/'R20_LOD0_UNCHANGED.blend').read_bytes()).digest()
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select']],type_ignores=[]),'helpers','exec'))
cx,cy=.58,.28;oldp=Vector((cx,cy-.39,2.407));radius=.37;hy=radius*math.sin(.72);newp=Vector((cx,cy-hy,2.287));q=Matrix.Rotation(math.radians(100),4,'X');scale=Matrix.Diagonal((radius/.412,radius/.468,1,1))
lidT=Matrix.Translation(newp)@q@Matrix.Translation((0,hy-(radius/.468)*.309,0))@scale@q.inverted()@Matrix.Translation(-oldp)
hingeT=Matrix.Translation(newp)@Matrix.Diagonal((radius/.412,1,1,1))@Matrix.Translation(-oldp)
gunT=Matrix.Translation((cx,cy,0))@Matrix.Rotation(math.radians(20),4,'Z')@Matrix.Translation((-cx,-cy,0));mirror=Matrix.Diagonal((-1,1,1,1))
lidnames=['Documented open hatch lid','Hatch inner operating handle','Hatch visible inner retaining strap']
def basename(o):return o.name.removeprefix('HP ').split('_LOD')[0]
def world_edit(o,T,reflect=False):
 o.data=o.data.copy();o.data.transform(o.matrix_world.inverted()@T@o.matrix_world)
 if reflect:
  for p in o.data.polygons:p.flip()
 o.data.update()
def signature(o):
 return hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in a.data]for a in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest()
def parts():return[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')]
def rebind(native):
 for m in {slot.material for o in parts()for slot in o.material_slots if slot.material}:
  if not m.use_nodes:continue
  for node in m.node_tree.nodes:
   if node.type!='TEX_IMAGE'or not node.image:continue
   old=node.image;p=(D if native else P)/Path(bpy.path.abspath(old.filepath)).name
   if not p.exists():
    if native:raise AssertionError(('missing native texture',p))
    continue
   im=bpy.data.images.load(str(p),check_existing=False);im.colorspace_settings.name=old.colorspace_settings.name
   if not native:raw=p.read_bytes();im.pack(data=raw,data_len=len(raw))
   node.image=im
def make_seat(lod):
 src=next(o for o in parts()if basename(o)=='Documented open hatch lid');me=bpy.data.meshes.new('Recessed rear hinge seat');vs=[(cx+.377*math.cos(a),cy+.377*math.sin(a),2.274)for a in [math.pi+.72+i*(math.pi-1.44)/4 for i in range(5)]];me.from_pydata(vs,[],[tuple(range(5))]);me.materials.append(src.data.materials[0]);uv=me.uv_layers.new(name='UV0_CS2');face=max(src.data.polygons,key=lambda p:p.area);oldUV=src.data.uv_layers.active;sample=sum((oldUV.data[i].uv for i in face.loop_indices),Vector((0,0)))/len(face.loop_indices)
 for x in uv.data:x.uv=sample
 o=bpy.data.objects.new('Recessed fixed hatch hinge seat',me);bpy.context.scene.collection.objects.link(o);o['group']='R21 Cupola seat';o['LOD']=lod
def closed_handle(o,lod):
 # Reuse the same triangle allocation for the photographed exterior grab handle.
 n=6 if lod==0 else 4;z=newp.z+.046;pts=[Vector(p)for p in [(cx-.07,cy+.07,z),(cx-.07,cy+.07,z+.045),(cx+.07,cy+.07,z+.045),(cx+.07,cy+.07,z)]];vs=[]
 for j,p in enumerate(pts):
  axis=(pts[min(j+1,3)]-pts[max(j-1,0)]).normalized();u=Vector((0,1,0));v=axis.cross(u).normalized();vs.extend(p+.009*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for i in range(n))
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(3)for i in range(n)];me=bpy.data.meshes.new('Closed lid grab handle');me.from_pydata(vs,[],fs);me.materials.append(o.data.materials[0]);uv=me.uv_layers.new(name='UV0_CS2');sample=o.data.uv_layers.active.data[0].uv.copy()
 for x in uv.data:x.uv=sample
 for p in me.polygons:p.use_smooth=True
 o.data=me;o.matrix_world=Matrix.Identity(4);o.name='Photographed closed lid exterior grab handle'+(''if lod==0 else f'_LOD{lod}')
result={}
for pose in ['OPEN','CLOSED']:
 for lod in [0,1,2]:
  if lod==0:bpy.ops.wm.open_mainfile(filepath=str(B/'R20_LOD0_UNCHANGED.blend'))
  else:bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(B/f'R20_LOD{lod}_UNCHANGED.fbx'),use_image_search=False)
  s=bpy.context.scene
  protected={o.name:signature(o)for o in parts()if o.get('group')in ['Hull','Wheels','R20 Lights','R20 Lens']or o.name.startswith('M1134_R20_Inherited_LOD')}
  gun_original={o.name:[o.matrix_world@v.co for v in o.data.vertices]for o in parts()if o.get('group')in ['R20 Mount','R20 Gun']};changed=[]
  for o in list(s.objects):
   if o.type!='MESH':continue
   name=basename(o);group=o.get('group')
   if group=='Launcher'and not o.name.startswith('M1134_R20_Inherited_LOD'):world_edit(o,mirror,True);changed.append(o.name)
   elif name in lidnames:world_edit(o,lidT);changed.append(o.name)
   elif name.startswith('Hatch fixed hinge ear')or name.startswith('Hatch hinge pin'):world_edit(o,hingeT);changed.append(o.name)
   elif group in ['R20 Mount','R20 Gun']or name=='Rotating substantial cupola upper rim':world_edit(o,gunT);changed.append(o.name)
  make_seat(lod)
  if pose=='CLOSED':
   closeT=Matrix.Translation(newp)@q.inverted()@Matrix.Translation(-newp)
   for o in list(s.objects):
    if o.type=='MESH'and basename(o)in lidnames:
     world_edit(o,closeT)
     if basename(o)=='Hatch inner operating handle'and not o.get('high_detail_source'):closed_handle(o,lod)
  assert all(signature(bpy.data.objects[n])==v for n,v in protected.items())
  maxrigid=0
  for name,points in gun_original.items():
   obj=bpy.data.objects[name];maxrigid=max(maxrigid,max(((gunT.inverted()@(obj.matrix_world@v.co))-old).length for v,old in zip(obj.data.vertices,points)))
  assert maxrigid<2e-6
  for o in parts():o['LOD']=lod
  a=stats(parts());assert a['degenerate_triangles']==0
  if lod==0:assert a['triangles']<7000
  a.update({'protected_exact_match':True,'gun_details_rigid_pose_only_max_error_m':maxrigid,'changed_objects':changed});result[f'{pose}_LOD{lod}']=a
  if lod==0:rebind(False);bpy.ops.wm.save_as_mainfile(filepath=str(O/f'M1134_R21_{pose}_EDITABLE.blend'))
  rebind(True);select(parts())
  for o in parts():
   if not any(m.type=='TRIANGULATE'for m in o.modifiers):o.modifiers.new('Explicit final export triangles','TRIANGULATE')
  bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R21_{pose}_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
  if lod==0:bpy.ops.export_scene.gltf(filepath=str(O/f'M1134_R21_{pose}_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
  print(pose,lod,a['triangles'],flush=True)
(O/'BUILD_VALIDATION.json').write_text(json.dumps({'exports':result,'source_R20_sha256':hashlib.sha256((B/'R20_LOD0_UNCHANGED.blend').read_bytes()).hexdigest(),'hinge_m':list(newp),'lid_circle_radius_m':radius,'lid_plane_thickness_m':.046,'lid_open_angle_degrees':100,'gun_ring_display_yaw_change_degrees':20,'launcher_corrected_lateral_handedness':True,'all_dimensions_photographic_estimates':True},indent=2))
print('R21 open and closed variants exported',flush=True)
