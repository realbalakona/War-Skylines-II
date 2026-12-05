import bpy,bmesh,json,itertools
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_EFFICIENT_FITTINGS.blend'));s=bpy.context.scene
obs=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];hpcol=bpy.data.collections.get('R27_HIGH_DETAIL_DO_NOT_EXPORT');dirs=[Vector(d).normalized()for d in itertools.product([-1,0,1],repeat=3)if any(d)];results=[]
for o in obs:
 if o.get('group')in ['Wheels','Hull','R27 racks','R27 smoke']or any(k in o.name for k in ['lens','optic','vision prism','Receiver supported','continuous winch','TOW','Rear tube','ETS pitched']):continue
 vs=[];fs=[]
 for other in obs:
  if other==o:continue
  off=len(vs);vs.extend(other.matrix_world@v.co for v in other.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in other.data.polygons)
 tree=BVHTree.FromPolygons(vs,fs);buried=[]
 for p in o.data.polygons:
  pts=[o.matrix_world@o.data.vertices[i].co for i in p.vertices];c=sum(pts,Vector())/len(pts)
  near=tree.find_nearest(c)
  if near[3]>.035:continue
  if any(tree.ray_cast(c+d*.00003,d,30)[0]is None for d in dirs):continue
  probes=[c*.2+q*.8 for q in pts]
  if all(all(tree.ray_cast(q+d*.00003,d,30)[0]is not None for d in dirs)for q in probes):buried.append(p.index)
 if buried:
  hi=o.copy();hi.data=o.data.copy();hpcol.objects.link(hi);hi.name='HP R27 occluded '+o.name;hi['high_detail_source']=True;hi['R27_target']=o.name;hi.hide_render=True;hi.hide_set(True);o['R27_rebake']=True
  bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i]for i in buried],context='FACES');bm.to_mesh(o.data);bm.free();results.append({'name':o.name,'removed_faces':buried,'method':'26 directional probes at center and inset vertices, excluding own mesh; all blocked by other meshes'})
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
total=sum(count(o)for o in obs);(O/'Work/OCCLUSION_AUDIT.json').write_text(json.dumps({'total':total,'objects':results,'note':'conservative finite visibility samples; final renders still required'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_VISIBLE_SURFACES.blend'));print('VISIBLE_SURFACES',total,'removed',sum(len(r['removed_faces'])for r in results),flush=True)
