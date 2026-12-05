import bpy
from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R27_Photo_Correction')
for lod in range(3):
 bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'))
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  m=o.data;m.calc_tangents(uvmap=m.uv_layers.active.name)
  for p in m.polygons:
   if any(m.loops[i].tangent.length<.9 for i in p.loop_indices):
    vs=[m.vertices[i].co for i in p.vertices];print('BAD',lod,o.name,p.index,'area',p.area,'minedge',min((a-b).length for i,a in enumerate(vs)for b in vs[i+1:]),flush=True)
