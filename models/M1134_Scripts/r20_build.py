import bpy,bmesh,math,json,hashlib,shutil
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';A=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/R19_UNCHANGED.blend'));s=bpy.context.scene;created=[];preserved=[]
def signature():
 return {o.name:hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in a.data]for a in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest()for o in s.objects if o.type=='MESH'and o.get('group')in ['Hull','Wheels']}
baseline=signature()
for o in list(s.objects):
 if o.type in ['CAMERA','LIGHT']or o.get('high_detail_source'):bpy.data.objects.remove(o,do_unlink=True)
def mat(name,color,rough=.64,metal=0,coat=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Coat Weight'].default_value=coat;m['base']=list(color);m['roughness']=rough;m['metallic']=metal;m['coat']=coat;return m
paint=mat('R20 tan manufactured paint',(.37,.285,.155));seal=mat('R20 rubber seals',(.014,.018,.015),.76);steel=mat('R20 phosphate metal',(.085,.095,.085),.49,.55);poly=mat('R20 stock polymer',(.024,.028,.023),.76);glass=mat('R20 recessed vision optics',(.028,.035,.032),.19,0,.3);inside=mat('R20 inner vision backing',(.46,.455,.40),.75);black=mat('R20 interior shadow',(.008,.011,.009),.87)
def mesh(name,vs,fs,m,group,smooth=False):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(v)for v in vs],[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();o=bpy.data.objects.new(name,me);s.collection.objects.link(o);me.materials.append(m);o['group']=group
 for p in me.polygons:p.use_smooth=smooth
 created.append(o);return o
def prism(name,profile,width,m,group,x=0):
 n=len(profile);vs=[(x+dx,y,z)for dx in [-width/2,width/2]for y,z in profile];fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)];return mesh(name,vs,fs,m,group)
def tube(name,points,r,m,group,n=8):
 points=[Vector(p)for p in points];vs=[]
 for j,p in enumerate(points):
  axis=(points[min(j+1,len(points)-1)]-points[max(j-1,0)]).normalized();u=Vector((0,0,1)).cross(axis).normalized()
  if u.length<.01:u=Vector((1,0,0))
  v=axis.cross(u).normalized();vs.extend(p+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for i in range(n))
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(len(points)-1)for i in range(n)];return mesh(name,vs,fs,m,group,True)
def lathe(name,center,axis,profile,m,group,n=24):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1))).normalized()
 if u.length<.01:u=Vector((1,0,0))
 v=axis.cross(u).normalized();c=Vector(center);vs=[c+axis*d+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for d,r in profile for i in range(n)];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(len(profile)-1)for i in range(n)];o=mesh(name,vs,fs,m,group,True)
 if group in ['R20 Cupola','R20 Mount']:
  for e in o.data.edges:
   if e.vertices[0]//n==e.vertices[1]//n:e.use_edge_sharp=True
 return o
