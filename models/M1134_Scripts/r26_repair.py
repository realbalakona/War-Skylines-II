import bpy,bmesh,ast,json,math,shutil,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];A=R/'M1134_R25_Final';O=R/'M1134_R26_Defect_Repair';D=O/'CS2_Import';P=O/'PBR_Source'
bpy.ops.wm.open_mainfile(filepath=str(A/'Verification/LOD0_FBX_Reimport.blend'));s=bpy.context.scene
for f in (A/'CS2_Import').glob('M1134_R25_M*.png'):shutil.copy2(f,D/f.name)
parts=[o for o in s.objects if o.type=='MESH'];protected={}
def signature(o):return hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],list(map(tuple,o.matrix_world)))).encode()).hexdigest()
for o in parts:
 if o.get('group')=='Wheels':protected[o.name]=signature(o)
for m in {m for o in parts for m in o.data.materials if m}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   p=D/Path(bpy.path.abspath(n.image.filepath)).name
   if p.exists():
    color=n.image.colorspace_settings.name;n.image=bpy.data.images.load(str(p),check_existing=True);n.image.colorspace_settings.name=color
def flat(o):
 # Clear imported loop normals: flat manufactured planes must not average around thin returns.
 o.data.normals_split_custom_set([(0,0,0)]*len(o.data.loops))
 for p in o.data.polygons:p.use_smooth=False
 o.data.update()
def uvfaces(o):
 uv=o.data.uv_layers.active or o.data.uv_layers.new(name='UV0_CS2')
 for f in o.data.polygons:
  n=f.normal;axis=max(range(3),key=lambda i:abs(n[i]));ids=[i for i in range(3)if i!=axis]
  for li in f.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(.5+v[ids[0]]*.05,.5+v[ids[1]]*.05)
def material(stem,size=64):
 m=bpy.data.materials.new(stem);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.65
 maps={}
 for key,c in [('BaseColor',(.37,.285,.155,1)),('Normal',(.5,.5,1,1)),('Roughness',(.65,.65,.65,1)),('Metallic',(0,0,0,1))]:
  im=bpy.data.images.new(stem+'_'+key,width=size,height=size,alpha=True);im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';arr=np.empty((size,size,4),np.float32);arr[:]=c;im.pixels.foreach_set(arr.ravel());im.filepath_raw=str(D/(stem+'_'+key+'.png'));im.file_format='PNG'
  # Saved image pixels are encoded explicitly by r26_maps.py after this source bake.
  im.save();maps[key]=im;n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=im
  socket={'BaseColor':'Base Color','Normal':'Normal','Roughness':'Roughness','Metallic':'Metallic'}[key]
  if key=='Normal':nn=m.node_tree.nodes.new('ShaderNodeNormalMap');nn.uv_map='UV0_CS2';m.node_tree.links.new(n.outputs[0],nn.inputs[0] if False else nn.inputs['Color']);m.node_tree.links.new(nn.outputs[0],bs.inputs[socket])
  else:m.node_tree.links.new(n.outputs[0],bs.inputs[socket])
 return m,maps
paint,paintmaps=material('M1134_R26_CleanPaint');hullmat,hullmaps=material('M1134_R26_Hull',2048)
changes={};maxmove=0
for o in parts:
 if o.name.startswith('Upper shoulder armor'):
  # The front four-corner plate was actually twisted ~7 degrees across its diagonal.
  # Project just that panel's outer and inner corners onto parallel best-fit planes.
  if o.name in ['Upper shoulder armor.003','Upper shoulder armor.007']:
   coords=np.array([tuple(o.data.vertices[i].co)for i in range(8,12)]);center=coords.mean(0);_,_,v=np.linalg.svd(coords-center);n=v[-1]
   for ids in [range(8,12),range(12,16)]:
    pts=np.array([tuple(o.data.vertices[i].co)for i in ids]);c=pts.mean(0)
    for i,p in zip(ids,pts):
     q=p-n*np.dot(p-c,n);maxmove=max(maxmove,float(np.linalg.norm(q-p)));o.data.vertices[i].co=q
  flat(o);uvfaces(o);o.data.materials.clear();o.data.materials.append(paint)
  changes[o.name]='parallel planar panel repair; geometric split normals; nonzero UV area'
