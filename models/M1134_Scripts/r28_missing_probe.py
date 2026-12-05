import bpy,json
from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R28_Visual_Correction');bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'))
for o in bpy.context.scene.objects:
 if o.type=='MESH'and o.get('R28_EXPORT')and not o.get('high_detail_source'):
  if not o.data.uv_layers or any(not m.name.startswith('M1134_R28')for m in o.data.materials if m):print('BAD',o.name,o.get('LOD'),len(o.data.polygons),'UV',len(o.data.uv_layers),[m.name for m in o.data.materials],flush=True)
