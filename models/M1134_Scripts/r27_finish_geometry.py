import bpy,bmesh,json,math,ast
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_VISIBLE_SURFACES.blend'));s=bpy.context.scene;new=[];ledger=[];hpcol=bpy.data.collections.get('R27_HIGH_DETAIL_DO_NOT_EXPORT')
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r23_build.py',['mat']);paint=bpy.data.materials['R27 construction tan'];steel=bpy.data.materials['R27 rods'];glass=mat('R27 mirror optical source',(.07,.085,.085),.17,.7)
funcs('r23_build.py',['mesh','mark','tube','cyl','extrude','remove'])
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def save(o,target=None):
 h=o.copy();h.data=o.data.copy();hpcol.objects.link(h);h.name='HP R27 detail '+o.name;h['high_detail_source']=True;h['R27_target']=target or o.name;h.hide_render=True;h.hide_set(True);o['R27_rebake']=True;return h
def reset(o,vs,fs,reason,local=False):
 before=count(o);hi=save(o);old=bpy.data.meshes.new(o.name+' fitted mesh');old.from_pydata([Vector(p)if local else o.matrix_world.inverted()@Vector(p)for p in vs],[],fs);old.update()
 for m in o.data.materials:old.materials.append(m)
 o.data=old
 bm=bmesh.new();bm.from_mesh(old);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(old);bm.free();ledger.append({'name':o.name,'before':before,'after':count(o),'reason':reason});return hi
def bridge(a,na,b,nb):
 faces=[];i=j=0
 while i<na or j<nb:
  ta=(i+1)/na if i<na else 2;tb=(j+1)/nb if j<nb else 2
  ai=a+i%na;bj=b+j%nb
  if abs(ta-tb)<1e-9:faces.append((ai,a+(i+1)%na,b+(j+1)%nb,bj));i+=1;j+=1
  elif ta<tb:faces.append((ai,a+(i+1)%na,bj));i+=1
  else:faces.append((ai,b+(j+1)%nb,bj));j+=1
 return faces
# Only interior wheel-face sampling changes. Main tread/shoulder circles, all axial
# stations, radii, tire diameters, track width and axle positions remain exact.
for o in list(s.objects):
 if o.get('group')!='Wheels'or o.get('high_detail_source'):continue
 profiles=[(-.17,.47,8),(-.11,.55,20),(.11,.55,20),(.173,.505,20),(.177,.4,12),(.16,.265,8)]if o.name.endswith('Tire')else[(.178,.29,20),(.17,.255,16),(.045,.135,8),(.112,.08,8)]
 originaltree=BVHTree.FromPolygons([v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons]);vs=[];fs=[];rings=[]
 for x,r,n in profiles:
  rings.append((len(vs),n));vs.extend((x,r*math.cos(i*math.tau/n),r*math.sin(i*math.tau/n))for i in range(n))
 for (a,na),(b,nb)in zip(rings,rings[1:]):fs.extend(bridge(a,na,b,nb))
 if o.name.endswith('Rim'):fs.append(tuple(range(rings[-1][0],len(vs))))
 reset(o,vs,fs,'reduce inner face/back sampling; outer tire and rim lip profiles and wheel transform retained',True)
 for p in o.data.polygons:
  near=originaltree.find_nearest(p.center)
  if near[1].dot(p.normal)<0:p.flip()
  p.use_smooth=True
 o['R27_wheel_profile_preserved']=True
# Single sheet tube walls with a geometric thick muzzle rim: interior and exterior
# share the thin shell below the muzzle, which requires two-sided engine shading.
for o in list(s.objects):
 if not o.name.startswith('R27 smoke bank')or'tube'not in o.name or o.get('high_detail_source'):continue
 n=count(o);save(o);bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.index>=20],context='FACES');bm.to_mesh(o.data);bm.free();o['double_sided_required']=True;ledger.append({'name':o.name,'before':n,'after':count(o),'reason':'real annular muzzle plus two-sided thin shell; carrier provides physical back of bore'})
# Mirror head is rounded; fine recessed rim/glass response comes from local source.
for name in ['Mirror housing','Mirror housing.001']:
 o=bpy.data.objects[name];points=[o.matrix_world@v.co for v in o.data.vertices];lo=Vector(tuple(min(v[k]for v in points)for k in range(3)));hi=Vector(tuple(max(v[k]for v in points)for k in range(3)));cx=(lo.x+hi.x)/2;cz=(lo.z+hi.z)/2;rx=(hi.x-lo.x)/2;rz=(hi.z-lo.z)/2;rad=min(.018,rx*.35)
 outline=[(-rx+rad,-rz),(rx-rad,-rz),(rx,-rz+rad),(rx,rz-rad),(rx-rad,rz),(-rx+rad,rz),(-rx,rz-rad),(-rx,-rz+rad)];vs=[(cx+x,y,cz+z)for y in [lo.y,hi.y]for x,z in outline];fs=[tuple(reversed(range(8))),tuple(range(8,16))]+[(i,(i+1)%8,8+(i+1)%8,8+i)for i in range(8)];reset(o,vs,fs,'rounded rectangular housing/back pressing; mirror rim/glass transferred from recessed local source')
 # Remove the old small glass tile from the low assembly. The replacement front
 # face receives glass and painted-border roughness from the high-detail source.
 gname='Mirror glass'+('.001'if name.endswith('.001')else'');g=bpy.data.objects.get(gname)
 if g:save(g,o.name);remove(g)
 # Local front ring and inset pane, aligned to -Y for rearward visibility.
 h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP R27 mirror pressed rim '+name
 bm=bmesh.new();bm.from_mesh(h.data);front=[f for f in bm.faces if abs((h.matrix_world@f.calc_center_median()).y-lo.y)<.00001];bmesh.ops.delete(bm,geom=front,context='FACES');bm.to_mesh(h.data);bm.free();h['high_detail_source']=True;h['R27_target']=o.name;h.hide_render=True;h.hide_set(True)
 pane=mesh('HP R27 recessed mirror pane '+name,[(cx+x*.82,lo.y+.004,cz+z*.90)for x,z in outline],[tuple(reversed(range(8)))],glass,'HP mirror');pane['high_detail_source']=True;pane['R27_target']=o.name;pane.hide_render=True;pane.hide_set(True);new.remove(pane)
