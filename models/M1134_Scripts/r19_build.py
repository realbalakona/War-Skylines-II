import bpy,bmesh,math,json,hashlib,ast
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
for n in ['Work','Verification','PBR_Source','CS2_Import','Renders']:(O/n).mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/M1134_R18_EDITABLE_UNCHANGED.blend'));s=bpy.context.scene
s.unit_settings.system='METRIC';s.unit_settings.scale_length=1
protected=[o for o in s.objects if o.type=='MESH'and o.get('group')in ['Hull','Wheels']]
def sig():return hashlib.sha256(str([(o.name,[tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in l.data]for l in o.data.uv_layers],list(map(tuple,o.matrix_world)))for o in protected]).encode()).hexdigest()
baseline=sig();created=[];hi=[];savings={}
def material(name,c,rough,metal=0,coat=0,night=(0,0,0)):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Coat Weight'].default_value=coat;m['roughness']=rough;m['metallic']=metal;m['coat']=coat;m['base']=list(c);m['night']=list(night);return m
paint=material('R19 painted housing',(.37,.285,.155),.64)
paint_edge=material('R19 seal edge paint',(.21,.164,.09),.6)
steel=material('R19 phosphate steel',(.055,.064,.056),.46,.52)
rubber=material('R19 stock polymer',(.019,.022,.018),.77)
black=material('R19 optical seal',(.008,.010,.009),.78)
glass=material('R19 daylight lens reflector',(.34,.38,.39),.20,.78,.35,(.9,.86,.68))
amber=material('R19 daylight amber optic',(.53,.11,.004),.27,.05,.35,(1,.22,.008))
def mesh(name,vs,fs,mat,group,smooth=False,hp=False):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);s.collection.objects.link(o);me.materials.append(mat);o['group']=group
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 for p in me.polygons:p.use_smooth=smooth
 (hi if hp else created).append(o);return o
def uv_ring(o,n,k):
 uv=o.data.uv_layers.new(name='UV0_CS2')
 for p in o.data.polygons:
  ids=[o.data.loops[l].vertex_index for l in p.loop_indices];ii=[a%n for a in ids];seam=max(ii)-min(ii)>n/2
  for l,a in zip(p.loop_indices,ids):
   i=a%n;uv.data[l].uv=((n if seam and i==0 else i)/n,(a//n)/(k-1))
def rings(name,x,z,profile,n,mat,group='R19 Lamps',hp=False,sharp_rows=()):
 vs=[(x+r*math.cos(i*math.tau/n),y,z+r*math.sin(i*math.tau/n))for y,r in profile for i in range(n)]
 fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(len(profile)-1)for i in range(n)]
 o=mesh(name,vs,fs,mat,group,True,hp);uv_ring(o,n,len(profile))
 for e in o.data.edges:
  a,b=e.vertices
  if a//n==b//n and a//n in sharp_rows:e.use_edge_sharp=True
 return o
def tube(name,points,r,mat,n=6,group='R19 Lamps',hp=False):
 pts=[Vector(p)for p in points];vs=[]
 for j,p in enumerate(pts):
  tangent=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized();u=Vector((0,0,1)).cross(tangent).normalized()
  if u.length<.01:u=Vector((1,0,0))
  v=tangent.cross(u).normalized()
  vs.extend([tuple(p+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v))for i in range(n)])
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(len(pts)-1)for i in range(n)]
 o=mesh(name,vs,fs,mat,group,True,hp);uv_ring(o,n,len(pts));return o
def extrude(name,outline,width,mat,group,axis='X',hp=False,caps=True):
 n=len(outline);vs=[(a,b,c)if axis=='X'else(b,a,c)for a in [-width/2,width/2]for b,c in outline]
 fs=[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]
 if caps:fs+=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
 return mesh(name,vs,fs,mat,group,False,hp)
def hp_copy(o):
 p=o.copy();p.data=o.data.copy();s.collection.objects.link(p);p.name='HP '+o.name;hi.append(p);return p
