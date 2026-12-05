import bpy,json,math
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';p=O/'Work/HIGH_DETAIL_SOURCES.json';d=json.loads(p.read_text());bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_HIGH_READY.blend'));s=bpy.context.scene
shift=Vector((0,0,0)) if d.get('smoke_clearance_revision') else Vector((0,-.62,-.065));changes=[]
for o in list(s.objects):
 if o.name.startswith('R27 smoke bank 3 tube'):
  o.location+=shift;o['lathe_center']=list(Vector(o['lathe_center'])+shift)
  for name in d['sources'][o.name]:bpy.data.objects[name].location+=shift
for bank in range(4):
 members=[o for o in s.objects if o.name.startswith(f'R27 smoke bank {bank} tube')];a=Vector(members[0]['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);cs=[Vector(o['lathe_center'])for o in members];c=sum(cs,Vector())/4
 
 for ob in members:
  old=Vector(ob['lathe_center']);delta=-a*(old-c).dot(a);ob.location+=delta;ob['lathe_center']=list(old+delta)
  for name in d['sources'][ob.name]:bpy.data.objects[name].location+=delta
 cs=[Vector(ob['lathe_center'])for ob in members]
 us=[(p-c).dot(u)for p in cs];vs=[(p-c).dot(v)for p in cs];loU=min(us)-.045;hiU=max(us)+.045;loV=min(vs)-.045;hiV=max(vs)+.045
 front=[c-a*.004+u*x+v*y for x,y in[(loU,loV),(hiU,loV),(hiU,hiV),(loU,hiV)]];rear=[Vector((.827,p.y,p.z))for p in front];o=bpy.data.objects[f'R27 smoke folded support {bank}'];oldm=list(o.data.materials);me=bpy.data.meshes.new(o.name+' seated carrier');me.from_pydata(front+rear,[],[(0,1,2,3),(0,4,5,1),(3,2,6,7),(0,3,7,4),(1,5,6,2)]);me.update();o.data=me
 for m in oldm:me.materials.append(m)
 for name in d['sources'][o.name]:
  h=bpy.data.objects[name]
  if len(h.data.vertices)==8:h.data=me.copy();h.matrix_world=o.matrix_world.copy()
 changes.append({'bank':bank,'carrier_extent_uv':[loU,hiU,loV,hiV]})
d['smoke_clearance_revision']={'bank3_shift_m':list(shift),'reference':'PP002 rear-facing bank lies aft of the forward-facing arrays; original provisional fit intersected bank1/2','carriers':changes};p.write_text(json.dumps(d,indent=2));bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_HIGH_READY.blend'))

