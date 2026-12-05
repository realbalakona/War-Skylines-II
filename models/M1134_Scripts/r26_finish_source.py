import bpy,ast,json
import numpy as np
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair';size=2048
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/CORRECTED.blend'))
# The casing itself has twelve-sided 151 mm apertures. A 160 mm decagonal flange
# encloses that outline and its outside row seats in the actual rear face Y=-2.180.
for o in bpy.context.scene.objects:
 if o.name.startswith('Rear tube collar'):
  points=[o.matrix_world@v.co for v in o.data.vertices];cx=(min(v.x for v in points)+max(v.x for v in points))/2;cz=(min(v.z for v in points)+max(v.z for v in points))/2
  for vert,p in zip(o.data.vertices,points):
   if p.y>-2.21:p.x=cx+(p.x-cx)*.160/.153;p.z=cz+(p.z-cz)*.160/.153;p.y=-2.179;vert.co=o.matrix_world.inverted()@p
  o.data.update()
# Retain only the photographed side-cover relief. Bake cage hits around unrelated
# hull corners must not be interpreted as new physical dents or bevels.
t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'footprint','exec'))
hull=bpy.data.objects['Continuous angular welded hull'];im=bpy.data.images.get('M1134_R26_Hull_Normal');raw=np.empty(size*size*4,np.float32);im.pixels.foreach_get(raw);raw=raw.reshape(size,size,4);result=np.ones_like(raw);result[:,:,:3]=(.5,.5,1);mask=np.zeros((size,size),bool)
def keep(y,x,p):
 allowed=np.zeros(len(p),bool)
 for sign,cy,cz,w,h in [(-1,-.10,1.39,.86,.27),(-1,-1.85,1.40,1.42,.25),(1,-2.05,1.40,1.50,.29),(1,-.72,1.42,.38,.20)]:allowed|=(p[:,0]*sign>1)&(abs(p[:,1]-cy)<w/2+.020)&(abs(p[:,2]-cz)<h/2+.020)
 yy=y[allowed];xx=x[allowed];result[yy,xx]=raw[yy,xx];mask[yy,xx]=True
footprint(hull,keep)
for step in range(20):
 before=mask.copy()
 for dy,dx in [(1,0),(-1,0),(0,1),(0,-1)]:
  take=(~mask)&np.roll(before,(dy,dx),(0,1))
  if dy==1:take[0]=False
  if dy==-1:take[-1]=False
  if dx==1:take[:,0]=False
  if dx==-1:take[:,-1]=False
  result[take]=np.roll(result,(dy,dx),(0,1))[take];mask[take]=True
im.pixels.foreach_set(result.ravel());im.save();(O/'Work/LOCAL_BAKE_FILTER.json').write_text(json.dumps({'retained':'four existing side cover regions plus 20 px padding','removed':'unintended cross-surface cage hits at plain hull corners','rear_flange_outer_radius_m':.160,'rear_flange_seat_y_m':-2.179},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/CORRECTED.blend'));print('SOURCE_FINISHED',flush=True)
