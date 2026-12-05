import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));P=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R28 maintained tan paint'];rubber=bpy.data.materials['R28 tire rubber'];tire=[(-.17,.47,4),(-.11,.55,16),(.105,.55,24),(.165,.505,24),(.177,.275,24)];rim=[(.178,.29,24),(.178,.275,24),(.15,.255,8),(.055,.145,8),(.125,.085,8)]
for o in L.runtime():
 if o.get('group')!='Wheels':continue
 axis=Vector((-1,0,0))if o.location.x<0 else Vector((1,0,0));prof=tire if o.name.endswith('Tire')else rim;new=L.lathe('Mated wheel opening repair',o.location,axis,prof,rubber if o.name.endswith('Tire')else paint,o.name.endswith('Rim'));new.data.transform(o.matrix_world.inverted());o.data=new.data;bpy.data.objects.remove(new,do_unlink=True);o['R28_profile_counts']=[n for d,r,n in prof]
 if o.name.endswith('Rim'):
  ring=[i for i,(_,_,n)in enumerate(prof)for j in range(n)];ns=[]
  for f in o.data.polygons:
   course=min(ring[i]for i in f.vertices)
   for li in f.loop_indices:
    p=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co-o.location;rad=(p-axis*p.dot(axis)).normalized()
    if course==4:n=axis
    else:dd=prof[course+1][0]-prof[course][0];dr=prof[course+1][1]-prof[course][1];n=(axis*(-dr)+rad*dd).normalized()
    ns.append(o.matrix_world.to_3x3().inverted()@n)
  o.data.normals_split_custom_set(ns)
  if '1_'in o.name:
   h=L.copyhigh(o);h.data.materials.clear();h.data.materials.append(paint);P[o.name]=[h.name]+[n for n in P[o.name]if any(k in n for k in['fastener','center recess'])]
 # Freeze before normal bake.
 L.select([o]);mod=o.modifiers.new('Wheel fixed triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
reps=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']];sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()};ims=L.baked_pair('Wheels',reps,sources,2048,cage=.012);old=bpy.data.materials['M1134_R28_Wheels'];old.name+=' pre-mating repair';m=L.material_maps('Wheels',ims);m.name='M1134_R28_Wheels'
for side in['L','R']:
 for kind in['Tire','Rim']:
  rep=bpy.data.objects[f'Wheel_{side}1_{kind}']
  for i in[1,2,3,4]:
   ob=bpy.data.objects[f'Wheel_{side}{i}_{kind}']
   if i!=1:
    uv=ob.data.uv_layers.new(name='UV0_CS2')
    for a,b in zip(uv.data,rep.data.uv_layers.active.data):a.uv=b.uv
   ob.data.materials.clear();ob.data.materials.append(m)
# Save corrected editable source; lower LODs keep their already baked distance representations.
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));assert sum(L.tri(o)for o in L.runtime())==6999
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.hide_render=o.get('high_detail_source')or o.get('LOD',0)!=0;o.hide_set(bool(o.hide_render))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));L.studio();L.s.cycles.samples=12;L.s.render.resolution_x=1400;L.s.render.resolution_y=1000;L.render('R28_MatedWheel_Check',(-1.3,2.05,.55),(-6,1.8,1),1.35);print('MATED_WHEEL_TRI_BUDGET_6999',flush=True)