hull=bpy.data.objects['Continuous angular welded hull'];flat(hull);hull.data.materials.clear();hull.data.materials.append(hullmat)
bpy.ops.object.select_all(action='DESELECT');hull.select_set(True);bpy.context.view_layer.objects.active=hull;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(30),island_margin=.018,area_weight=1);bpy.ops.object.mode_set(mode='OBJECT');hull.data.uv_layers.active.name='UV0_CS2'
changes[hull.name]='clear averaging around armor corners; dedicated 2048 normal atlas, reference side-cover rebake'
for o in parts:
 if o.name.startswith('Rack '):
  flat(o);uvfaces(o);o.data.materials.clear();o.data.materials.append(paint);changes[o.name]='remove failed baked edge fields, preserve physical webs, holes, returns and retainers'
# Four seated foot backfaces are inside the hull, never silhouette-bearing. Remove only these hidden triangles.
removed=0
for o in parts:
 if o.name.startswith('Rack retainer seated foot'):
  bm=bmesh.new();bm.from_mesh(o.data)
  hidden=[f for f in bm.faces if max(abs((o.matrix_world@v.co).x)for v in f.verts)<1.281]
  removed+=len(hidden);bmesh.ops.delete(bm,geom=hidden,context='FACES_ONLY');bm.to_mesh(o.data);bm.free()
# Rear collars and through-sleeves share ten segments, phase, and exact joined inner edge.
for o in parts:
 if o.name.startswith('Rear tube collar'):
  coords=[o.matrix_world@v.co for v in o.data.vertices];cx=(min(v.x for v in coords)+max(v.x for v in coords))/2;cz=(min(v.z for v in coords)+max(v.z for v in coords))/2
  vs=[(cx-r*math.cos(j*math.tau/10),y,cz+r*math.sin(j*math.tau/10))for y,r in [(-2.195,.153),(-2.225,.132)]for j in range(10)]
  me=bpy.data.meshes.new(o.name+' matched sleeve rim');me.from_pydata([o.matrix_world.inverted()@Vector(p)for p in vs],[],[(10+j,10+(j+1)%10,(j+1)%10,j)for j in range(10)]);me.update();o.data=me;me.materials.append(paint);uvfaces(o);flat(o);changes[o.name]='10-segment rim matching sleeve angular phase and inner endpoint; no alternating intersection'
for o in parts:
 if o.name.startswith('TOW dark inner sleeve'):
  points=[o.matrix_world@v.co for v in o.data.vertices];cx=(min(v.x for v in points)+max(v.x for v in points))/2;cz=(min(v.z for v in points)+max(v.z for v in points))/2;m=o.data.materials[0]
  vs=[(cx-.132*math.cos(j*math.tau/10),y,cz+.132*math.sin(j*math.tau/10))for y in [-2.225,-.325]for j in range(10)]
  me=bpy.data.meshes.new(o.name+' consistent open liner');me.from_pydata([o.matrix_world.inverted()@Vector(p)for p in vs],[],[(j,10+j,10+(j+1)%10,(j+1)%10)for j in range(10)]);me.update();o.data=me;me.materials.append(m);uvfaces(o)
  for p in me.polygons:p.use_smooth=True
  changes[o.name]='ten matching sides; exact shared rear rim edge; open front and rear'
for o in parts:
 if o.name.startswith('Receiver supported cradle'):
  world=[o.matrix_world@v.co for v in o.data.vertices];zmax=max(v.z for v in world)
  for vert,p in zip(o.data.vertices,world):
   if p.z>zmax-.012:p.z+=.020;vert.co=o.matrix_world.inverted()@p
  changes[o.name]='extend existing upper support 20 mm to receiver, preserving bottom attachment and weapon pose'
