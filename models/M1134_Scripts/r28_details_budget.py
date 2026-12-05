import bpy,json,sys,math,bmesh
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_SAMPLES_GEOMETRY.blend'));s=bpy.context.scene;D=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());pairs={k:[bpy.data.objects[n]for n in names]for k,names in D.items()};paint=bpy.data.materials['R28 maintained tan paint'];ledger=[]
def tree(o):return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[p.vertices[:]for p in o.data.polygons])
def attach(h,target):h['high_detail_source']=True;h['R28_target']=target;h.hide_render=True;h.hide_set(True);pairs.setdefault(target,[]).append(h);return h
# Move authored perimeter fasteners to actual enclosure surfaces. Earlier Z guesses
# placed a number below the roof; source names alone did not imply a visible bake.
enc=bpy.data.objects['ETS pitched twin enclosure'];bt=tree(enc);old=pairs[enc.name];base=L.copyhigh(enc);base.data.materials.clear();base.data.materials.append(paint);pairs[enc.name]=[base]
for h in old:
 if 'photographed fastener'not in h.name:continue
 ps=[h.matrix_world@v.co for v in h.data.vertices];center=sum(ps,Vector())/len(ps);axis=Vector(h.get('lathe_axis',(0,0,1)));hit=bt.ray_cast(center+axis*3,-axis,6)[0]
 if hit:
  h.location+=hit-center+axis*.002;attach(h,enc.name)
# Face-following underside cover and side access boundaries, photo PP038/039/081.
def surface_panel(target,coords,axis,thickness=.003):
 ob=bpy.data.objects[target];tr=tree(ob);axis=Vector(axis);front=[]
 for p in coords:
  p=Vector(p);hit=tr.ray_cast(p+axis*4,-axis,8)[0]
  if hit is None:return
  front.append(hit+axis*thickness)
 hp=L.mesh('HP R28 seated service panel',front,[tuple(range(len(front)))],paint,hp=True)
 if hp.data.polygons[0].normal.dot(axis)<0:hp.data.polygons[0].flip()
 attach(hp,target)
 for point in front:
  center=sum(front,Vector())/len(front);c=point*.86+center*.14;stud=L.lathe('HP R28 service cover screw',c,axis,[(0,.007,12),(.002,.007,12)],paint,True,True);attach(stud,target)
for y in[-1.88,-1.25,-.63]:surface_panel(enc.name,[(x,yy,2.8)for x,yy in[(-.61,y-.16),(.13,y-.16),(.13,y+.16),(-.61,y+.16)]],(0,0,-1))
for sign in[-1,1]:surface_panel(enc.name,[(sign*2,y,z)for y,z in[(-1.92,2.91),(-.56,2.91),(-.56,3.16),(-1.92,3.16)]],(sign,0,0),.0018)
# Rear hatch/ramp and roof hardware use measured surface intersections, not guessed elevations.
for name in['Rear armored ramp','Ramp pedestrian access','Closed driver armored hatch','Restored gunner roof hatch','Restored rear loader hexagonal hatch']:
 ob=bpy.data.objects.get(name)
 if not ob:continue
 face=max(ob.data.polygons,key=lambda f:f.area);ps=[ob.matrix_world@ob.data.vertices[i].co for i in face.vertices];normal=(ob.matrix_world.to_3x3()@face.normal).normalized();center=sum(ps,Vector())/len(ps)
 for p in ps[:6]:
  c=p*.85+center*.15;stud=L.lathe('HP R28 seated cover fastener',c+normal*.001,normal,[(0,.008,12),(.003,.008,12)],paint,True,True);attach(stud,name)
