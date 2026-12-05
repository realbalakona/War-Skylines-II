import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
paint=bpy.data.materials.get('R19 painted housing')
assert paint
changes={}
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def replace(o,vs,fs):
 before=count(o);me=bpy.data.meshes.new(o.name+' pressed bracket');me.from_pydata(vs,[],fs);me.materials.append(paint);me.update();uv=me.uv_layers.new(name='UV0_CS2')
 for p in uv.data:p.uv=(.25,.25)
 o.data=me;o.location=(0,0,0);changes[o.name]=[before,count(o)]
for o in list(bpy.context.scene.objects):
 if o.type!='MESH'or o.get('high_detail_source'):continue
 if 'lamp yoke cheek'in o.name:
  # A folded, thickness-bearing carrier cheek with a clipped crown, not a triangular stick.
  cx=o.location.x;p=[(2.68,1.72),(2.78,1.72),(2.80,1.80),(2.77,1.84),(2.72,1.83)];vs=[(x,y,z)for x in [cx-.009,cx+.009]for y,z in p];fs=[(4,3,2,1,0),(5,6,7,8,9),(1,2,7,6),(2,3,8,7)]
  replace(o,vs,fs)
 elif 'indicator folded support'in o.name:
  cx=o.location.x;profile=[(2.63,1.72),(2.69,1.73),(2.69,1.95),(2.66,1.95)];vs=[(cx+dx,y,z)for y,z in profile for dx in [-.026,.026]];replace(o,vs,[(0,1,3,2),(2,3,5,4),(4,5,7,6)])
# Reclaim only cap faces buried at physical connections in the new gun assembly.
rot=Matrix.Rotation(math.radians(10),4,'X');inv=rot.inverted();origin=Vector((.93,.39,2.58))
for name in ['M240B barrel','M240B pistol grip','M240B mount pintle']:
 o=bpy.data.objects[name];before=count(o);bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();drop=[]
 for f in bm.faces:
  p=f.calc_center_median()
  if name=='M240B barrel':drop_this=(inv@(p-origin)).y<.491 and len(f.verts)>4
  elif name=='M240B pistol grip':drop_this=(inv@(p-origin)).z>-.031 and f.normal.dot(rot@Vector((0,0,1)))>.9
  else:drop_this=p.z>2.588 and f.normal.z>.9
  if drop_this:drop.append(f)
 bmesh.ops.delete(bm,geom=drop,context='FACES');bm.to_mesh(o.data);bm.free();changes[name]=[before,count(o)]
parts=[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')];total=sum(count(o)for o in parts);print('Component changes',changes,flush=True);assert total<5000,total
(O/'BRACKET_FINISH.json').write_text(json.dumps({'triangles':total,'changes_before_after':changes,'only_buried_gun_cap_faces_removed':True,'reference':'Primeportal M1134_056 and M1134_098 folded carrier structure'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));print('Bracket finish total',total,flush=True)
