import bpy,bmesh,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R22_LOD0_ONLY.blend'));s=bpy.context.scene
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='stats'],type_ignores=[]),'stats','exec'))
new=[];sources={};ledger=[]
def runtime():return[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
def tri():return stats(runtime())['triangles']
def sig(o):return hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(v.uv)for v in u.data]for u in o.data.uv_layers],list(map(tuple,o.matrix_world)),[m.name for m in o.data.materials])).encode()).hexdigest()
protected={o.name:sig(o)for o in runtime()if o.get('group')in ['Wheels','Hull','R20 Lights','R20 Lens','R20 Gun','R20 Mount']and not o.name.startswith('Ramp hinge')}
def mat(name,c,rough=.65,metal=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal;return m
paint=mat('R23 reference paint',(.37,.285,.155));steel=mat('R23 restrained exposed steel',(.072,.078,.069),.51,.55);dark=mat('R23 recessed interior',(.012,.016,.013),.78);glass=mat('R23 interior vision pane',(.032,.043,.041),.23)
def mark(o):
 o['R23_atlas']=True
 if o not in new:new.append(o)
 return o
def source(o):
 if o.name in sources:return sources[o.name]
 h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP R23 original '+o.name;h['high_detail_source']=True;h.hide_set(True);h.hide_render=True;sources[o.name]=[h];return[h]
def mesh(name,vs,fs,m=paint,group='R23 fittings',ref='',smooth=False):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(v)for v in vs],[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.materials.append(m);ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);ob['group']=group;ob['LOD']=0;ob['reference']=ref
 for p in me.polygons:p.use_smooth=smooth
 return mark(ob)
def remove(o):
 if isinstance(o,str):o=bpy.data.objects.get(o)
 if o:bpy.data.objects.remove(o,do_unlink=True)
def remove_prefix(prefix):
 for o in list(runtime()):
  if o.name.startswith(prefix):remove(o)
def tube(name,ps,r,n=4,m=paint,ref='',group='R23 fittings'):
 ps=list(map(Vector,ps));vs=[]
 # Parallel transport avoids the old sweep's rotating/flattened corners.
 last=None
 for i,p in enumerate(ps):
  axis=(ps[min(i+1,len(ps)-1)]-ps[max(i-1,0)]).normalized();u=axis.cross(Vector((0,1,0)))
  if u.length<.1:u=axis.cross(Vector((0,0,1)))
  u.normalize()
  if last is not None and u.dot(last)<0:u=-u
  last=u;v=axis.cross(u).normalized();vs.extend(p+r*(math.cos(j*math.tau/n)*u+math.sin(j*math.tau/n)*v)for j in range(n))
 o=mesh(name,vs,[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)for i in range(len(ps)-1)for j in range(n)],m,group,ref,True);o['tube_points']=json.dumps([list(p)for p in ps]);o['tube_radius']=r;return o
def extrude(name,outline,axis,depth,m=paint,ref='',group='R23 fittings',back=True):
 axis=Vector(axis).normalized();n=len(outline);vs=[Vector(v)+axis*d for d in [0,depth]for v in outline];fs=[tuple(range(n,2*n))]+([(tuple(reversed(range(n))))]if back else[])+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)];return mesh(name,vs,fs,m,group,ref)
def cyl(name,c,axis,profile,n=8,m=paint,ref='',group='R23 fittings',caps=False):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1)))
 if u.length<.01:u=Vector((1,0,0))
 u.normalize();v=axis.cross(u).normalized();c=Vector(c);vs=[c+axis*d+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for d,r in profile for i in range(n)];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(len(profile)-1)for i in range(n)]
 if caps:fs +=[tuple(reversed(range(n))),tuple(range((len(profile)-1)*n,len(profile)*n))]
 o=mesh(name,vs,fs,m,group,ref,True)
 radial=o.data.polygons[0].center-c;radial-=axis*radial.dot(axis)
 if o.data.polygons[0].normal.dot(radial)<0:
  for face in o.data.polygons:face.flip()
  o.data.update()
 o['lathe_center']=list(c);o['lathe_axis']=list(axis);o['lathe_profile']=json.dumps(profile);o['lathe_n']=n;return o
def stage(label,before):ledger.append({'step':label,'before':before,'after':tri(),'change':tri()-before})
# Reallocate non-silhouette detail; preserve high sources for the one grouped bake.
before=tri()
hidden=json.loads((O/'HIDDEN_FACE_CANDIDATES.json').read_text())['objects']
for name,entry in hidden.items():
 o=bpy.data.objects.get(name)
 if not o or name in protected or any(k in name for k in ['shackle','loader hinge','Smoke-bank','Visible cable']):continue
 source(o);mark(o);bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i]for i in entry['faces']],context='FACES');bm.to_mesh(o.data);bm.free()