for o in list(s.objects):
 if not o.name.startswith('Mirror bracket')or o.get('high_detail_source'):continue
 points=np.array([tuple(o.matrix_world@v.co)for v in o.data.vertices]);c=points.mean(0);_,_,axes=np.linalg.svd(points-c);axis=Vector(axes[0]);ts=(points-c)@axes[0];a=Vector(c)+axis*float(ts.min());b=Vector(c)+axis*float(ts.max());u=axis.cross(Vector((0,1,0))).normalized();v=axis.cross(u);vs=[p+.013*(math.cos(j*math.tau/3)*u+math.sin(j*math.tau/3)*v)for p in[a,b]for j in range(3)];reset(o,vs,[(j,(j+1)%3,3+(j+1)%3,3+j)for j in range(3)],'round-arm low section; original mounting span preserved')
 for p in o.data.polygons:p.use_smooth=True
# Photo-supported bent straps and broad round mounting washers; no generic feet.
for o in list(s.objects):
 if o.get('high_detail_source'):continue
 if o.name.startswith(('Rack full depth vertical retainer','Rack retainer seated foot')):save(o);remove(o)
for sign in [-1,1]:
 for y in [-2.72,-1.75,-.90]:
  vs=[(sign*x,y+dy,z)for dy in[-.017,.017]for x,z in[(1.25,2.10),(1.554,2.10),(1.555,1.74),(1.59,1.69)]]
  ob=mesh(f'R27 bent rack strap {sign} {y}',vs,[(0,4,5,1),(1,5,6,2),(2,6,7,3)],paint,'R27 racks','PP033/042');ob['double_sided_required']=True
  n=10;vs=[(sign*1.594,y+.058*math.cos(j*math.tau/n),1.683+.058*math.sin(j*math.tau/n))for j in range(n)];mesh(f'R27 rack foot washer {sign} {y}',vs,[tuple(range(n))],paint,'R27 racks','PP042')
# Port pioneer-tool carrier: do not mirror onto the plain opposite side in PP002.
outline=[(-3.08,1.57),(-.98,1.57),(-.98,1.25),(-1.08,1.21),(-2.32,1.21),(-2.38,1.29),(-3.00,1.29),(-3.08,1.34)]
board=extrude('R27 port pioneer tool carrier',[(-1.345,y,z)for y,z in outline],(-1,0,0),.012,ref='PP033/041/042',group='R27 tool carrier',back=False)
board['R27_detail_plan']='local high source: six recessed openings, captive fasteners, relief strips and retaining lead; no carried tools'
# Visible circular retainer and its tether, from PP041/042.
cyl('R27 tool carrier circular retainer',(-1.36,-1.70,1.36),(-1,0,0),[(0,.041),(.004,.041)],n=8,m=paint,ref='PP042',group='R27 tool carrier')
tube('R27 tool carrier retaining lead',[(-1.37,-1.70,1.36),(-1.37,-2.30,1.24),(-1.37,-2.65,1.27)],.002,n=3,m=steel,ref='PP042',group='R27 tool carrier')
# Empty rear carriers: folded side cheeks, shaped fronts, back and bottom. Existing
# footprint and mount positions are retained; no invented fuel cans are added.
for name in ['Rear folded stowage tray -1','Rear folded stowage tray 1']:
 o=bpy.data.objects.get(name)
 if not o:continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];a=[min(p[k]for p in ps)for k in range(3)];b=[max(p[k]for p in ps)for k in range(3)];x0,y0,z0=a;x1,y1,z1=b;front=z0+(z1-z0)*.48
 vs=[(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,front),(x1,y0,front),(x1,y1,z1),(x0,y1,z1)];fs=[(0,3,2,1),(0,4,7,3),(1,2,6,5),(3,7,6,2),(0,1,5,4)]
 reset(o,vs,fs,'empty folded carrier with angled cheeks, depth and front restraint; old footprint retained')
 # Fine folded lips, gussets and strap loops are local high-detail/bake features.
for o in new:
 if o.get('high_detail_source'):continue
 o['R27_rebake']=True
 if not o.data.uv_layers:o.data.uv_layers.new(name='UV0_CS2')
runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];total=sum(count(o)for o in runtime);(O/'Work/FINAL_GEOMETRY_LEDGER.json').write_text(json.dumps({'triangles':total,'objects':ledger,'wheel_policy':'outer tire tread/shoulder circles, lip radius, axial stations, transforms and axle centers retained; interior face tessellation reduced for budget; originals retained'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_DETAIL_GEOMETRY.blend'));print('DETAIL_GEOMETRY',total,flush=True)