def annulus(name,cx,cy,ro,ri,z0,z1,m,n=24):return lathe(name,(cx,cy,0),(0,0,1),[(z0,ro),(z1,ro),(z1,ri),(z0,ri)]+([]if name.startswith('Fixed')else[(z0,ro)]),m,'R20 Cupola',n)
def box(name,c,scale,m,group):
 x,y,z=c;a,b,d=[t/2 for t in scale];return mesh(name,[(x+i*a,y+j*b,z+k*d)for i,j,k in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,group)
def transfer_planar_uv(o,source):
 uv=source.data.uv_layers.active;pts=np.array([[source.data.vertices[l.vertex_index].co.x,source.data.vertices[l.vertex_index].co.z,1]for l in source.data.loops]);q=np.array([tuple(v.uv)for v in uv.data]);coef=np.linalg.lstsq(pts,q,rcond=None)[0];a=o.data.uv_layers.new(name='UV0_CS2')
 for l in o.data.loops:
  p=o.data.vertices[l.vertex_index].co;a.data[l.index].uv=tuple(np.array([p.x,p.z,1])@coef)
def discard(o):
 if o in created:created.remove(o)
 bpy.data.objects.remove(o,do_unlink=True)
# Restore the earlier launcher mesh/UVs before assessing its appearance.
oldlauncher={o.name:o for o in s.objects if o.type=='MESH'and o.get('group')=='Launcher'}
with bpy.data.libraries.load(str(O/'Backup/R18_APPROVED_LAUNCHER_SOURCE.blend'),link=False)as(src,dst):dst.objects=list(oldlauncher)
restored=[]
for name,ob in zip(oldlauncher,dst.objects):
 old=oldlauncher[name];ob.name='RESTORE '+name;s.collection.objects.link(ob);discard(old);ob.name=name;restored.append(name)
bpy.context.view_layer.update()
enclosure=bpy.data.objects['ETS pitched twin enclosure'];enclosure.data.materials.append(paint)
roof_faces=[]
for p in enclosure.data.polygons:
 if (enclosure.matrix_world.to_3x3()@p.normal).z>.8:p.material_index=len(enclosure.data.materials)-1;roof_faces.append(p.index)
for name in ['TOW dark inner sleeve','TOW dark inner sleeve.001','Tube interior shaded cap','Tube interior shaded cap.001']:
 o=bpy.data.objects[name];o.data.materials.clear();o.data.materials.append(black)
# Replace only the small circular receiver faces; retain launcher casing, elevation and pedestal.
round_repairs=[]
for name in ['TOW tube mouth','TOW tube mouth.001']:
 old=bpy.data.objects[name];pose_file=O/'LAUNCHER_TRANSFORM_REPAIR.json';approved_matrix=Matrix(json.loads(pose_file.read_text())['matrices'][name])if pose_file.exists()else old.matrix_world.copy();p=np.array([tuple(approved_matrix@v.co)for v in old.data.vertices]);c=p.mean(axis=0);val,vec=np.linalg.eigh((p-c).T@(p-c));axis=vec[:,0];axis*=1 if axis[1]>0 else-1;dist=(p-c)@axis;rad=np.linalg.norm(p-c-dist[:,None]*axis,axis=1);lo,hi=float(dist.min()),float(dist.max());radius=float(rad.max());discard(old)
 o=lathe(name,c,axis,[(lo,radius),(hi,radius),(hi,radius*.80)],paint,'Launcher',18);round_repairs.append({'name':name,'radius_m':radius,'axis':list(axis),'depth_m':hi-lo})
# R19's optical artwork is retained. Denser casings are built around the same physical lenses.
for side,sign in [('R',1),('L',-1)]:
 oldlens=bpy.data.objects[side+' fluted headlamp lens'];oldamber=bpy.data.objects[side+' amber molded lens'];lmat=oldlens.data.materials[0];amat=oldamber.data.materials[0]
 # Preserve both lens materials and their atlas transforms before replacing the silhouette.
 cx=sign*1.055;z=1.82;N=32;vs=[(cx,2.861,z)]+[(cx+.092*math.cos(i*math.tau/N),2.856,z+.092*math.sin(i*math.tau/N))for i in range(N)]
 lens=mesh(side+' retained R19 reflector lens',vs,[(0,1+i,1+(i+1)%N)for i in range(N)],lmat,'R20 Lens',True);transfer_planar_uv(lens,oldlens);preserved.append(lens.name)
 # D-shaped indicator: curved upper housing and a reference-supported straight lower frame.
 ax=sign*1.235;az=1.978;outline=[(.083*math.cos(a),.083*math.sin(a))for a in np.linspace(-math.pi/6,7*math.pi/6,19)];outline+=[(-.0719,-.058),(.0719,-.058)];n=len(outline)
 vs=[(ax+xx*.88,2.758+.004*(1-(xx*xx+zz*zz)/.083**2),az+zz*.88)for xx,zz in outline];vs=[(ax,2.764,az)]+vs;amber=mesh(side+' D profile amber optic',vs,[(0,1+i,1+(i+1)%n)for i in range(n)],amat,'R20 Lens',True);transfer_planar_uv(amber,oldamber);preserved.append(amber.name)
 vs=[(ax+xx*f,y,az+zz*f)for y,f in [(2.638,.93),(2.746,1),(2.758,1),(2.758,.88)]for xx,zz in outline];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(3)for i in range(n)]+[tuple(reversed(range(n)))];mesh(side+' D shaped indicator frame',vs,fs,paint,'R20 Lights',True)
 for o in list(s.objects):
  if o.type=='MESH'and o.get('group')=='R19 Lamps'and o.name.startswith(side+' '):discard(o)