def dome(name,x,z,y,r,depth,mat,n=16,hp=False):
 radial=12 if hp else 1;vs=[(x,y+depth,z)]
 for j in range(1,radial+1):
  rr=j/radial
  for i in range(n):
   a=i*math.tau/n;xx=rr*r*math.cos(a);zz=rr*r*math.sin(a)
   relief=0
   if hp:
    relief=(.000018*math.sin(xx*1500)if mat==glass else .000014*math.sin(rr*math.tau*30))*(1-rr**8)
   vs.append((x+xx,y+depth*(1-rr*rr)+relief,z+zz))
 fs=[(0,1+i,1+(i+1)%n)for i in range(n)]
 for j in range(radial-1):
  a=1+j*n;b=a+n;fs.extend([(a+i,b+i,b+(i+1)%n,a+(i+1)%n)for i in range(n)])
 o=mesh(name,vs,fs,mat,'R19 Lamps',True,hp);uv=o.data.uv_layers.new(name='UV0_CS2')
 for l in o.data.loops:
  p=o.data.vertices[l.vertex_index].co;uv.data[l.index].uv=((p.x-x)/(r*2)+.5,(p.z-z)/(r*2)+.5)
 return o
# Keep complete approved hull/wheels and the cleared roof. Replace only affected assemblies.
for o in list(s.objects):
 if o.type!='MESH':continue
 if o.get('group')in ['Lamp assemblies','M240B exterior']or o.name.startswith(('Cupola mount footplate','Cupola pedestal clevis','Mount lower transverse pivot','Receiver cradle pin','M240B short pintle')):bpy.data.objects.remove(o,do_unlink=True)
body=[]
for o in protected:
 if o.get('group')=='Hull':body.append(BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons]))
def surface(x,y):
 for attempt in range(12):
  hits=[b.ray_cast(Vector((x,y,8)),Vector((0,0,-1)))for b in body];hits=[h for h in hits if h[0]is not None]
  if hits:
   h=max(hits,key=lambda h:h[0].z);return h[0],h[1]
  x*=.98
 raise AssertionError((x,y))
guard_paths=[]
for sign,label in [(1,'R'),(-1,'L')]:
 x=sign*1.055;z=1.82
 # Rounded bowl, shoulder, thin front bezel. No box backing plate.
 low=rings(label+' main lamp bowl',x,z,[(2.675,.068),(2.81,.109),(2.86,.106),(2.862,.092)],16,paint,sharp_rows=(2,));
 hp=rings('HP '+label+' main bowl',x,z,[(2.675,.068),(2.69,.087),(2.73,.103),(2.78,.110),(2.81,.110),(2.845,.108),(2.856,.106),(2.862,.104),(2.862,.092)],64,paint,hp=True,sharp_rows=(8,))
 # Lens sits 6mm behind the bezel, convex glass-over-reflector opaque fallback.
 low=dome(label+' fluted headlamp lens',x,z,2.856,.092,.005,glass);hp=dome('HP '+label+' fluted lens',x,z,2.856,.092,.005,glass,64,True)
 ax=sign*1.235;az=1.978
 low=rings(label+' indicator shell',ax,az,[(2.63,.067),(2.755,.085)],16,paint_edge)
 hp=rings('HP '+label+' indicator shell',ax,az,[(2.63,.067),(2.65,.079),(2.72,.086),(2.75,.086),(2.755,.085)],64,paint_edge,hp=True)
 low=dome(label+' amber molded lens',ax,az,2.757,.080,.007,amber);hp=dome('HP '+label+' amber molded lens',ax,az,2.757,.080,.007,amber,64,True)
 # Shallow rounded hood: chamfered rectangular outline, lips and a recessed mouth.
 prof=[(-.065,-.018),(-.059,-.029),(.055,-.029),(.065,-.017),(.065,.017),(.053,.029),(-.053,.029),(-.065,.017)]
 vs=[(x+xx,y,1.962+zz)for y in [2.76,2.876]for xx,zz in prof]
 fs=[(i,(i+1)%8,(i+1)%8+8,i+8)for i in range(8)]+[tuple(range(8,16))]
 o=mesh(label+' rounded auxiliary hood',vs,fs,paint,'R19 Lamps',True);hp_copy(o)
 o=mesh(label+' auxiliary recessed apertures',[(x-.050,2.877,1.954),(x+.050,2.877,1.954),(x+.050,2.877,1.960),(x-.050,2.877,1.960)],[(0,1,2,3)],black,'R19 Lamps');hp_copy(o)
 # Bent support straps form one compact yoke behind the lamps, not tall sticks.
 for dx in [-.078,.078]:
  p=extrude(label+' lamp yoke cheek',[(2.69,1.72),(2.75,1.73),(2.75,1.83)],.018,paint,'R19 Lamps');p.location.x=x+dx;hp_copy(p)
 p=mesh(label+' sloped cluster mounting bed',[(x-.10,2.64,1.72),(x+.10,2.64,1.72),(x+.10,2.80,1.675),(x-.10,2.80,1.675)],[(0,1,2,3)],paint,'R19 Lamps');hp_copy(p)
 p=extrude(label+' indicator folded support',[(2.63,1.72),(2.69,1.72),(2.69,1.96)],.02,paint,'R19 Lamps');p.location.x=ax;hp_copy(p)
 # Continuous outboard guard, with all centerline points outside optical volumes.
 a,an=surface(sign*1.225,3.34);a+=an*.016;c,cn=surface(sign*1.12,2.11);c+=cn*.016
 points=[a,Vector((sign*1.46,2.98,2.005)),Vector((sign*1.47,2.85,2.047)),c]
 low=tube(label+' swept lamp guard',points,.017,paint,6);hp=tube('HP '+label+' guard',points,.017,paint,24,hp=True)
 guard_paths.append({'side':label,'points':[list(p)for p in points],'radius':.017})
 for pos,normal in [(a,an),(c,cn)]:
  u=Vector((1,0,0));v=normal.cross(u).normalized();u=v.cross(normal).normalized();corners=[pos+u*du+v*dv for du,dv in [(-.032,-.045),(.032,-.045),(.032,.045),(-.032,.045)]]
  vs=[tuple(p-normal*.017)for p in corners]+[tuple(p-normal*.007)for p in corners];p=mesh(label+' guard welded shoe',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],paint,'R19 Lamps');hp_copy(p)
