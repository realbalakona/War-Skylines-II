import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_FINAL_GEOMETRY.blend'));P=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R28 maintained tan paint']
for name in list(P):
 if any(k in name for k in ['rounded headlamp bowl','D shaped indicator frame']):
  o=bpy.data.objects[name];hp=L.copyhigh(o);hp.data.materials.clear();hp.data.materials.append(paint);P[name]=[hp.name]
 if name.endswith('_Rim')and '1_'in name:
  axis=Vector((-1,0,0))if'_L'in name else Vector((1,0,0))
  for n in P[name]:
   h=bpy.data.objects[n]
   if 'fastener'in n:
    coords=[h.matrix_world@v.co for v in h.data.vertices];d=min(p.dot(axis)for p in coords)
    for v in h.data.vertices:
     p=h.matrix_world@v.co;p-=axis*((p.dot(axis)-d)*.6);v.co=h.matrix_world.inverted()@p
for o in bpy.data.objects:
 if o.type=='MESH'and o.name.startswith('HP R28 smooth D amber'):
  for f in o.data.polygons:f.use_smooth=True
  o.data.normals_split_custom_set([(0,1,0)]*len(o.data.loops))
# Extend the tread rhythm over the shoulder using correctly outward source blocks.
rubber=bpy.data.materials['R28 tire rubber']
for side in ['L','R']:
 target=f'Wheel_{side}1_Tire';c=bpy.data.objects[target].location.copy();axis=Vector((-1,0,0))if side=='L'else Vector((1,0,0));u=Vector((0,1,0));v=axis.cross(u)
 for j in range(40):
  a=(j+.25)*math.tau/40;rad=u*math.cos(a)+v*math.sin(a);t=-u*math.sin(a)+v*math.cos(a);c0=c+axis*.142+rad*.527;n=(axis*.55+rad*.835).normalized();A=axis*.835-rad*.55;B=-t
  vs=[c0+A*x+B*y+n*z for x,y,z in[(-.024,-.024,-.003),(.024,-.024,-.003),(.024,.024,-.003),(-.024,.024,-.003),(-.024,-.024,.003),(.024,-.024,.003),(.024,.024,.003),(-.024,.024,.003)]]
  h=L.mesh('HP R28 shoulder tread lug',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],rubber,hp=True);P[target].append(h.name)
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_FINAL_GEOMETRY.blend'))
sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()}
for label,parts,size in [('WheelSample',[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']],2048),('LampSample',[o for o in L.runtime()if any(k in o.name for k in['retained R19 reflector','D profile amber','rounded headlamp bowl','D shaped indicator frame'])],1024)]:
 ims=L.baked_pair(label,parts,sources,size,cage=.012);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_SAMPLES_BAKED.blend'));L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1600;L.s.render.resolution_y=1200
for name,t,off,z in [('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Headlamp',(-1.1,2.7,1.8),(-3,7,2),1.4)]:L.render('R28_Sample_'+name,t,off,z)
print('R28_REFINED_SAMPLES_COMPLETE',flush=True)