# Main lamps, compact U-carriers, shallow hooded upper lights and auxiliary side markers.
body=[BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons])for o in s.objects if o.type=='MESH'and o.get('group')=='Hull']
def hull(x,y):
 hits=[b.ray_cast(Vector((x,y,6)),Vector((0,0,-1)))[0]for b in body];return max(p.z for p in hits if p is not None)
def guard_foot(x,y):
 for attempt in range(30):
  try:
   for dx,dy in [(-.04,-.04),(.04,-.04),(.04,.04),(-.04,.04)]:hull(x+dx,y+dy)
   return Vector((x,y,hull(x,y)+.014))
  except ValueError:x*=.97
 raise AssertionError(('guard foot outside hull',x,y))
for side,sign in [('R',1),('L',-1)]:
 x=sign*1.055;ax=sign*1.235
 n=24;profile=[(2.69,.075),(2.79,.109),(2.86,.106),(2.862,.092)];vs=[(x,2.667,1.82)]+[(x+r*math.cos(i*math.tau/n),y,1.82+r*math.sin(i*math.tau/n))for y,r in profile for i in range(n)];fs=[(0,i+1,(i+1)%n+1)for i in range(n)]+[(1+j*n+i,1+(j+1)*n+i,1+(j+1)*n+(i+1)%n,1+j*n+(i+1)%n)for j in range(3)for i in range(n)];mesh(side+' rounded headlamp bowl',vs,fs,paint,'R20 Lights',True)
 # Deep yoke sides end at the side pivot, and join a bent cross-foot; there are no tapered pylons.
 base=hull(x,2.74)+.005
 for dx in [-.097,.097]:
  prism(side+' pressed yoke side',[(2.69,base),(2.79,base),(2.79,1.805),(2.78,1.832),(2.75,1.845),(2.72,1.832),(2.71,1.79),(2.69,1.79)],.014,paint,'R20 Lights',x+dx)
 foot=box(side+' yoke joined foot',(x,2.74,base+.007),(.208,.098,.014),paint,'R20 Lights')
 for v in foot.data.vertices:v.co.z=hull(v.co.x,v.co.y)+(.001 if v.index<4 else .015)
 for o in created:
  if o.name.startswith(side+' pressed yoke side'):
   for v in o.data.vertices:
    if v.co.z<base+.002:v.co.z=hull(v.co.x,v.co.y)+.012
 lathe(side+' visible headlamp side pivot',(x+sign*.102,2.767,1.815),(sign,0,0),[(0,.024),(.008,.024)],paint,'R20 Lights',10)
 # The indicator is carried on a folded backing web attached to the shared yoke, not a tall triangle.
 p=[(x+sign*.05,1.79),(ax+sign*.015,1.79),(ax+sign*.015,1.97),(ax-sign*.04,1.97),(x+sign*.05,1.84)];n=len(p);vs=[(xx,y,zz)for y in [2.650,2.662]for xx,zz in p];fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)];mesh(side+' indicator folded back carrier',vs,fs,paint,'R20 Lights')
 # Compact rounded-rectangle upper housing, molded lip, and lower recessed aperture.
 p=[(-.060,-.020),(-.050,-.028),(.050,-.028),(.061,-.018),(.061,.016),(.048,.027),(-.048,.027),(-.060,.017)];n=len(p)
 vs=[(x+xx,y,1.962+zz)for y,f in [(2.765,1),(2.86,1),(2.877,.92)]for xx,zz in [(a*f,b*f)for a,b in p]]
 fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(2)for i in range(n)]+[tuple(range(2*n,3*n))];mesh(side+' rounded blackout upper housing',vs,fs,paint,'R20 Lights',True)
 box(side+' blackout recessed upper slit',(x,2.879,1.965),(.094,.002,.0045),black,'R20 Lights');box(side+' blackout lower apertures',(x,2.879,1.947),(.065,.002,.008),black,'R20 Lights')
 # Small side marker seen below/outboard in PP056/098. Its lens is a shallow vertical dome.
 marker=box(side+' side marker mounting housing',(sign*1.265,2.81,1.75),(.078,.056,.074),paint,'R20 Lights');ambermat=mat('R20 side amber lens '+side,(.43,.078,.003),.27,0,.3);lathe(side+' side marker optic',(sign*1.265,2.84,1.75),(0,1,0),[(0,.023),(.004,.021)],ambermat,'R20 Lights',10)
 mesh(side+' side marker amber face',[(sign*1.265,2.845,1.75)]+[(sign*1.265+.021*math.cos(i*math.tau/10),2.844,1.75+.021*math.sin(i*math.tau/10))for i in range(10)],[(0,i+1,(i+1)%10+1)for i in range(10)],ambermat,'R20 Lights',True)
 marker_rot=Matrix.Rotation(-sign*math.pi/2,4,'Z');marker_center=Vector((sign*1.265,2.81,1.75))
 for o in created:
  if o.name.startswith(side+' side marker'):
   for v in o.data.vertices:v.co=marker_rot@(v.co-marker_center)+marker_center
 # Continuous bent guard with rounded joints and both feet ray-fitted to the sloped hull.
 a=guard_foot(sign*1.20,3.22);c=guard_foot(sign*1.16,2.17);pts=[a,Vector((sign*1.43,2.84,2.025)),Vector((sign*1.445,2.80,2.038)),Vector((sign*1.435,2.76,2.038)),c];tube(side+' continuous formed lamp guard',pts,.0165,paint,'R20 Lights',7)
 for j,p in enumerate([a,c]):
  vs=[(p.x+dx,p.y+dy,hull(p.x+dx,p.y+dy)+dz)for dz in [.001,.011]for dx,dy in [(-.031,-.035),(.031,-.035),(.031,.035),(-.031,.035)]];mesh(side+' guard welded foot '+str(j),vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],paint,'R20 Lights')
