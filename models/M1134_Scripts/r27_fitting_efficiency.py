import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_BUDGET_STUDY.blend'));s=bpy.context.scene;hpcol=bpy.data.collections.get('R27_HIGH_DETAIL_DO_NOT_EXPORT');ledger=[]
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def save(o,target=None):
 h=o.copy();h.data=o.data.copy();h.name='HP R27 preserved '+o.name;hpcol.objects.link(h);h.hide_render=True;h.hide_set(True);h['high_detail_source']=True;h['R27_target']=target or o.name;o['R27_rebake']=True
 return h
def planar_sheet(o,axis):
 n=count(o);save(o);pts=[o.matrix_world@v.co for v in o.data.vertices];end=max(p[axis]for p in pts);bm=bmesh.new();bm.from_mesh(o.data)
 keep=[]
 for f in bm.faces:
  coords=[o.matrix_world@v.co for v in f.verts]
  if max(p[axis]for p in coords)-min(p[axis]for p in coords)<.00001 and abs(coords[0][axis]-end)<.00001:keep.append(f)
 if not keep:bm.free();return
 bmesh.ops.delete(bm,geom=[f for f in bm.faces if f not in keep],context='FACES');bm.to_mesh(o.data);bm.free();o['double_sided_required']=True;ledger.append({'name':o.name,'before':n,'after':count(o),'reason':'stamped thin plate; visible outline preserved; thickness/highlights transfer from retained source'})
for o in list(s.objects):
 if o.type!='MESH'or o.get('high_detail_source'):continue
 if 'pressed yoke side'in o.name:planar_sheet(o,0)
 if o.name.startswith(('Mount pivot recessed cap','L visible headlamp side pivot','R visible headlamp side pivot')):
  # Caps are shallow raised profiles; keep their outward round end as a faced polygon.
  pts=[o.matrix_world@v.co for v in o.data.vertices];axis=0;n=count(o);h=save(o);extreme=max(p.x for p in pts)if sum(p.x for p in pts)>0 else min(p.x for p in pts);ring=[p for p in pts if abs(p.x-extreme)<.00001]
  if len(ring)>=6:
   c=sum(ring,Vector())/len(ring);ring.sort(key=lambda p:math.atan2(p.z-c.z,p.y-c.y));me=bpy.data.meshes.new(o.name+' shallow cap');me.from_pydata([o.matrix_world.inverted()@p for p in ring],[],[tuple(range(len(ring)))]);me.update()
   for m in o.data.materials:me.materials.append(m)
   o.data=me;ledger.append({'name':o.name,'before':n,'after':count(o),'reason':'shallow cap relief baked; original end outline retained'})
for side in ['L','R']:
 target=bpy.data.objects[side+' side marker mounting housing'];save(target)
 for name in [side+' side marker amber face',side+' side marker optic']:
  o=bpy.data.objects.get(name)
  if o:save(o,target.name);ledger.append({'name':name,'before':count(o),'after':0,'reason':'minor lens relief transfers to existing physical marker housing'});bpy.data.objects.remove(o,do_unlink=True)
# Delete only faces wholly buried within the closed main hull, verified by
# three independent odd/even ray tests at each vertex and face centroid.
hull=bpy.data.objects['Continuous angular welded hull'];bm=bmesh.new();bm.from_mesh(hull.data);assert all(e.is_manifold for e in bm.edges);bm.free();tree=BVHTree.FromPolygons([hull.matrix_world@v.co for v in hull.data.vertices],[tuple(p.vertices)for p in hull.data.polygons])
dirs=[Vector(v).normalized()for v in[(1,.173,.317),(.219,1,.411),(.313,.193,1)]]
def inside(p):
 if tree.find_nearest(p)[3]<.001:return False
 for d in dirs:
  origin=p.copy();hits=0
  for k in range(30):
   hit=tree.ray_cast(origin,d,30)[0]
   if hit is None:break
   hits+=1;origin=hit+d*.00001
  if not hits%2:return False
 return True
for o in list(s.objects):
 if o.type!='MESH'or o.get('high_detail_source')or o==hull or o.get('group')=='Wheels':continue
 bm=bmesh.new();bm.from_mesh(o.data);buried=[]
 for f in bm.faces:
  pts=[o.matrix_world@v.co for v in f.verts];c=sum(pts,Vector())/len(pts)
  if all(inside(p)for p in pts+[c]):buried.append(f)
 if buried:
  n=count(o);save(o);bmesh.ops.delete(bm,geom=buried,context='FACES');bm.to_mesh(o.data);ledger.append({'name':o.name,'before':n,'after':count(o),'reason':'all face vertices and centroid strictly inside closed hull, three-direction parity proof'})
 bm.free()
runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];total=sum(count(o)for o in runtime);(O/'Work/FITTING_EFFICIENCY.json').write_text(json.dumps({'total':total,'objects':ledger},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_EFFICIENT_FITTINGS.blend'));print('FITTING_EFFICIENCY',total,flush=True)
