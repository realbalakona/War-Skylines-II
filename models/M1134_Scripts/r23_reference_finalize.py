"""Use the two photographed retainers / three bays, and give their edges actual thickness."""
import bpy,json,math,numpy as np,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/FITTED.blend'));s=bpy.context.scene
def count():
 total=0
 for o in s.objects:
  if o.type=='MESH'and not o.get('high_detail_source'):o.data.calc_loop_triangles();total+=len(o.data.loop_triangles)
 return total
before=count();audit=json.loads((O/'BUILD_AUDIT.json').read_text())
for o in list(s.objects):
 if o.type!='MESH'or o.get('high_detail_source')or not o.name.startswith(('Rack full depth vertical retainer','Rack retainer seated foot')):continue
 y=sum(v.co.y for v in o.data.vertices)/len(o.data.vertices)
 if abs(y+1.95)<.08:
  bpy.data.objects.remove(o,do_unlink=True);continue
 desired=-2.72 if y<-2 else-1.55;dy=desired-y
 for v in o.data.vertices:v.co.y+=dy
 for name in audit['source_names'].get(o.name,[]):
  h=bpy.data.objects.get(name)
  if h:
   for v in h.data.vertices:v.co.y+=dy
 # Add the two 6-mm folded-strip edge faces; keep the original front and returns.
 if o.name.startswith('Rack full depth vertical retainer'):
  old=o.data;vs=[tuple(v.co)for v in old.vertices];fs=[tuple(f.vertices)for f in old.polygons];base=len(vs)
  for index in [1,2,5,6]:p=Vector(vs[index]);p.x-=math.copysign(.006,p.x);vs.append(tuple(p))
  fs +=[(1,2,base+1,base),(5,base+2,base+3,6)];me=bpy.data.meshes.new('Retainer with real folded edges');me.from_pydata(vs,[],fs);me.materials.append(old.materials[0]);uv=me.uv_layers.new(name='UV0_CS2')
  for i,l in enumerate(old.loops):uv.data[i].uv=old.uv_layers.active.data[i].uv
  for face in me.polygons[len(old.polygons):]:
   for i,index in enumerate(face.loop_indices):uv.data[index].uv=(.998+.0007*math.cos(i*math.tau/4),.002+.0007*math.sin(i*math.tau/4))
  o.data=me
m=bpy.data.materials['M1134_R23_Details']
for node in m.node_tree.nodes:
 if node.type!='TEX_IMAGE'or node.label not in ['BaseColor','Normal','Roughness','Metallic','Coat']:continue
 im=node.image;w,h=im.size;pixels=np.empty(w*h*4,np.float32);im.pixels.foreach_get(pixels);arr=pixels.reshape(h,w,4)
 value={'BaseColor':(.37,.285,.155),'Normal':(.5,.5,1),'Roughness':(.65,.65,.65),'Metallic':(0,0,0),'Coat':(0,0,0)}[node.label];arr[:8,-8:,:3]=value;im.pixels.foreach_set(arr.ravel());im.update();im.filepath_raw=str(P/f'M1134_R23_Details_{node.label}.png');im.file_format='PNG';im.save()
after=count();assert after<7000;(O/'REFERENCE_FINALIZATION.json').write_text(json.dumps({'reference':'PP033/PP042','interior_retainers_per_side':2,'structural_bays_per_side':3,'retainer_edge_thickness_m':.006,'before_triangles':before,'after_triangles':after,'change':after-before},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/FITTED.blend'));print('R23 reference-retainer finalization',after,flush=True)
