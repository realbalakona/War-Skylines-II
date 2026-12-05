import bpy,bmesh,math,json,ast,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/R21_LOD0_ONLY.blend'));s=bpy.context.scene;new=[];budget=[];hp=[]
def count():
 d={}
 for o in s.objects:
  if o.type=='MESH'and not o.get('high_detail_source'):o.data.calc_loop_triangles();d[o.name]=len(o.data.loop_triangles)
 return d
def sig(o):return hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(v.uv)for v in u.data]for u in o.data.uv_layers],list(map(tuple,o.matrix_world)))).encode()).hexdigest()
wheel_signatures={o.name:sig(o)for o in s.objects if o.type=='MESH'and o.get('group')=='Wheels'}
def mat(name,c,rough=.65,metal=0,coat=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Coat Weight'].default_value=coat;return m
paint=mat('R22 tan paint',(.37,.285,.155));steel=mat('R22 dark exposed metal',(.055,.064,.055),.51,.5);black=mat('R22 recess and rubber',(.012,.016,.013),.8);red=mat('R22 red lens',(.30,.009,.006),.26,0,.3);clear=mat('R22 clear blackout lens',(.12,.15,.14),.29,0,.25);glass=mat('R22 viewer optic',(.032,.043,.041),.2,0,.3)
def mesh(name,vs,fs,m=paint,group='R22 Exterior',smooth=False,reference=''):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(v)for v in vs],[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);me.materials.append(m);ob['group']=group;ob['LOD']=0;ob['reference']=reference;ob['R22_atlas']=True
 for p in me.polygons:p.use_smooth=smooth
 new.append(ob);return ob
def box(name,c,d,m=paint,group='R22 Exterior',reference='',bottom=True):
 c=Vector(c);v=[c+Vector((x*d[0]/2,y*d[1]/2,z*d[2]/2))for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]];return mesh(name,v,([(0,3,2,1)]if bottom else[])+[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,group,reference=reference)
def tube(name,points,r,m=paint,n=4,group='R22 Exterior',reference=''):
 pts=list(map(Vector,points));vs=[]
 for j,p in enumerate(pts):
  axis=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized();u=axis.cross(Vector((0,0,1))).normalized()
  if u.length<.01:u=Vector((1,0,0))
  v=axis.cross(u).normalized();vs.extend(p+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for i in range(n))
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(len(pts)-1)for i in range(n)];ob=mesh(name,vs,fs,m,group,True,reference);ob['tube_points']=json.dumps([list(p)for p in pts]);ob['tube_radius']=r;return ob
def lathe(name,c,axis,profile,m=paint,n=8,group='R22 Exterior',reference=''):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1))).normalized()
 if u.length<.01:u=Vector((1,0,0))
 v=axis.cross(u).normalized();c=Vector(c);vs=[c+axis*d+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for d,r in profile for i in range(n)];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(len(profile)-1)for i in range(n)];return mesh(name,vs,fs,m,group,True,reference)
def plate(name,outline,z,thick=.02,reference='',m=paint):
 n=len(outline);vs=[(x,y,z+dz)for dz in [0,thick]for x,y in outline];return mesh(name,vs,[tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)],m,reference=reference)
def remove(ob):
 if isinstance(ob,str):ob=bpy.data.objects.get(ob)
 if ob is not None:bpy.data.objects.remove(ob,do_unlink=True)
def mark(ob):
 if ob not in new:new.append(ob)
 ob['R22_atlas']=True
def snapshot(label,before):budget.append({'step':label,'triangles_before':before,'triangles_after':sum(count().values()),'change':sum(count().values())-before})
before=sum(count().values())
# Remove only reviewed, buried faces. Keep handles/gun/guards until replaced or inspected.
candidates=json.loads((O/'HIDDEN_FACE_CANDIDATES.json').read_text())['objects'];removed={}
for name,item in candidates.items():
 if not any(k in name for k in ['ETS elevation bearing','ETS cradle cheek','pressed yoke','yoke joined foot','indicator folded back carrier','guard welded foot','Hatch fixed hinge ear','Hatch hinge pin','Wheel clearance side plate']):continue
 ob=bpy.data.objects[name];bm=bmesh.new();bm.from_mesh(ob.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i]for i in item['faces']],context='FACES');bm.to_mesh(ob.data);bm.free();removed[name]=item['triangles']
