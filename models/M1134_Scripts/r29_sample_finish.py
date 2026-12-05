import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R29 maintained painted metal'];profile=[(.178,.290,24),(.178,.275,24),(.148,.205,8),(.163,.195,8),(.150,.140,8),(.175,.085,8)]
for side in['L','R']:
 ob=bpy.data.objects[f'Wheel_{side}1_Rim'];c=ob.location.copy();axis=Vector((-1,0,0))if side=='L'else Vector((1,0,0));counts=[n for d,r,n in profile];rings=[i for i,n in enumerate(counts)for j in range(n)];starts=set([sum(counts[:i])for i in range(len(counts))]);ns=[]
 for v in ob.data.vertices:
  k=rings[v.index];p=ob.matrix_world@v.co;p+=axis*(profile[k][0]-(p-c).dot(axis));v.co=ob.matrix_world.inverted()@p
 ob.data.update()
 for f in ob.data.polygons:
  k=min(rings[i]for i in f.vertices)
  for li in f.loop_indices:
   p=ob.matrix_world@ob.data.vertices[ob.data.loops[li].vertex_index].co-c;rad=(p-axis*p.dot(axis)).normalized()
   if k==5:n=axis
   else:dd=profile[k+1][0]-profile[k][0];dr=profile[k+1][1]-profile[k][1];n=(axis*(-dr)+rad*dd).normalized()
   ns.append(ob.matrix_world.to_3x3().inverted()@n)
 ob.data.normals_split_custom_set(ns);base=L.copyhigh(ob);base.data.materials.clear();base.data.materials.append(paint);old=P[ob.name];P[ob.name]=[base.name]+old[1:];bt=BVHTree.FromPolygons([ob.matrix_world@v.co for v in ob.data.vertices],[p.vertices[:]for p in ob.data.polygons])
 for n in P[ob.name][1:]:
  h=bpy.data.objects[n];ps=[h.matrix_world@v.co for v in h.data.vertices];cc=sum(ps,Vector())/len(ps);radial=((cc-c)-axis*(cc-c).dot(axis)).length
  if radial>.18:
   hit=bt.ray_cast(cc+axis*2,-axis,4)[0]
   if hit:
    offset=.0002 if'washer'in h.name else .0014;lowest=min((p-c).dot(axis)for p in ps);h.location+=axis*((hit-c).dot(axis)+offset-lowest)
 # Split only the target's manufactured courses. The auto cage must not
 # average normals across the re-entrant lip and hit its opposite wall.
 oldme=ob.data;verts=[];faces=[];lookup={};custom=[];courses=[];seams=[]
 for f in oldme.polygons:
  course=min(rings[i]for i in f.vertices);ids=[]
  for li in f.loop_indices:
   i=oldme.loops[li].vertex_index;key=(i,course)
   if key not in lookup:
    lookup[key]=len(verts);verts.append(oldme.vertices[i].co.copy())
    if i in starts:seams.append(lookup[key])
   ids.append(lookup[key]);custom.append(oldme.corner_normals[li].vector.copy())
  faces.append(ids);courses.append(course)
 me=bpy.data.meshes.new('R29 rim with split manufactured cage courses');me.from_pydata(verts,[],faces);me.materials.append(paint);me.update()
 for f in me.polygons:f.use_smooth=True
 me.normals_split_custom_set(custom);attr=me.attributes.new(name='R29_course',type='INT',domain='FACE')
 for item,value in zip(attr.data,courses):item.value=value
 ob.data=me;ob['R29_seam_vertices']=seams
 # Preserve the raised lettering but use the same rubber compound throughout.
 tire=bpy.data.objects[f'Wheel_{side}1_Tire']
 for name in P[tire.name]:
  if'tire marking'in name:
   h=bpy.data.objects[name];h.data.materials.clear();h.data.materials.append(bpy.data.materials['R29 tire rubber compound'])
(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'))