# Rectangular rear-facing smoke-bank support, retaining every tube's existing seat.
o=bpy.data.objects['R27 smoke folded support 3'];before=L.tri(o);members=[bpy.data.objects[f'R27 smoke bank 3 tube {i}']for i in range(4)];axis=Vector(members[0]['lathe_axis']).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u);c=sum((Vector(t['lathe_center'])for t in members),Vector())/4;cs=[Vector(t['lathe_center'])for t in members];loU=min((p-c).dot(u)for p in cs)-.045;hiU=max((p-c).dot(u)for p in cs)+.045;loV=min((p-c).dot(v)for p in cs)-.045;hiV=max((p-c).dot(v)for p in cs)+.045;front=[c-axis*.004+u*x+v*y for x,y in[(loU,loV),(hiU,loV),(hiU,hiV),(loU,hiV)]];rear=[p-axis*.025 for p in front];vs=front+rear;fs=[(0,1,2,3),(7,6,5,4)]+[(i,(i+1)%4,4+(i+1)%4,4+i)for i in range(4)];vs+=[Vector((.827,p.y,p.z))for p in[rear[0],rear[1],rear[2],rear[3]]];fs+=[(4,8,9,5),(7,6,10,11)];me=bpy.data.meshes.new('R28 rectangular smoke carrier');me.from_pydata([o.matrix_world.inverted()@p for p in vs],[],fs);me.materials.append(paint);me.update();o.data=me;pairs[o.name]=[L.copyhigh(o)];ledger.append({'name':o.name,'before':before,'after':L.tri(o),'reason':'rectangular plate and separated returned support, PP002'})
# Preserve fitted counts; use eight sectors for tiny upper holes to fund wheels.
for ob in list(L.runtime()):
 if 'row 0 continuous perforated web'not in ob.name:continue
 sign=-1 if'rack -1'in ob.name else 1;vs=[];fs=[]
 for j in range(14):
  width=2.34/14;yc=-3.12+(j+.5)*width;zc=1.99;n=8;start=len(vs);vs.extend((sign*1.535,yc+.061*math.cos(k*math.tau/n),zc+.061*math.sin(k*math.tau/n))for k in range(n));vs.extend((sign*1.535,yc+dy,z)for dy,z in[(width/2,2.065),(-width/2,2.065),(-width/2,1.915),(width/2,1.915)])
  for q in range(4):
   for k in range(2):fs.append(tuple(start+i for i in[8+q,(q*2+k)%8,(q*2+k+1)%8]))
   fs.append(tuple(start+i for i in[8+q,((q+1)*2)%8,8+(q+1)%4]))
 if sign<0:fs=[tuple(reversed(f))for f in fs]
 before=L.tri(ob);me=bpy.data.meshes.new('R28 retained-count circular strip');me.from_pydata(vs,[],fs);me.materials.append(paint);me.update();ob.data=me;pairs[ob.name]=[L.copyhigh(ob)];ledger.append({'name':ob.name,'before':before,'after':L.tri(ob),'reason':'12 to 8 sectors on sub-scale upper perforations; same count/diameter/pitch'})
# Candidate reductions are individual millimeter-bounded fitting changes only.
def error(a,b):
 A=BVHTree.FromPolygons([v.co for v in a.vertices],[p.vertices[:]for p in a.polygons]);B=BVHTree.FromPolygons([v.co for v in b.vertices],[p.vertices[:]for p in b.polygons]);maximum=0
 for me,tr in[(a,B),(b,A)]:
  for p in [v.co for v in me.vertices]+[f.center for f in me.polygons]:
   hit=tr.find_nearest(p)
   if hit is None:return 99
   maximum=max(maximum,hit[3])
 return maximum
protected=['cradle','rim gun flange','mirror','optic','lens','tube','hull','wheel','smoke','rack','stock','receiver','vision','cable return','winch rope']
for o in sorted(L.runtime(),key=lambda x:-L.tri(x)):
 total=sum(L.tri(x)for x in L.runtime())
 if total<=6960:break
 name=o.name.lower()
 if any(k in name for k in protected)or not any(k in name for k in['handle','hinge','foot','pin','cap','spring','bracket','cast rib','guide side bank','pintle']):continue
 n=L.tri(o)
 if n<12:continue
 original=o.data.copy()
 for ratio in[.35,.50,.65,.8]:
  o.data=original.copy();L.select([o]);mod=o.modifiers.new('R28 selected fitting retopology','DECIMATE');mod.ratio=ratio;mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name);err=error(original,o.data)
  if err<=.003 and L.tri(o)<n:
   ledger.append({'name':o.name,'before':n,'after':L.tri(o),'max_sample_error_m':err,'reason':'selected fitting only; original retained as high source'});break
 else:o.data=original
# All sources are intentionally selected. Exclude obsolete hidden originals from exports.
for o in L.runtime():
 L.select([o]);m=o.modifiers.new('Final frozen triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
(O/'BUDGET_LEDGER.json').write_text(json.dumps({'total':sum(L.tri(o)for o in L.runtime()),'selected_changes':ledger},indent=2));(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps({n:[o.name for o in obs]for n,obs in pairs.items()},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_GEOMETRY_READY.blend'));print('R28_GEOMETRY_BUDGET',sum(L.tri(o)for o in L.runtime()),flush=True)

