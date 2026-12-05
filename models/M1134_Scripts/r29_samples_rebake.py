import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()}
for label,parts,size,cage in[('WheelSample',[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']],2048,.025),('LampSample',[o for o in L.runtime()if any(k in o.name for k in['retained R19 reflector','D profile amber','rounded headlamp bowl','D shaped indicator frame'])],1024,.04)]:
 ims=L.baked_pair(label,parts,sources,size,cage=cage);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_SAMPLES_BAKED.blend'));L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1600;L.s.render.resolution_y=1200
for name,t,off,z in[('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Tread',(-1.3,2.05,.65),(-4,4,1.8),1.5),('Lamp',(-1.1,2.7,1.8),(-3,7,2),1.4)]:L.render('R29_Sample_'+name,t,off,z)
for m in [m for o in L.runtime()for m in o.data.materials if m and m.name.startswith('M1134_R29_')]:
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=0
L.render('R29_Sample_Wheel_NormalOff',(-1.3,2.05,.55),(-6,1.8,1),1.35);L.render('R29_Sample_Lamp_NormalOff',(-1.1,2.7,1.8),(-3,7,2),1.4)
print('R29_SAMPLES_RENDERED_BEFORE_PROPAGATION',flush=True)
