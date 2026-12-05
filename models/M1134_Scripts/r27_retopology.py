import bpy,bmesh,json,math,ast
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_PRIMARY_CONSTRUCTION.blend'));s=bpy.context.scene
hp=bpy.data.collections.new('R27_HIGH_DETAIL_DO_NOT_EXPORT');s.collection.children.link(hp);ledger=[]
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def save_source(o):
 hi=o.copy();hi.data=o.data.copy();hp.objects.link(hi);hi.name='HP R27 '+o.name;hi.hide_render=True;hi.hide_set(True);hi['high_detail_source']=True;hi['R27_target']=o.name;o['R27_rebake']=True;o['R27_source']=hi.name;return hi
def reset(o,vs,fs,reason):
 n=count(o);save_source(o);mats=list(o.data.materials);T=o.matrix_world.copy();me=bpy.data.meshes.new(o.name+' controlled retopology');me.from_pydata([T.inverted()@Vector(p)for p in vs],[],fs);me.update()
 for m in mats:me.materials.append(m)
 o.data=me
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();ledger.append({'name':o.name,'before':n,'after':count(o),'reason':reason})
for im in bpy.data.images:
 if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB'
 elif any(k in im.name for k in ['Normal','MaskMap','Roughness','Metallic','ControlMask']):im.colorspace_settings.name='Non-Color'
# Keep complete curved housing profiles. Reduce circumferential oversampling only.
for side in ['L','R']:
 o=bpy.data.objects[side+' rounded headlamp bowl'];p=[o.matrix_world@v.co for v in o.data.vertices];vs=[p[0]];n=12
 for row in range(4):
  ring=p[1+20*row:1+20*(row+1)];c=sum(ring,Vector())/20;u=ring[0]-c;v=((ring[1]-c)-u*math.cos(math.tau/20))/math.sin(math.tau/20)
  vs.extend(c+u*math.cos(j*math.tau/n)+v*math.sin(j*math.tau/n)for j in range(n))
 fs=[(0,1+j,1+(j+1)%n)for j in range(n)]+[(1+q*n+j,1+(q+1)*n+j,1+(q+1)*n+(j+1)%n,1+q*n+(j+1)%n)for q in range(3)for j in range(n)]
 reset(o,vs,fs,'20 to 12 housing sectors; complete bowl and bezel profiles retained; source preserved for normal transfer')
 for f in o.data.polygons:f.use_smooth=True
 o=bpy.data.objects[side+' D shaped indicator frame'];p=[o.matrix_world@v.co for v in o.data.vertices];ids=[0,2,4,6,8,10,12,14,16,18,19,20]
 rings=[0,2,3]if len(p)>=84 else[0,1,2]
 vs=[p[row*21+i]for row in rings for i in ids];n=len(ids);fs=[(q*n+j,(q+1)*n+j,(q+1)*n+(j+1)%n,q*n+(j+1)%n)for q in range(2)for j in range(n)]+[tuple(reversed(range(n)))]
 reset(o,vs,fs,'preserve D-shaped corners, rear depth, aperture and front lip; remove duplicate outer axial course')
 for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
# Principal weapon profiles retain every longitudinal section. Tiny chamfers become a bake.
G=Matrix.Translation((.58,.28,0))@Matrix.Rotation(math.radians(20),4,'Z')@Matrix.Translation((-.58,-.28,0));T=G@Matrix.Translation((.93,.39,2.70))@Matrix.Rotation(math.radians(10),4,'X')
for name,sections in [('M240B shaped lower receiver',[(-.16,.075,-.030,.038),(.18,.075,-.030,.038),(.25,.066,-.020,.036)]),('M240B separate top feed cover',[(-.145,.075,.039,.075),(.16,.070,.039,.070),(.218,.063,.037,.052)]),('M240B contoured fixed stock',[(-.432,.056,-.135,.003),(-.408,.059,-.129,.005),(-.35,.046,-.083,-.014),(-.27,.036,-.040,-.011),(-.16,.040,-.021,.017)])]:
 o=bpy.data.objects[name];vs=[T@Vector((x,y,z))for y,w,lo,hi in sections for x,z in [(-w/2,lo),(w/2,lo),(w/2,hi),(-w/2,hi)]];fs=[(q*4+j,q*4+(j+1)%4,(q+1)*4+(j+1)%4,(q+1)*4+j)for q in range(len(sections)-1)for j in range(4)]+[tuple(reversed(range(4))),tuple(range((len(sections)-1)*4,len(sections)*4))]
 reset(o,vs,fs,'unchanged longitudinal silhouette stations; sub-centimeter edge chamfers moved to retained high source')
# The carrier plate closes each smoke tube at the rear. Hidden internal base rings
# use four corners; visible outer muzzles and annular lips retain eight sectors.
for o in list(s.objects):
 if not o.name.startswith('R27 smoke bank')or'tube'not in o.name:continue
 c=Vector(o['lathe_center']);axis=Vector(o['lathe_axis']).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u)
 vs=[c+axis*d+r*(math.cos(j*math.tau/n)*u+math.sin(j*math.tau/n)*v)for d,r,n in [(-.004,.042,4),(.235,.042,8),(.235,.038,8),(-.004,.038,4)]for j in range(n)];fs=[]
 for i in range(4):
  a=i;b=(i+1)%4;k=4+2*i;l=4+(2*i+1)%8;m=4+(2*i+2)%8;fs.extend([(a,b,l),(a,l,k),(b,m,l)])
 fs +=[(4+i,4+(i+1)%8,12+(i+1)%8,12+i)for i in range(8)]
 for i in range(4):
  a=20+i;b=20+(i+1)%4;k=12+2*i;l=12+(2*i+1)%8;m=12+(2*i+2)%8;fs.extend([(a,l,b),(a,k,l),(b,l,m)])
 reset(o,vs,fs,'retain true octagonal muzzle wall; rear liner terminates at actual carrier, simplified hidden base loops')
 for p in o.data.polygons:
  p.use_smooth=p.index<12 or p.index>=20
  if p.index>=20:p.material_index=min(1,len(o.data.materials)-1)
# Merge planar web cells and dissolve only coplanar internal edges and collinear
# straight boundaries. Circular opening boundaries cannot pass this angular test.
for sign in [-1,1]:
 for row in [0,1]:
  obs=[o for o in s.objects if o.name.startswith(f'R27 rack {sign} row {row} circular cell')];n=sum(count(o)for o in obs)
  bpy.ops.object.select_all(action='DESELECT')
  for o in obs:o.select_set(True)
  bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.object;o.name=f'R27 rack {sign} row {row} continuous perforated web';save_source(o)
  bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000001);bmesh.ops.dissolve_limit(bm,angle_limit=.00001,verts=list(bm.verts),edges=list(bm.edges),use_dissolve_boundaries=True);bm.to_mesh(o.data);bm.free();ledger.append({'name':o.name,'before':n,'after':count(o),'reason':'merge shared planar cells; preserve all hole edges'})
total=sum(count(o)for o in s.objects if o.type=='MESH'and not o.get('high_detail_source'));(O/'Work/MANUAL_RETOPOLOGY.json').write_text(json.dumps({'total':total,'objects':ledger},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_RETOPOLOGY.blend'));print('MANUAL_RETOPOLOGY',total,'saved',8163-total,flush=True)