# M240B local external shapes, 1.232m tip-to-butt, coherent receiver/heat shield proportions.
rot=Matrix.Rotation(math.radians(10),4,'X');gun_origin=Vector((.93,.39,2.58));gun=[];gunhi=[]
def gunpart(o):gun.append(o);return o
def gprism(name,p,w,mat):return gunpart(extrude(name,p,w,mat,'R19 M240B'))
gprism('M240B receiver stepped exterior',[(-.16,-.030),(.225,-.030),(.26,-.008),(.26,.044),(.18,.063),(-.14,.063),(-.16,.044)],.072,steel)
gprism('M240B shaped fixed stock',[(-.432,-.078),(-.432,.018),(-.394,-.003),(-.33,-.012),(-.16,.018),(-.16,-.018),(-.32,-.056),(-.395,-.087)],.049,rubber)
gprism('M240B pistol grip',[(-.04,-.032),(.004,-.032),(-.010,-.122),(-.041,-.126)],.028,rubber)
# Rounded perforated heat shield cross-section, flat only at its underside.
cross=[(.038*math.cos(a),.018+.038*math.sin(a))for a in np.linspace(0,math.pi,7)]+[(-.034,-.018),(.034,-.018)]
n=len(cross);vs=[(x,y,z)for y in [.25,.515]for x,z in cross];fs=[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]
shield=gunpart(mesh('M240B rounded heat shield',vs,fs,steel,'R19 M240B',True))
# High-detail shell with photographed two rows of shallow perforation relief.
vs=[];fs=[];ny,na=100,48
for j in range(ny+1):
 y=.25+.265*j/ny
 for i in range(na+1):
  a=math.pi*i/na;d=min((((y-(.278+k*.022))/.006)**2+((a-row)/.14)**2)for k in range(10)for row in [.57,2.57]);r=.038-.0018*max(0,min(1,(1-d)*4));vs.append((r*math.cos(a),y,.018+r*math.sin(a)))
for j in range(ny):
 for i in range(na):
  a=j*(na+1)+i;fs.append((a,a+1,a+na+2,a+na+1))
hp=mesh('HP M240B perforated shield',vs,fs,steel,'HP',True,True);gunhi.append(hp)
holemat=material('HP dark heat-shield perforations',(.006,.008,.006),.85);hp.data.materials.append(holemat)
for p in hp.data.polygons:
 q=p.center if False else sum((hp.data.vertices[i].co for i in p.vertices),Vector())/len(p.vertices);a=math.atan2(q.z-.018,q.x);d=min((((q.y-(.278+k*.022))/.006)**2+((a-row)/.14)**2)for k in range(10)for row in [.57,2.57]);p.material_index=1 if d<.7 else 0