# Remove the old tray/cupola, closed generic lid, mount and gun; retain the approved shield bake.
shield=bpy.data.objects['M240B rounded heat shield'];shield.data=shield.data.copy()
for v in shield.data.vertices:v.co.z+=.12
shield['group']='R20 Gun';preserved.append(shield.name)
for o in list(s.objects):
 if o==shield or o in created:continue
 if o.type=='MESH'and (o.get('group')in ['M240 mount','R19 Gun mount','R19 M240B']or o.name=='Roof hatch armored lid'or o.name.startswith('Commander hatch handle')):discard(o)
cx,cy=.58,.28
annulus('Fixed cupola lower bearing seat',cx,cy,.452,.384,2.133,2.18,paint,12)
for j in range(8):
 a=j*math.tau/8;u=Vector((-math.sin(a),math.cos(a),0));normal=Vector((math.cos(a),math.sin(a),0));center=Vector((cx,cy,2.27));outer=[(-.171,-.09),(.171,-.09),(.171,.09),(-.171,.09)];hole=[(-.128,-.054),(.128,-.054),(.128,.054),(-.128,.054)]
 vs=[center+u*x+Vector((0,0,z))+normal*r for r,points in [(.414,outer),(.414,hole),(.391,hole),(.384,outer)]for x,z in points];fs=[(i,(i+1)%4,4+(i+1)%4,4+i)for i in range(4)]+[(4+i,4+(i+1)%4,8+(i+1)%4,8+i)for i in range(4)]+[(12+i,12+(i+1)%4,8+(i+1)%4,8+i)for i in range(4)];mesh('Fixed vision housing '+str(j),vs,fs,paint,'R20 Cupola')
 mesh('Recessed external vision prism '+str(j),[center+u*x+Vector((0,0,z))+normal*.390 for x,z in hole],[(0,1,2,3)],glass,'R20 Cupola');mesh('Interior vision cover '+str(j),[center+u*x+Vector((0,0,z))+normal*.373 for x,z in [(-.13,-.07),(.13,-.07),(.13,.07),(-.13,.07)]],[(3,2,1,0)],inside,'R20 Cupola')