o=bpy.data.objects['ETS pitched twin enclosure'];source(o);mark(o);bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.dissolve_limit(bm,angle_limit=.0001,use_dissolve_boundaries=False,verts=list(bm.verts),edges=list(bm.edges),delimit={'MATERIAL'});bm.to_mesh(o.data);bm.free()
# Shallow rear-frame relief becomes a bake on the already existing interior cover.
for j in range(8):
 o=bpy.data.objects['Fixed vision housing '+str(j)];source(o);mark(o);bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i]for i in range(8,12)],context='FACES');bm.to_mesh(o.data);bm.free()
 cover=bpy.data.objects['Interior vision cover '+str(j)];source(cover);mark(cover);a=j*math.tau/8;u=Vector((-math.sin(a),math.cos(a),0));normal=Vector((math.cos(a),math.sin(a),0));c=Vector((.58,.28,2.27))
 for v,(x,z)in zip(cover.data.vertices,[(-.171,-.09),(.171,-.09),(.171,.09),(-.171,.09)]):v.co=c+u*x+Vector((0,0,z))+normal*.378
 # Use a local high-detail interior surround and recessed glass, avoiding a floating black tile.
 high=sources[o.name][0].copy();high.data=sources[o.name][0].data.copy();s.collection.objects.link(high);high.name='HP R23 interior surround '+str(j);high['high_detail_source']=True;high.hide_set(True);high.hide_render=True;sources[cover.name].append(high)
# Lid: retain outer silhouette and thickness, bake the 12 mm edge bevel instead of a third perimeter.
o=bpy.data.objects['Documented open hatch lid'];source(o);mark(o);p=[o.matrix_world@v.co for v in o.data.vertices];n=23;vs=p[:n]+p[2*n:3*n];fs=[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]+[tuple(range(n,2*n)),tuple(reversed(range(n)))];me=bpy.data.meshes.new('Lid perimeter with baked bevel');me.from_pydata(vs,[],fs);me.materials.append(o.data.materials[0]);o.matrix_world.identity();o.data=me
# The covered underside of the upper rail contributes no external outline.
o=bpy.data.objects['Rotating substantial cupola upper rim'];source(o);mark(o);bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();down=[f for f in bm.faces if f.normal.z<-.9];bmesh.ops.delete(bm,geom=down,context='FACES');bm.to_mesh(o.data);bm.free()
# Re-bake the existing lower seat: normal-map OFF diagnosed the black rectangles, not geometry.
base=bpy.data.objects['Fixed cupola lower bearing seat'];mark(base)
hi=cyl('HP R23 clean bearing seat',(.58,.28,0),(0,0,1),[(2.133,.452),(2.18,.452),(2.18,.384),(2.133,.384)],n=64,m=paint);new.remove(hi);hi['high_detail_source']=True;hi.hide_render=True;hi.hide_set(True);sources[base.name]=[hi]
stage('Hidden faces, planar enclosure, shallow interior frame/lid and covered rim underside',before)
# 1. Forged U shackles and cast attachment webs; dimensions estimated from PP032.
before=tri();remove_prefix('Rounded front towing shackle');remove_prefix('Front towing lug')
for x in [-.74,.74]:
 ps=[(x+dx,3.515+dy,1.125+dz)for dx,dy,dz in [(-.110,0,0),(-.115,.032,-.135),(-.080,.058,-.228),(0,.066,-.263),(.080,.058,-.228),(.115,.032,-.135),(.110,0,0)]]
 tube('Forged front towing shackle',ps,.030,n=4,ref='PP032',group='R23 towing')
 cyl('Shackle transverse pin',(x-.148,3.515,1.125),(1,0,0),[(0,.035),(.296,.035)],n=6,m=steel,caps=True,ref='PP032',group='R23 towing')
 outline=[(x-.047,y,z)for y,z in [(3.36,1.195),(3.445,1.195),(3.53,1.15),(3.53,1.09),(3.43,1.055),(3.36,1.085)]];o=extrude('Towing lug cast attachment web',outline,(1,0,0),.094,ref='PP032',group='R23 towing')
 # Only the hull-contact face is buried, not a visible cheek.
 bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.normal.y<-.9],context='FACES');bm.to_mesh(o.data);bm.free()
stage('Larger forged shackles, pins and supporting webs',before)
# 2. Real channel depth, three structural bays/retainers per side; real apertures retained.
before=tri()
for o in list(runtime()):
 if o.name.startswith('Rack perforated channel web'):
  source(o);mark(o);sign=1 if sum(v.co.x for v in o.data.vertices)>0 else-1
  for v in o.data.vertices:v.co.x=sign*1.535
