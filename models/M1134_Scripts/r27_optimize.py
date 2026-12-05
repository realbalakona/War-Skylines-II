import bpy,bmesh,json,math,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction'
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_RETOPOLOGY.blend'));s=bpy.context.scene
hpcol=bpy.data.collections.new('R27_HIGH_DETAIL_DO_NOT_EXPORT');s.collection.children.link(hpcol);rows=[]
def tree(me,T):return BVHTree.FromPolygons([T@v.co for v in me.vertices],[tuple(p.vertices)for p in me.polygons])
def count(me):me.calc_loop_triangles();return len(me.loop_triangles)
for im in bpy.data.images:
 if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB'
 elif any(k in im.name for k in ['Normal','MaskMap','Roughness','Metallic','ControlMask']):im.colorspace_settings.name='Non-Color'
for o in list(s.objects):
 if o.type!='MESH'or o.get('high_detail_source')or o.get('R27_rebake'):continue
 oldn=count(o.data)
 if oldn<=16 or o.get('group')in ['Wheels','Hull','R27 smoke','R27 racks']or any(k in o.name for k in ['Receiver supported','Rear tube collar','TOW tube','TOW dark','ETS pitched twin enclosure','continuous winch rope']):continue
 original=o.data.copy();originaltree=tree(original,o.matrix_world);length=max(o.dimensions);limit=.002 if length<.12 else .005 if length<.5 else .010
 chosen=None
 for ratio in [.35,.5,.65,.8]:
  o.data=original.copy();bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Local fitted reduction trial','DECIMATE');mod.ratio=ratio;mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  me=o.data;n=count(me)
  if n<8 or n>=oldn:continue
  tr=tree(me,o.matrix_world)
  err=max([originaltree.find_nearest(o.matrix_world@v.co)[3]for v in me.vertices]+[tr.find_nearest(o.matrix_world@v.co)[3]for v in original.vertices])
  if err<=limit:chosen=(me.copy(),n,err,ratio);break
 if chosen:
  hi=o.copy();hi.data=original;hi.name='HP R27 original '+o.name;hpcol.objects.link(hi);hi.hide_render=True;hi.hide_set(True);hi['high_detail_source']=True;hi['R27_target']=o.name
  o.data=chosen[0];o['R27_rebake']=True;o['R27_source']=hi.name
  rows.append({'name':o.name,'before':oldn,'after':chosen[1],'saved':oldn-chosen[1],'max_sample_surface_error_m':chosen[2],'limit_m':limit,'local_ratio':chosen[3]})
 else:o.data=original
runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];total=sum(count(o.data)for o in runtime)
(O/'Work/TARGETED_REDUCTION.json').write_text(json.dumps({'total':total,'saved':sum(x['saved']for x in rows),'method':'independent component reductions accepted only by bidirectional sampled surface-distance limits; wheels/hull/holes/smoke/critical contacts excluded; retained originals for rebaking','objects':rows},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_BUDGET_STUDY.blend'));print('REDUCTION_STUDY',total,'saved',sum(x['saved']for x in rows),flush=True)
