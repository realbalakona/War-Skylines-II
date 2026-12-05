import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY.blend'));s=bpy.context.scene
new=[];paint=bpy.data.materials['R22 tan paint'];steel=bpy.data.materials['R22 dark exposed metal'];saved=[];t=ast.parse((R/'Scripts/r22_build.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['count','mesh','tube','remove']],type_ignores=[]),'helpers','exec'))
def source(o):
 hp=o.copy();hp.data=o.data.copy();s.collection.objects.link(hp);hp.name='HP R22 '+o.name;hp['high_detail_source']=True;hp.hide_render=True;hp.hide_set(True);return hp
def reset(o,vs,fs):
 before=len(o.data.loop_triangles);me=bpy.data.meshes.new(o.name+' efficient');me.from_pydata([tuple(v)for v in vs],[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.materials.append(o.data.materials[0]);o.data=me;o['R22_atlas']=True
 for p in me.polygons:p.use_smooth=len(p.vertices)<=4
 me.calc_loop_triangles();saved.append({'object':o.name,'before':before,'after':len(me.loop_triangles)})
def rings(o,oldn,newn,rows,apex=False):
 source(o);pts=[o.matrix_world@v.co for v in o.data.vertices];start=1 if apex else 0;vs=[]
 for row in range(rows):
  p=pts[start+row*oldn:start+(row+1)*oldn];c=sum(p,Vector())/oldn;u=p[0]-c;v=((p[1]-c)-u*math.cos(math.tau/oldn))/math.sin(math.tau/oldn);vs.extend(c+u*math.cos(i*math.tau/newn)+v*math.sin(i*math.tau/newn)for i in range(newn))
 fs=[]
 if apex:vs=[pts[0]]+vs;fs=[(0,i+1,(i+1)%newn+1)for i in range(newn)]
 off=1 if apex else 0
 fs +=[(off+j*newn+i,off+(j+1)*newn+i,off+(j+1)*newn+(i+1)%newn,off+j*newn+(i+1)%newn)for j in range(rows-1)for i in range(newn)];o.matrix_world.identity();reset(o,vs,fs)
before=sum(count().values())
rings(bpy.data.objects['Rotating substantial cupola upper rim'],24,16,5)
rings(bpy.data.objects['Fixed cupola lower bearing seat'],12,8,4)
rings(bpy.data.objects['Short stepped pintle'],12,8,4)
for name in ['Mount transverse pivot','Mount pivot recessed cap','Mount pivot recessed cap.001']:rings(bpy.data.objects[name],10,8,2)
for side in ['R','L']:rings(bpy.data.objects[side+' rounded headlamp bowl'],24,20,4,True)
for name in ['TOW tube mouth','TOW tube mouth.001']:rings(bpy.data.objects[name],18,16,3)
for name in ['Rear tube collar','Rear tube collar.001']:rings(bpy.data.objects[name],12,10,2)
for name,oldn,newn,rows in [('M240B exterior trigger guard',5,4,5),('Pintle lock handle',6,4,3)]:rings(bpy.data.objects[name],oldn,newn,rows)
# Keep the lid's complete perimeter; move the shallow pressed-panel inset to the normal bake.
o=bpy.data.objects['Documented open hatch lid'];source(o);p=[o.matrix_world@v.co for v in o.data.vertices];n=23;vs=p[:n*3];fs=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)for j in range(2)for i in range(n)]+[tuple(range(2*n,3*n)),tuple(reversed(range(n)))];o.matrix_world.identity();reset(o,vs,fs)
# Tube wall thickness at this tiny diameter is baked from the retained local hollow source.
for o in list(s.objects):
 if o.type=='MESH'and not o.get('high_detail_source')and o.name.startswith('External smoke launch tube'):
  source(o);p=[v.co.copy()for v in o.data.vertices];n=6;vs=p[:2*n];fs=[(i,n+i,n+(i+1)%n,(i+1)%n)for i in range(n)]+[tuple(range(n,2*n))];reset(o,vs,fs)
for o in list(s.objects):
 if o.type=='MESH'and not o.get('high_detail_source')and o.name.startswith('Smoke tube inset shadow'):source(o);remove(o)
# Round tail lenses use the same shallow housings; fine optics are baked.
for o in list(s.objects):
 if o.type=='MESH'and o.name.startswith('Rear red lens'):
  source(o);p=[o.matrix_world@v.co for v in o.data.vertices];c=sum(p,Vector())/len(p);rx=(max(v.x for v in p)-min(v.x for v in p))/2;rz=(max(v.z for v in p)-min(v.z for v in p))/2;vs=[c+Vector((rx*math.cos(i*math.tau/8),0,rz*math.sin(i*math.tau/8)))for i in range(8)];o.matrix_world.identity();reset(o,vs,[tuple(reversed(range(8)))])
# Front shackles get a reference-shaped curved U rather than three independent blocks.
for o in list(s.objects):
 if o.type=='MESH'and o.name.startswith('Towing shackle'):remove(o)
for x in [-.74,.74]:
 tube('Rounded front towing shackle',[(x-.075,3.51,1.13),(x-.085,3.55,1.00),(x,3.56,.965),(x+.085,3.55,1.00),(x+.075,3.51,1.13)],.022,steel,n=3,reference='PP032')
# The middle old tile was a duplicate inside the newly documented viewer housing.
for name in ['Driver angled vision housing.001','Driver vision glass.001']:remove(name)
for name in ['Gunner hatch grab handle','Loader hatch handle']:
 ob=bpy.data.objects[name]
 for v in ob.data.vertices:v.co.z+=.031
 if ob.get('tube_points'):
  pts=json.loads(ob['tube_points']);ob['tube_points']=json.dumps([[x,y,z+.031]for x,y,z in pts])
tube('Rear loader hinge spring envelope',[(-.20,-3.012,2.188),(.20,-3.012,2.188)],.028,steel,n=6,reference='AFV rear/rearhatch1')
# Reuse the existing silhouette while baking meaningful receiver/stock relief in this pass.
for name in ['M240B shaped lower receiver','M240B separate top feed cover','M240B contoured fixed stock','M240B shaped pistol grip']:
 ob=bpy.data.objects[name];source(ob);ob['R22_atlas']=True
for ob in list(s.objects):
 if ob.type=='MESH'and not ob.get('high_detail_source')and(ob.get('group')=='Driver'or ob.name in ['Upper glacis access plate','Rear armored ramp','Ramp pedestrian access','Rear access latch']or ob.name.startswith('Ramp hinge')or ob.name.startswith('Rear tail lamp housing')or ob.name.startswith('Rear clear lens')):
  source(ob);ob['R22_atlas']=True
counts=count();total=sum(counts.values());print('R22 allocated',total,'reclaimed',before-total,flush=True)
for item in saved:print(item,flush=True)
audit=json.loads((O/'BUDGET_AUDIT.json').read_text());audit['allocated_total']=total;audit['controlled_reallocation']=saved;audit['objects_after']=counts;(O/'BUDGET_AUDIT.json').write_text(json.dumps(audit,indent=2));assert total<7000
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'))
