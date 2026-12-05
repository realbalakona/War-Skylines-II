import bpy
from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R27_Photo_Correction');bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));o=bpy.data.objects['R27 smoke folded support 0'];m=o.data;uv=m.uv_layers.active.data;m.calc_tangents(uvmap=m.uv_layers.active.name)
for p in m.polygons:
 if any(m.loops[i].tangent.length<.9 for i in p.loop_indices):
  print('BEFORE',p.index,'area',p.area,'norm',tuple(p.normal),'hasCustom',m.has_custom_normals,[(i,tuple(m.vertices[m.loops[i].vertex_index].co),tuple(uv[i].uv),tuple(m.loops[i].normal),tuple(m.loops[i].tangent))for i in p.loop_indices],flush=True)
  for i,co in zip(p.loop_indices,[(.001,.001),(.004,.001),(.001,.004)]):uv[i].uv=co
m.free_tangents();m.update();m.calc_tangents(uvmap=m.uv_layers.active.name)
for p in m.polygons:
 if any(m.loops[i].tangent.length<.9 for i in p.loop_indices):print('AFTER',p.index,[(tuple(m.loops[i].normal),tuple(m.loops[i].tangent))for i in p.loop_indices],flush=True)