annulus('Rotating substantial cupola upper rim',cx,cy,.472,.383,2.357,2.407,paint,24)
mesh('Cupola visible inner shadow backing',[(cx,cy,2.137)]+[(cx+.377*math.cos(i*math.tau/16),cy+.377*math.sin(i*math.tau/16),2.137)for i in range(16)],[(0,i+1,(i+1)%16+1)for i in range(16)],black,'R20 Cupola')
# Documented open pose, PP008/016: raised D-oval cover, separate rim seat, hinge and handle.
outline=[(.412*math.cos(a),.468*math.sin(a))for a in np.linspace(-.72,math.pi+.72,23)];n=len(outline);lidrot=Matrix.Rotation(math.radians(100),4,'X');pivot=Vector((cx,cy-.39,2.407))
def lidpoint(x,y,z):return lidrot@Vector((x,y+.309,z))+pivot
vs=[lidpoint(x*f,y*f,z)for z,f in [(0,1),(.034,1),(.046,.967),(.010,.92)]for x,y in outline];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(2)for i in range(n)]+[tuple(range(2*n,3*n)),tuple(reversed(range(3*n,4*n)))]+[(i,(i+1)%n,3*n+(i+1)%n,3*n+i)for i in range(n)];mesh('Documented open hatch lid',vs,fs,paint,'R20 Cupola')
for x in [cx-.23,cx+.23]:
 box('Hatch fixed hinge ear',(x,cy-.39,2.395),(.09,.11,.055),paint,'R20 Cupola');tube('Hatch hinge pin',[(x-.065,cy-.39,2.415),(x+.065,cy-.39,2.415)],.024,steel,'R20 Cupola',8)
handle=[lidpoint(.17,.17,.008),lidpoint(.17,.17,-.04),lidpoint(.17,.06,-.04),lidpoint(.13,-.03,-.035)];tube('Hatch inner operating handle',handle,.009,paint,'R20 Cupola',6)
strap=[lidpoint(x+dx,y,z)for x,y,z in [(-.22,-.10,.008),(-.22,.08,-.006),(-.17,.21,.008)]for dx in [-.007,.007]];mesh('Hatch visible inner retaining strap',strap,[(0,1,3,2),(2,3,5,4)],paint,'R20 Cupola')
# Curved rim-sector flange; rounded lower bracket, stepped pintle and separate receiver cradle.
a0=math.atan2(.575-cy,.93-cx);angles=np.linspace(a0-.27,a0+.27,7);vs=[(cx+r*math.cos(a),cy+r*math.sin(a),z)for z,r in [(2.402,.48),(2.402,.36),(2.435,.48),(2.435,.36)]for a in angles];k=len(angles);fs=[]
for i in range(k-1):fs.extend([(i,i+1,2*k+i+1,2*k+i),(k+i,3*k+i,3*k+i+1,k+i+1),(2*k+i,2*k+i+1,3*k+i+1,3*k+i)])
fs.extend([(0,2*k,3*k,k),(k-1,2*k-1,4*k-1,3*k-1)]);mesh('Cupola curved rim gun flange',vs,fs,paint,'R20 Mount')
for x in [.874,.986]:prism('Rounded lower mount cheek',[(.49,2.432),(.65,2.432),(.65,2.525),(.64,2.557),(.61,2.579),(.54,2.579),(.50,2.557),(.49,2.525)],.022,paint,'R20 Mount',x)
lathe('Mount transverse pivot',(.86,.57,2.53),(1,0,0),[(0,.031),(.14,.031)],paint,'R20 Mount',10)
for x in [.856,1.004]:lathe('Mount pivot recessed cap',(x,.57,2.53),(1,0,0),[(0,.023),(.006,.023)],steel,'R20 Mount',10)
lathe('Short stepped pintle',(.93,.57,0),(0,0,1),[(2.552,.036),(2.582,.036),(2.582,.029),(2.67,.029)],paint,'R20 Mount',12)
tube('Pintle lock handle',[(.975,.60,2.568),(1.04,.60,2.568),(1.04,.60,2.595)],.008,steel,'R20 Mount',6)
for x in [.883,.977]:prism('Receiver supported cradle',[(.49,2.645),(.63,2.645),(.72,2.691),(.71,2.711),(.60,2.70),(.53,2.676),(.49,2.677)],.014,steel,'R20 Mount',x)
# Recognizable M240B exterior at the photograph's display elevation; no internal mechanisms.
rot=Matrix.Rotation(math.radians(10),4,'X');origin=Vector((.93,.39,2.70));gun=[]
def g(o):
 for v in o.data.vertices:v.co=rot@v.co+origin
 gun.append(o);return o
def loft(name,sections,m,n=8):
 vs=[]
 for y,w,lo,hi in sections:
  b=min(w*.16,(hi-lo)*.16);p=[(-w/2+b,lo),(w/2-b,lo),(w/2,lo+b),(w/2,hi-b),(w/2-b,hi),(-w/2+b,hi),(-w/2,hi-b),(-w/2,lo+b)];vs.extend((x,y,z)for x,z in p)
 fs=[(j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i)for j in range(len(sections)-1)for i in range(8)]+[tuple(reversed(range(8))),tuple(range((len(sections)-1)*8,len(sections)*8))];o=mesh(name,vs,fs,m,'R20 Gun',m==poly)
 for p in o.data.polygons:
  if len(p.vertices)>4:p.use_smooth=False
 return g(o)
