import bpy,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
bpy.ops.wm.open_mainfile(filepath=str(L.O/'Work/R28_BAKED.blend'));L.studio();L.s.cycles.samples=16;L.s.render.resolution_x=1600;L.s.render.resolution_y=1100
for n,t,off,z in[('Main',(0,0,1.7),(-8,11,6),8.2),('Launcher',(-.1,-1.2,3),(5,-7,2),2.7),('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('ToolBoard',(-1.35,-2.02,1.4),(-8,0,.3),2.65),('Rear',(0,-3.2,1.27),(-4,-8,2),3.4)]:L.render('R28_Baked_'+n,t,off,z)