remove_prefix('Rack channel folded return');remove_prefix('Rack solid end bracket');remove_prefix('Rack retaining strap')
for sign in [-1,1]:
 for z in [1.625,1.775,1.915,2.065]:
  # Folded edge, not a closed hidden six-sided box.
  vs=[(sign*x,y,zz)for y in [-3.12,-.78]for x,zz in [(1.24,z),(1.535,z),(1.535,z+.014)]];mesh('Rack deep folded channel return',vs,[(0,3,4,1),(1,4,5,2)],group='R23 racks',ref='PP033/041/042')
 for y in [-3.12,-.78]:
  vs=[(sign*x,y+dy,z)for dy in [0,.014]for x,z in [(1.24,1.60),(1.535,1.60),(1.535,2.08),(1.24,2.08)]];mesh('Rack folded end support',vs,[(0,1,2,3),(1,5,6,2),(0,4,5,1),(3,2,6,7)],group='R23 racks',ref='PP033/040/042')
 for y in [-2.72,-1.55]:
  vs=[(sign*x,y+dy,z)for dy in [-.021,.021]for x,z in [(1.25,2.099),(1.55,2.099),(1.55,1.602),(1.25,1.602)]]
  mesh('Rack full depth vertical retainer',vs,[(0,4,5,1),(1,5,6,2),(2,6,7,3),(1,2,6,5)],group='R23 racks',ref='PP033/042')
  outline=[(sign*x,y-.035,z)for x,z in [(1.28,1.595),(1.38,1.595),(1.43,1.64),(1.28,1.64)]];extrude('Rack retainer seated foot',outline,(0,1,0),.07,ref='PP042',group='R23 racks',back=False)
stage('Deep rack channels, segmented retainers and seated feet',before)
# 3. Bell-shaped cable exit, roller-side structure and a genuinely broad, flared base.
before=tri()
for pre in ['Cable guide','Visible cable return']:remove_prefix(pre)
z=1.802
outline=[(x,y,z+(.020 if y<2.5 else 0))for x,y in [(-.36,2.70),(-.35,2.59),(-.20,2.37),(.20,2.37),(.35,2.59),(.36,2.70),(.12,2.70),(.08,2.63),(-.08,2.63),(-.12,2.70)]]
extrude('Cable guide broad flared mounting base',outline,(0,0,1),.025,ref='PP057/096',group='R23 cable guide',back=False)
# Elliptical stepped mouth; actual exterior bore with recessed backing.
n=8;vs=[(rx*math.cos(i*math.tau/n),y,z+.205+rz*math.sin(i*math.tau/n))for y,rx,rz in [(2.44,.087,.130),(2.635,.124,.165),(2.642,.103,.141)]for i in range(n)]
mesh('Cable guide flared exit casing',vs,[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(2)for i in range(n)],group='R23 cable guide',ref='PP057/096',smooth=True)
mesh('Cable guide bore depth',[(.081*math.cos(i*math.tau/n),2.464,z+.205+.12*math.sin(i*math.tau/n))for i in range(n)],[tuple(reversed(range(n)))],dark,'R23 cable guide','PP057')
for sign in [-1,1]:
 for y in [2.44,2.53]:cyl('Cable guide side roller housing',(sign*.117,y,z+.07),(0,0,1),[(0,.030),(.235,.030)],n=4,ref='PP057',group='R23 cable guide')
 outline=[(sign*x,2.50,z+zz)for x,zz in [(.11,.06),(.11,.20),(.15,.18),(.32,.025),(.27,.025)]];extrude('Cable guide diagonal cast rib',outline,(0,1,0),.055,ref='PP057',group='R23 cable guide',back=False)
tube('Visible supported cable',[(0,2.35,z+.18),(0,2.47,z+.205),(0,2.67,z+.205)],.022,n=5,m=steel,ref='PP057',group='R23 cable guide')
stage('Flared cable exit, side housings, cast ribs and broad base',before)
# 5. Two staggered four-tube banks with different outward/forward elevations.
before=tri();remove_prefix('External smoke launch tube');remove_prefix('Smoke-bank mounting shoe');remove_prefix('Smoke tube inset shadow')
for bank,(c,axis)in enumerate([((.890,-.49,2.955),(.46,.65,.605)),((.890,-.96,3.105),(.58,.29,.76))]):
 c=Vector(c);axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u).normalized()
 for row in [-1,1]:
  for col in [-1,1]:
   p=c+u*(col*.052)+v*(row*.052);ob=cyl('Smoke bank '+str(bank)+' open tube',p,axis,[(0,.042),(.235,.042)],n=8,m=steel,ref='PP015/083',group='R23 smoke');ob['double_sided_required']=True
 # Wedge carrier meets the sight-housing side at X=.84 and both pairs of tubes.
 y=c.y;z0=c.z-.105;vs=[(x,yy,zz)for x,yy,zz in [(.835,y-.14,z0),(.835,y+.14,z0),(.835,y+.14,z0+.22),(.835,y-.14,z0+.22),(.915,y-.14,z0),(.915,y+.14,z0),(.925,y+.14,z0+.22),(.925,y-.14,z0+.22)]]
 mesh('Smoke bank wedge carrier '+str(bank),vs,[(0,1,5,4),(3,7,6,2),(0,4,7,3),(1,2,6,5)],group='R23 smoke',ref='PP015/083')