snapshot('Reviewed occluded faces only; wheels/rack openings protected',before)
# Dissolve near-collinear axial loops, not circumferential silhouettes or global decimation.
before=sum(count().values())
for name in ['R D shaped indicator frame','L D shaped indicator frame']:
 ob=bpy.data.objects[name];bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.dissolve_limit(bm,angle_limit=.06,use_dissolve_boundaries=False,verts=list(bm.verts),edges=list(bm.edges),delimit={'UV','MATERIAL'});bm.to_mesh(ob.data);bm.free()
# Recessed black slits are surfaces, not six-sided boxes.
for ob in list(s.objects):
 if ob.type=='MESH'and any(k in ob.name for k in ['blackout recessed upper slit','blackout lower apertures']):
  bm=bmesh.new();bm.from_mesh(ob.data);bm.normal_update();bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.normal.y<.9],context='FACES');bm.to_mesh(ob.data);bm.free()
snapshot('Remove redundant lamp loops and hidden slit box sides',before)
# The ring's 24-sided silhouette is retained; the shallow underside seam is baked.
before=sum(count().values())
for name in ['Short stepped pintle','Mount transverse pivot','Mount pivot recessed cap','Mount pivot recessed cap.001']:
 ob=bpy.data.objects.get(name)
 if not ob:continue
 bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.dissolve_limit(bm,angle_limit=.01,use_dissolve_boundaries=False,verts=list(bm.verts),edges=list(bm.edges),delimit={'UV','MATERIAL'});bm.to_mesh(ob.data);bm.free()
snapshot('Planar mount cleanup',before)
# Correct the closed sensor protective door. PP014/015/083 do not show exposed optics here.
before=sum(count().values())
for name in ['Sight covered face','Sight lower dark window','Sight circular bezel','Sight circular bezel.001','Sight face recessed panel']:remove(name)
outline=[(.40,2.91),(.45,2.86),(.73,2.86),(.78,2.91),(.78,3.25),(.72,3.30),(.46,3.30),(.40,3.25)];vs=[(x,y,z)for y in [-.3305,-.3125]for x,z in outline];n=len(outline);mesh('ETS closed protective sensor door',vs,[tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)],reference='PP014,015,083')
for z in [2.97,3.17]:box('ETS door hinge',(.791,-.321,z),(.023,.030,.072),reference='PP014',bottom=False)
snapshot('Replace unsupported exposed sensor discs with documented cover',before)
# All new attachment feet are fitted to the real current hull, not an assumed roof plane.
hulls=[o for o in s.objects if o.type=='MESH'and o.get('group')=='Hull'];hulltree=BVHTree.FromPolygons([v for o in [] for v in []],[])if False else None
def make_tree(objects):
 vs=[];fs=[]
 for o in objects:
  off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
 return BVHTree.FromPolygons(vs,fs)
hulltree=make_tree(hulls)
def ground(x,y):
 hit=hulltree.ray_cast(Vector((x,y,6)),Vector((0,0,-1)))[0]
 if hit is None:raise AssertionError(('outside hull',x,y))
 return hit.z
def grab(name,x,y,length=.16,axis='X',reference='PP032',radius=.009):
 a=Vector((x,y,ground(x,y)+.004));d=Vector((length/2,0,0))if axis=='X'else Vector((0,length/2,0));pts=[a-d,a-d+Vector((0,0,.055)),a+d+Vector((0,0,.055)),a+d];return tube(name,pts,radius,reference=reference)
before=sum(count().values())
# Restore two genuine, different roof hatches: forward gunner and aft loader.
gx,gy=-.55,-.02;gz=ground(gx,gy);go=[(gx+x,gy+y)for x,y in [(-.33,-.28),(-.25,-.36),(.25,-.36),(.33,-.28),(.33,.28),(.25,.36),(-.25,.36),(-.33,.28)]];plate('Restored gunner roof hatch',go,gz+.004,.031,'AFV topfront/turretfront; PP077/081')
for x in [gx-.20,gx+.20]:box('Gunner hatch rear hinge',(x,gy-.33,gz+.033),(.10,.10,.044),reference='AFV turretfront',bottom=False)
grab('Gunner hatch grab handle',gx,gy+.10,.14,reference='AFV topfront')
lx,ly=.03,-2.65;lz=ground(lx,ly);lo=[(lx+x,ly+y)for x,y in [(-.44,-.21),(-.23,-.40),(.23,-.40),(.44,-.21),(.44,.34),(-.44,.34)]];plate('Restored rear loader hexagonal hatch',lo,lz+.004,.031,'AFV rearhatch1/2; PP003/040')
box('Loader hatch rear hinge housing',(lx,ly-.36,lz+.044),(.46,.075,.072),reference='AFV rearhatch1',bottom=False)
grab('Loader hatch handle',lx,ly+.10,.20,reference='AFV rearhatch1')
snapshot('Gunner and rear loader hatches, hinges, handles',before)
# Driver handle was entirely below its hatch in R21. Place the replacement on its actual lid.
before=sum(count().values())
for ob in list(s.objects):
 if ob.name.startswith('Driver hatch handle'):remove(ob)
