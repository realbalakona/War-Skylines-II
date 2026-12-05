import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_FINAL_GEOMETRY.blend'));pairs=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());sources={k:[bpy.data.objects[n]for n in names]for k,names in pairs.items()};groups=[('WheelSample',[bpy.data.objects[f'Wheel_{side}1_{kind}']for side in['L','R']for kind in['Tire','Rim']],2048),('LampSample',[o for o in L.runtime()if any(k in o.name for k in['retained R19 reflector','D profile amber','rounded headlamp bowl','D shaped indicator frame'])],1024),('ToolBoardSample',[bpy.data.objects['R27 port pioneer tool carrier']],1024)]
for label,parts,size in groups:
 ims=L.baked_pair(label,parts,sources,size,cage=.045);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_SAMPLES_BAKED.blend'));L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1600;L.s.render.resolution_y=1200
for name,t,off,z in [('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Headlamp',(-1.1,2.7,1.8),(-3,7,2),1.4),('ToolBoard',(-1.35,-2.02,1.40),(-8,0,.3),2.65)]:L.render('R28_Sample_'+name,t,off,z)
print('R28_SAMPLES_BAKED_AND_RENDERED',flush=True)