for name,pts,r,mat,n in [('M240B barrel',[(0,.49,.022),(0,.765,.022)],.0105,steel,6),('M240B flash suppressor',[(0,.765,.022),(0,.80,.022)],.015,steel,6),('M240B lower gas cylinder',[(0,.20,-.028),(0,.59,-.028)],.010,steel,5),('M240B carrying handle',[(-.028,.20,.065),(-.045,.245,.111),(-.045,.33,.111)],.009,rubber,4)]:gunpart(tube(name,pts,r,mat,n,'R19 M240B'))
gprism('M240B front sight tower',[(.686,.028),(.702,.028),(.700,.075),(.691,.075)],.012,steel)
for o in gun:
 if o!=shield:gunhi.append(hp_copy(o))
# Receiver's major exterior relief is local high-detail source and baked, no added silhouette blocks.
receiver=gun[0];hp_receiver=gunhi[1]if False else next(o for o in gunhi if 'receiver stepped'in o.name)
for side in [-1,1]:
 for yy,zz in [(-.11,-.010),(.19,-.010),(-.11,.043),(.19,.043)]:
  p=tube('HP receiver exterior fastener',[(side*.036,yy,zz),(side*.038,yy,zz)],.0025,steel,8,'HP',True);gunhi.append(p)
 p=extrude('HP receiver cover boundary',[(-.12,-.017),(.19,-.017),(.19,.045),(-.12,.045)],.002,steel,'HP',hp=True);p.location.x=side*.037;gunhi.append(p)
for o in gun+gunhi:
 for v in o.data.vertices:v.co=rot@(v.co+o.location)+gun_origin
 o.location=(0,0,0)
# Compact mount attached to forward receiver and solid cupola rim.
for x in [.891,.969]:
 o=extrude('M240B cupola cradle cheek',[(.47,2.32),(.64,2.32),(.63,2.425),(.53,2.445)],.022,paint,'R19 Gun mount');o.location.x=x;hp_copy(o)
for name,pts,r,n in [('M240B lower rim pivot',[(.87,.575,2.40),(.99,.575,2.40)],.027,6),('M240B mount pintle',[(.93,.575,2.42),(.93,.575,2.56)],.026,6)]:hp_copy(tube(name,pts,r,paint,n,'R19 Gun mount'))
p=extrude('M240B cupola rim mounting flange',[(.455,2.30),(.67,2.30),(.67,2.325),(.455,2.325)],.20,paint,'R19 Gun mount');p.location.x=.93;hp_copy(p)
# Every low part has a corresponding high-detail source for actual selected-to-active baking.
covered={o.name.removeprefix('HP ')for o in hi}
for o in created:
 if o in gun or o.name in covered:continue
 if o.name.startswith(('R main lamp','L main lamp','R fluted','L fluted','R indicator shell','L indicator shell','R amber','L amber','R swept','L swept')):continue
 if not any(h.name=='HP '+o.name for h in hi):hp_copy(o)