dz=max(v.co.z for v in bpy.data.objects['Closed driver armored hatch'].data.vertices);tube('Driver hatch raised grab handle',[(-.76,1.20,dz),(-.76,1.20,dz+.05),(-.58,1.20,dz+.05),(-.58,1.20,dz)],.009,reference='PP093')
# A compact viewer and protective frame from the baseline PP078, without exposed mechanisms.
box('Driver viewer compact body',(-.64,1.73,2.068),(.20,.16,.135),reference='PP078',bottom=False);box('Driver viewer recessed face',(-.64,1.813,2.075),(.145,.003,.052),glass,reference='PP078',bottom=False)
tube('Driver viewer protective hoop',[(-.79,1.78,1.99),(-.79,1.78,2.18),(-.49,1.78,2.18),(-.49,1.78,1.99)],.010,reference='PP078')
snapshot('Unbury driver handle and add documented viewer/guard',before)
# Current fairlead is replaced as a single supported assembly with visible static cable.
before=sum(count().values())
for ob in list(s.objects):
 if ob.name.startswith('Fairlead '):remove(ob)
basez=ground(0,2.51);plate('Cable guide broad cutaway base',[(-.32,2.43),(-.22,2.72),(-.07,2.72),(-.07,2.65),(.07,2.65),(.07,2.72),(.22,2.72),(.32,2.43)],basez+.01,.025,'PP057/096')
vs=[(x,y,z)for y in [2.47,2.62]for x,z in [(-.115,basez+.03),(-.115,basez+.25),(-.075,basez+.29),(.075,basez+.29),(.115,basez+.25),(.115,basez+.03)]];n=6;mesh('Cable guide shaped hood',vs,[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)if i!=5]+[tuple(range(n))],reference='PP057/096')
mesh('Cable guide dark recessed opening',[(-.091,2.617,basez+.055),(.091,2.617,basez+.055),(.091,2.617,basez+.235),(-.091,2.617,basez+.235)],[(0,1,2,3)],black,reference='PP057')
tube('Visible cable return loop',[(-.065,2.638,basez+.13),(-.04,2.65,basez+.16),(.04,2.65,basez+.16),(.065,2.638,basez+.13)],.012,steel,n=5,reference='PP057/096')
snapshot('Reference-shaped cable outlet/base and visible cable loop',before)
# Major side forms: use original-hull PP033 to establish fit, museum closeups only for structure.
before=sum(count().values())
vs=[(-1.18,.60,2.13),(-1.43,.60,2.13),(-1.43,1.28,2.13),(-1.18,1.28,2.13),(-1.19,.60,1.66),(-1.39,.60,1.68),(-1.39,1.28,1.74),(-1.19,1.28,1.74)];mesh('Port exhaust downturned armored deflector',vs,[(0,1,2,3),(0,4,5,1),(2,6,7,3),(1,5,6,2)],reference='PP033; AFV exhaust')
mesh('Exhaust lower dark outlet',[(-1.385,.64,1.69),(-1.385,1.24,1.75),(-1.19,1.24,1.75),(-1.19,.64,1.67)],[(0,1,2,3)],black,reference='AFV exhaust')
# Winch cover is on the same shoulder aft of the exhaust, not mirrored to the opposite side.
vs=[(-1.14,-.08,2.13),(-1.45,-.08,2.13),(-1.45,.53,2.13),(-1.14,.53,2.13),(-1.14,-.08,1.88),(-1.45,-.08,1.88),(-1.45,.53,1.88),(-1.14,.53,1.88)];mesh('Winch shoulder protective hood',vs,[(0,1,2,3),(0,4,5,1),(2,6,7,3)],reference='PP033; AFV winch')
drum=lathe('Winch drum exterior silhouette',(-1.29,.21,1.85),(0,0,1),[(0,.17),(.28,.15)],paint,n=8,reference='AFV winch')
# Move the two shoulder structures using the second axle as the longitudinal datum.
for ob in new:
 if ob.name.startswith('Port exhaust')or ob.name.startswith('Exhaust lower'):
  for v in ob.data.vertices:v.co.y+=.45
 elif ob.name.startswith('Winch '):
  for v in ob.data.vertices:v.co.y+=.445
