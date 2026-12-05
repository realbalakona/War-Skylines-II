import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R29 maintained painted metal'];rubber=bpy.data.materials['R29 tire rubber compound'];rim=[(.178,.29,24),(.178,.275,24),(.148,.205,12),(.163,.195,12),(.15,.14,8),(.175,.085,8)];tire=[(-.17,.47,4),(-.11,.55,12),(.105,.55,20),(.165,.505,16),(.177,.275,24)]
for side in['L','R']:
 for kind,profile in[('Tire',tire),('Rim',rim)]:
  ob=bpy.data.objects[f'Wheel_{side}1_{kind}'];c=ob.location.copy();axis=Vector((-1,0,0))if side=='L'else Vector((1,0,0));new=L.lathe('R29 corrected representative',c,axis,profile,rubber if kind=='Tire'else paint,kind=='Rim');new.data.transform(ob.matrix_world.inverted());ob.data=new.data;bpy.data.objects.remove(new,do_unlink=True);ob['R28_profile_counts']=[n for d,r,n in profile]
  if kind=='Tire':ob['R29_tire_profile']=json.dumps(profile);continue
  rings=[i for i,(_,_,n)in enumerate(profile)for j in range(n)];starts=set(sum((list(range(sum(n for d,r,n in profile[:i]),sum(n for d,r,n in profile[:i])+1))for i in range(len(profile))),[]));ns=[]
  for f in ob.data.polygons:
   k=min(rings[i]for i in f.vertices)
   for li in f.loop_indices:
    p=ob.matrix_world@ob.data.vertices[ob.data.loops[li].vertex_index].co-c;rad=(p-axis*p.dot(axis)).normalized()
    if k==len(profile)-1:n=axis
    else:dd=profile[k+1][0]-profile[k][0];dr=profile[k+1][1]-profile[k][1];n=(axis*(-dr)+rad*dd).normalized()
    ns.append(ob.matrix_world.to_3x3().inverted()@n)
  ob.data.normals_split_custom_set(ns);h=L.copyhigh(ob);h.data.materials.clear();h.data.materials.append(paint);P[ob.name]=[h.name]+P[ob.name][1:]
  # Duplicate target course boundary vertices so each hard profile uses its
  # own bake cage. Geometry and triangle count are unchanged by this split.
  old=ob.data;vs=[];fs=[];lookup={};normal=[];courses=[];seams=[]
  for f in old.polygons:
   k=min(rings[i]for i in f.vertices);ids=[]
   for li in f.loop_indices:
    i=old.loops[li].vertex_index;key=(i,k)
    if key not in lookup:
     lookup[key]=len(vs);vs.append(old.vertices[i].co.copy())
     if i in starts:seams.append(lookup[key])
    ids.append(lookup[key]);normal.append(old.corner_normals[li].vector.copy())
   fs.append(ids);courses.append(k)
  me=bpy.data.meshes.new('R29 profile course cage target');me.from_pydata(vs,[],fs);me.materials.append(paint);me.update()
  for f in me.polygons:f.use_smooth=len(f.vertices)<=4
  me.normals_split_custom_set(normal);attr=me.attributes.new(name='R29_course',type='INT',domain='FACE')
  for item,value in zip(attr.data,courses):item.value=value
  ob.data=me;ob['R29_seam_vertices']=seams
 for kind in['Tire','Rim']:
  ob=bpy.data.objects[f'Wheel_{side}1_{kind}'];L.select([ob]);m=ob.modifiers.new('R29 final sample triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
 assert L.tri(bpy.data.objects[f'Wheel_{side}1_Tire'])+L.tri(bpy.data.objects[f'Wheel_{side}1_Rim'])==274
(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));print('SAMPLE_REALLOCATION_274_PER_WHEEL',flush=True)