# Budget reductions are confined to obscured/support components, never hull/wheels.
def tri(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
for o in list(s.objects):
 if o.type!='MESH'or o in protected or o in created or o in hi:continue
 before=tri(o)
 if o.name.startswith('Cupola structural mullion'):
  bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();center=o.data.vertices[0].co;faces=list(bm.faces);keep=max(faces,key=lambda f:f.calc_center_median().xy.length);bmesh.ops.delete(bm,geom=[f for f in faces if f!=keep],context='FACES');bm.to_mesh(o.data);bm.free()
 elif o.name.startswith('Rear mud flap'):
  bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();keep=max(bm.faces,key=lambda f:f.calc_area());bmesh.ops.delete(bm,geom=[f for f in bm.faces if f!=keep],context='FACES');bm.to_mesh(o.data);bm.free()
 else:
  bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();drop=[]
  if o.name.startswith(('Axle beam','Flat hull belly','Rear tail lamp','Antenna foot')):drop=[f for f in bm.faces if f.normal.z>.9 or f.normal.z<-.9]
  if o.name.startswith('Rack lower attachment bracket'):
   side=1 if sum(v.co.x for v in o.data.vertices)>0 else -1;drop=[f for f in bm.faces if f.normal.x*side<-.9]
  if drop:bmesh.ops.delete(bm,geom=drop,context='FACES')
  bmesh.ops.dissolve_limit(bm,angle_limit=.002,verts=list(bm.verts),edges=list(bm.edges),use_dissolve_boundaries=False,delimit={'UV','MATERIAL','NORMAL'});bm.to_mesh(o.data);bm.free()
 after=tri(o)
 if before!=after:savings[o.name]=before-after
assert sig()==baseline
# Selective reductions of obscured tubes/discs; no collapse modifier on the vehicle.
def reduce_rod(o,n,card=False):
 pts=[o.matrix_world@v.co for v in o.data.vertices];center=sum(pts,Vector())/len(pts);a=np.array([tuple(p-center)for p in pts]);vals,vec=np.linalg.eigh(a.T@a);axis=Vector(vec[:,-1]);t=[(p-center).dot(axis)for p in pts];r=max(((p-center)-axis*(p-center).dot(axis)).length for p in pts);mat=o.data.materials[0];name=o.name;group=o.get('group','Other');before=tri(o)
 bpy.data.objects.remove(o,do_unlink=True)
 if card:
  u=axis.cross(Vector((1,0,0))).normalized();p=center+axis*min(t);q=center+axis*max(t);pnew=mesh(name,[tuple(p-u*r),tuple(p+u*r),tuple(q+u*r),tuple(q-u*r)],[(0,1,2,3)],mat,group)
 else:pnew=tube(name,[center+axis*min(t),center+axis*max(t)],r,mat,n,group)
 # Keep the original sampled atlas region for inherited material consistency.
 if not pnew.data.uv_layers:pnew.data.uv_layers.new(name='UV0_CS2')
 for l in pnew.data.uv_layers.active.data:l.uv=(.25,.25)
 created.remove(pnew);savings[name]=savings.get(name,0)+before-tri(pnew)
for o in list(s.objects):
 if o.type!='MESH'or o in protected or o in created or o in hi:continue
 if o.name.startswith('Visible suspension strut'):reduce_rod(o,0,True)
 elif o.name.startswith('Towing shackle'):reduce_rod(o,3)
 elif o.name.startswith('Rear tube collar'):reduce_rod(o,8)
 elif o.name.startswith('Antenna foot'):reduce_rod(o,4)
 elif o.name.startswith('TOW dark inner sleeve'):reduce_rod(o,6)
 elif o.name.startswith(('Tube interior shaded cap','Sight covered face','Sight lower dark window')):
  before=tri(o);me=o.data;pts=[v.co.copy()for v in me.vertices];center=sum(pts,Vector())/len(pts);a=np.array([tuple(p-center)for p in pts]);val,vec=np.linalg.eigh(a.T@a);u=Vector(vec[:,2]);v=Vector(vec[:,1]);order=sorted(range(len(pts)),key=lambda k:math.atan2((pts[k]-center).dot(v),(pts[k]-center).dot(u)));ids=[order[round(i*len(order)/8)%len(order)]for i in range(8)];old_uv={l.vertex_index:tuple(me.uv_layers.active.data[l.index].uv)for l in me.loops}if me.uv_layers.active else{};mat=me.materials[0];name=o.name;group=o.get('group');bpy.data.objects.remove(o,do_unlink=True);p=mesh(name,[tuple(pts[i])for i in ids],[tuple(range(8))],mat,group);uv=p.data.uv_layers.new(name='UV0_CS2')
  for l in p.data.loops:uv.data[l.index].uv=old_uv.get(ids[l.vertex_index],(.25,.25))
  created.remove(p);savings[name]=savings.get(name,0)+before-tri(p)
assert sig()==baseline
for o in hi:o.hide_render=True;o.hide_set(True);o['high_detail_source']=True
counts={}
for o in s.objects:
 if o.type=='MESH'and o not in hi:counts[o.get('group','Other')]=counts.get(o.get('group','Other'),0)+tri(o)
audit={'triangles':sum(counts.values()),'groups':counts,'protected_exact_match':sig()==baseline,'protected_sha256':baseline,'savings':savings,'guard_paths':guard_paths,'new_low_objects':[o.name for o in created],'high_source_objects':[o.name for o in hi]}
(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2));print('R19 COUNT',sum(counts.values()),counts,flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/Geometry_High_Source.blend'))