snapshot('Exhaust and winch shoulder structures',before)
# Closed external door and ramp details, with restrained gasket width.
before=sum(count().values())
gasket=bpy.data.objects['Rear ramp recessed gasket'];ramp=bpy.data.objects['Rear armored ramp'];gp=gasket.data.vertices;rp=[v.co for v in ramp.data.vertices];gc=sum((v.co for v in gp),Vector())/len(gp)
for i,v in enumerate(gp):
 p=rp[i%6];v.co.x=p.x+math.copysign(.006,p.x);v.co.z=p.z+math.copysign(.006,p.z-1.32)
mark(gasket)
# Folded rear stowage trays are confirmed on PP003/040 and the original-hull museum vehicle.
for sign in [-1,1]:
 x=sign*1.10;vs=[(x+dx,y,z)for dx,y,z in [(-.20,-3.39,1.08),(.20,-3.39,1.08),(-.20,-3.62,.99),(.20,-3.62,.99),(-.20,-3.39,1.40),(.20,-3.39,1.40),(-.20,-3.62,1.16),(.20,-3.62,1.16)]];mesh('Rear folded stowage tray '+str(sign),vs,[(0,2,3,1),(0,4,6,2),(1,3,7,5),(2,6,7,3)],reference='PP003/040; AFV rear')
 tube('Rear ramp upper grab '+str(sign),[(sign*.54,-3.455,1.85),(sign*.54,-3.50,1.85),(sign*.24,-3.50,1.85),(sign*.24,-3.455,1.85)],.009,reference='AFV rear')
 box('Rear ramp door hinge '+str(sign),(sign*.13-.68,-3.46,1.30),(.10,.04,.12),reference='AFV rear',bottom=False)
 tube('Rear towing eye '+str(sign),[(sign*.93,-3.40,.74),(sign*1.00,-3.47,.70),(sign*1.08,-3.40,.74)],.025,steel,n=4,reference='PP040')
snapshot('Rear trays, ramp handles/hinges and towing fittings',before)
# Launcher smoke banks are fitted on this early reference vehicle: two groups of four.
before=sum(count().values())
axis=Vector((.56,.10,.82)).normalized()
for bank in [0,1]:
 base=Vector((.82,-.68-bank*.31,3.02));box('Smoke-bank mounting shoe '+str(bank),base+Vector((-.035,0,.020)),(.12,.22,.20),group='R22 Launcher',reference='PP015/083',bottom=False)
 for row in [0,1]:
  for col in [-1,1]:
   c=base+Vector((0,col*.047,row*.086));ob=lathe('External smoke launch tube',c,axis,[(0,.042),(.22,.042),(.22,.033)],paint,n=6,group='R22 Launcher',reference='PP015/083');c2=c+axis*.185;u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u);mesh('Smoke tube inset shadow',[c2+.032*(math.cos(i*math.tau/6)*u+math.sin(i*math.tau/6)*v)for i in range(6)],[tuple(range(6))],black,group='R22 Launcher',reference='PP015')
snapshot('Reference-fitted eight external smoke tubes and supports',before)
# Static cable and loader hinge spring envelope; fine coil/rope relief comes from the bake.
before=sum(count().values())
tube('ETS supported external connection',[(.34,-1.39,2.64),(.45,-1.39,2.57),(.47,-1.30,2.25),(.47,-1.12,2.15)],.016,black,n=4,group='R22 Launcher',reference='PP023/038')
lathe('Cupola hinge spring envelope',(.41,.036,2.291),(1,0,0),[(0,.035),(.34,.035)],steel,n=6,reference='PP008/016; AFV hatch')
snapshot('Visible connection and cupola hinge spring envelope',before)
# Bake source of genuine shallow relief. All dimensions/placements are photographic estimates.
for o in new:
 if o.type=='MESH':o['R22_atlas']=True
counts=count();total=sum(counts.values());print('R22 geometry total',total,flush=True)
for entry in budget:print(entry,flush=True)
(O/'BUDGET_AUDIT.json').write_text(json.dumps({'baseline':6997,'total':total,'steps':budget,'reviewed_hidden_faces':removed,'objects':counts,'wheel_signatures':wheel_signatures},indent=2));assert all(sig(bpy.data.objects[n])==v for n,v in wheel_signatures.items())
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY.blend'))
