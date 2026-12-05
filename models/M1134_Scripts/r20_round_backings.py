import bpy,json,math
import numpy as np
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild'
for filename in ['Work/GEOMETRY.blend','M1134_R20_EDITABLE.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(O/filename));audit=json.loads((O/'BUILD_AUDIT.json').read_text())
 for j,name in enumerate(['Tube interior shaded cap','Tube interior shaded cap.001']):
  o=bpy.data.objects[name];mouth=bpy.data.objects[['TOW tube mouth','TOW tube mouth.001'][j]];p=np.array([tuple(mouth.matrix_world@v.co)for v in mouth.data.vertices]);axis=np.array(audit['round_tube_repairs'][j]['axis']);c=p.mean(axis=0);d=(p-c)@axis;front=c+axis*(d.max()-.001);radius=audit['round_tube_repairs'][j]['radius_m']*.80
  old=np.array([tuple(o.matrix_world@v.co)for v in o.data.vertices]);oc=old.mean(axis=0);val,vec=np.linalg.eigh((old-oc).T@(old-oc));u=Vector(vec[:,-1]);v=Vector(axis).cross(u).normalized();u=v.cross(Vector(axis)).normalized();oldr=max(np.linalg.norm(old-oc,axis=1));uv=o.data.uv_layers.active;rows=np.array([[np.dot(old[l.vertex_index]-oc,u),np.dot(old[l.vertex_index]-oc,v),1]for l in o.data.loops]);q=np.array([tuple(t.uv)for t in uv.data]);coef=np.linalg.lstsq(rows,q,rcond=None)[0]
  world=[Vector(front)+radius*(math.cos(i*math.tau/18)*u+math.sin(i*math.tau/18)*v)for i in range(18)];me=bpy.data.meshes.new(name+' aligned circular backing');me.from_pydata([o.matrix_world.inverted()@w for w in world],[],[tuple(range(18))]);me.update()
  if (o.matrix_world.to_3x3()@me.polygons[0].normal).dot(Vector(axis))<0:me.polygons[0].flip()
  for m in o.data.materials:me.materials.append(m)
  if filename.endswith('EDITABLE.blend'):
   me.materials.clear();me.materials.append(bpy.data.materials['R20 interior shadow'])
  layer=me.uv_layers.new(name='UV0_CS2')
  for l in me.loops:
   a=l.vertex_index*math.tau/18;layer.data[l.index].uv=tuple(np.array([oldr*math.cos(a),oldr*math.sin(a),1])@coef)
  o.data=me
 if filename.endswith('EDITABLE.blend'):
  groups={}
  for o in bpy.context.scene.objects:
   if o.type=='MESH'and not o.get('high_detail_source'):o.data.calc_loop_triangles();groups[o.get('group','Other')]=groups.get(o.get('group','Other'),0)+len(o.data.loop_triangles)
  audit['groups']=groups;audit['triangles']=sum(groups.values());audit['aligned_round_backings']='18-sided inset circular faces at tube lips, preserving casing and outer tube profile';assert audit['triangles']<7000;(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2));print('Final aligned-backing count',audit['triangles'],flush=True)
 bpy.ops.wm.save_as_mainfile(filepath=str(O/filename))