loft('M240B shaped lower receiver',[(-.16,.075,-.030,.038),(.18,.075,-.030,.038),(.25,.066,-.020,.036)],steel)
loft('M240B separate top feed cover',[(-.145,.075,.039,.075),(.16,.070,.039,.070),(.218,.063,.037,.052)],steel)
loft('M240B contoured fixed stock',[(-.432,.056,-.135,.003),(-.408,.059,-.129,.005),(-.35,.046,-.083,-.014),(-.27,.036,-.040,-.011),(-.16,.040,-.021,.017)],poly)
g(prism('M240B shaped pistol grip',[(-.048,-.030),(-.006,-.030),(-.013,-.047),(-.012,-.090),(-.023,-.123),(-.048,-.120),(-.053,-.101)],.029,poly,'R20 Gun'))
for name,pts,r,n in [('M240B exterior trigger guard',[(0,.005,-.031),(0,.019,-.069),(0,.041,-.080),(0,.077,-.070),(0,.094,-.031)],.0036,5),('M240B barrel',[(0,.49,.022),(0,.766,.022)],.0105,10),('M240B flash suppressor',[(0,.766,.022),(0,.80,.022)],.014,10),('M240B lower gas assembly',[(0,.20,-.028),(0,.59,-.028)],.010,8),('M240B carrying handle',[(-.028,.20,.066),(-.045,.245,.112),(-.045,.33,.112)],.009,6),('M240B visible side handle',[(-.044,-.07,.043),(-.054,-.07,.021),(-.054,.045,.021),(-.044,.045,.043)],.006,6)]:g(tube(name,pts,r,steel,'R20 Gun',n))
g(prism('M240B front sight support',[(.685,.027),(.705,.027),(.699,.075),(.690,.075)],.012,steel,'R20 Gun'))
# Seat the assemblies compactly above the unchanged hull, rather than growing long support pylons.
lamp_offsets={}
for side,sign in [('R',1),('L',-1)]:
 delta=hull(sign*1.055,2.74)+.139-1.82;lamp_offsets[side]=delta
 for o in created:
  if not o.name.startswith(side+' ')or o.get('group')not in ['R20 Lights','R20 Lens']:continue
  if 'guard welded foot'in o.name or 'yoke joined foot'in o.name:continue
  for v in o.data.vertices:
   if 'continuous formed lamp guard'in o.name:
    if 2.70<v.co.y<2.90:v.co.z+=delta
   elif 'pressed yoke side'in o.name:
    if v.co.z>base+.03 and v.co.z>1.77:v.co.z+=delta
   else:v.co.z+=delta
assert signature()==baseline
for o in s.objects:
 if o.type=='MESH'and not o.data.uv_layers:
  uv=o.data.uv_layers.new(name='UV0_CS2')
  for p in o.data.polygons:
   for j,li in enumerate(p.loop_indices):uv.data[li].uv=(.5+.25*math.cos(j*math.tau/len(p.vertices)),.5+.25*math.sin(j*math.tau/len(p.vertices)))
def stats():
 groups={}
 for o in s.objects:
  if o.type=='MESH':o.data.calc_loop_triangles();groups[o.get('group','Other')]=groups.get(o.get('group','Other'),0)+len(o.data.loop_triangles)
 return groups
counts=stats();total=sum(counts.values());print('R20 geometry count',total,counts,flush=True)
(O/'BUILD_AUDIT.json').write_text(json.dumps({'triangles':total,'groups':counts,'protected_geometry_signature':baseline,'hull_wheels_exact_match':True,'new_objects':[o.name for o in created],'retained_optics_and_shield':preserved,'restored_launcher_objects':restored,'launcher_replaced_roof_material_faces':roof_faces,'round_tube_repairs':round_repairs,'lamp_hull_fitted_vertical_offsets_m':lamp_offsets,'hatch_pose':'Documented open pose; user authorized; PP008/016/017','photographic_dimensions_are_estimates':True},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY.blend'))