stage('Eight tubes in staggered 4+4 banks with distinct visible angles',before)
# 6. Broad rear loader hinge and spring envelope; ramp hinge/latch structures.
before=tri();remove_prefix('Loader hatch rear hinge housing');remove_prefix('Rear loader hinge spring envelope')
for x in [-.255,.255]:
 outline=[(x-.025,y,z)for y,z in [(-3.085,2.135),(-2.945,2.135),(-2.978,2.25),(-3.045,2.25)]];extrude('Loader hinge cast support',outline,(1,0,0),.050,ref='AFV rearhatch1/rear',group='R23 rear',back=False)
cyl('Rear loader major spring barrel',(-.245,-3.021,2.224),(1,0,0),[(0,.047),(.490,.047)],n=6,ref='AFV rearhatch1/rear',group='R23 rear')
for x in [-.285,.245]:cyl('Loader hinge exposed end', (x,-3.021,2.224),(1,0,0),[(0,.034),(.04,.034)],n=4,m=steel,ref='AFV rearhatch1',group='R23 rear')
remove_prefix('Reference rear latch');remove_prefix('Reference rear horizontal');remove_prefix('Rear ramp door hinge')
for z0 in [1.02,1.55]:
 cyl('Rear door hinge barrel',(-.47,-3.489,z0-.065),(0,0,1),[(0,.026),(.13,.026)],n=4,ref='AFV rear',group='R23 rear')
 outline=[(-.55,-3.464,z0-.055),(-.45,-3.464,z0-.055),(-.45,-3.464,z0+.055),(-.55,-3.464,z0+.055)];extrude('Rear door hinge shaped leaf',outline,(0,-1,0),.012,ref='AFV rear',group='R23 rear',back=False)
cyl('Ramp principal latch shaft',(.26,-3.48,1.40),(0,-1,0),[(0,.032),(.045,.032)],n=6,ref='AFV rear',group='R23 rear')
outline=[(.24,-3.535,1.38),(.31,-3.535,1.38),(.43,-3.535,1.455),(.42,-3.535,1.49),(.38,-3.535,1.48),(.29,-3.535,1.425)];extrude('Ramp shaped latch operating lever',outline,(0,-1,0),.015,ref='AFV rear',group='R23 rear',back=False)
tube('Ramp horizontal locking rod',[(-.30,-3.492,1.42),(.23,-3.492,1.42)],.007,n=4,ref='AFV rear',group='R23 rear')
# Bottom hinges retain their original locations; replace generic rectangular front profile only.
for name in ['Ramp hinge','Ramp hinge.001']:
 o=bpy.data.objects[name];source(o);mark(o);center=sum((v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
 for v in o.data.vertices:
  if v.co.z<center.z:v.co.y+=.012
stage('Loader hinge/spring silhouette and main ramp/door hardware',before)
# Assign local high-detail sources for new parts. Curves have rounder reference-supported sources.
for o in new:
 if o.name in sources:continue
 if o.get('tube_points'):
  h=tube('HP R23 round '+o.name,json.loads(o['tube_points']),float(o['tube_radius']),n=12,m=o.data.materials[0]);new.remove(h)
 elif o.get('lathe_profile'):
  profile=json.loads(o['lathe_profile']);h=cyl('HP R23 round '+o.name,o['lathe_center'],o['lathe_axis'],profile,n=32,m=o.data.materials[0],caps='pin'in o.name.lower());new.remove(h)
 else:
  h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP R23 bevel '+o.name
  mod=h.modifiers.new('Local manufactured edge','BEVEL');mod.width=.0011;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.65
 h['high_detail_source']=True;h.hide_render=True;h.hide_set(True);sources[o.name]=[h]
for o in runtime():
 if o.name in protected:assert sig(o)==protected[o.name],o.name
total=tri();audit={'baseline':6995,'after':total,'steps':ledger,'protected_signatures':protected,'source_names':{k:[h.name for h in v]for k,v in sources.items()},'affected':[o.name for o in new if not o.get('high_detail_source')],'stats':stats(runtime())};(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2))
for x in ledger:print(x,flush=True)
print('R23 proposed total',total,flush=True);bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY.blend'))