# Preserve previously approved wheel geometry exactly, including every instance.
for n,h in protected.items():assert signature(bpy.data.objects[n])==h,n
changes['shoulder_max_vertex_correction_m']=maxmove;changes['hidden_foot_triangles_removed']=removed
(O/'Work/REPAIR_LOG.json').write_text(json.dumps(changes,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/REPAIRED_GEOMETRY.blend'))
# Reuse the four existing reference-supported access covers at the exact same positions.
# A clean local high source avoids transferring the old wrinkled corner normal bake.
from mathutils.bvhtree import BVHTree
tree=BVHTree.FromPolygons([hull.matrix_world@v.co for v in hull.data.vertices],[tuple(p.vertices)for p in hull.data.polygons]);high=[]
base=hull.copy();base.data=hull.data.copy();s.collection.objects.link(base);base.name='HP R26 clean hull source';base.data.materials.clear();base.data.materials.append(paint);high.append(base)
def hpmesh(name,vs,fs):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();me.materials.append(paint);ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);high.append(ob);return ob
def side(sign,y,z):
 hit=tree.ray_cast(Vector((sign*3,y,z)),Vector((-sign,0,0)))[0];return hit.x if hit else None
for sign,y,z,w,h in [(-1,-.10,1.39,.86,.27),(-1,-1.85,1.40,1.42,.25),(1,-2.05,1.40,1.50,.29),(1,-.72,1.42,.38,.20)]:
 outline=[(y+dy,z+dz)for dy,dz in [(-w/2+.025,-h/2),(w/2-.025,-h/2),(w/2,-h/2+.025),(w/2,h/2-.025),(w/2-.025,h/2),(-w/2+.025,h/2),(-w/2,h/2-.025),(-w/2,-h/2+.025)]]
 vs=[(side(sign,yy,zz)+sign*d,yy,zz)for d in [0,.004]for yy,zz in outline];fs=[tuple(range(8,16))]+[(j,(j+1)%8,(j+1)%8+8,j+8)for j in range(8)];ob=hpmesh('HP R26 reference side access cover',vs,fs)
 bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(ob.data);bm.free();mod=ob.modifiers.new('Pressed panel edge','BEVEL');mod.width=.0015;mod.segments=3
 # Existing corner fasteners and single latch, same positions as R22 reference work.
 for dy,dz in [(-w*.40,-h*.29),(w*.40,-h*.29),(-w*.40,h*.29),(w*.40,h*.29)]:
  yy=y+dy;zz=z+dz;xx=side(sign,yy,zz);bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=1,location=(xx+sign*.004,yy,zz));b=bpy.context.object;b.name='HP R26 cover corner fastener';b.scale=(.003,.008,.008);high.append(b)
 yy=y+w*.28;zz=z+.035;xx=side(sign,yy,zz);bpy.ops.mesh.primitive_cube_add(size=1,location=(xx+sign*.005,yy,zz));b=bpy.context.object;b.name='HP R26 cover latch';b.scale=(.008,.07,.022);high.append(b)
for o in parts:o.hide_render=True
for o in high:o.hide_render=False;o.hide_set(False)
hull.hide_render=False
node=hullmat.node_tree.nodes.new('ShaderNodeTexImage');node.image=hullmaps['Normal'];hullmat.node_tree.nodes.active=node
s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=24;s.render.bake.cage_extrusion=.014;s.render.bake.max_ray_distance=.04
bpy.ops.object.select_all(action='DESELECT')
for o in high:o.select_set(True)
hull.select_set(True);bpy.context.view_layer.objects.active=hull;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');hullmaps['Normal'].save()
for o in high:bpy.data.objects.remove(o,do_unlink=True)
for o in parts:o.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/CORRECTED.blend'));print('REPAIRS_AND_BODY_BAKE_COMPLETE',changes,flush=True)
