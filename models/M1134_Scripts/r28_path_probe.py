import bpy,json
from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R28_Visual_Correction');bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'))
for m in {m for o in bpy.context.scene.objects if o.type=='MESH'and o.get('R28_EXPORT')and not o.get('high_detail_source')and len(o.data.polygons)for m in o.data.materials if m}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:print(m.name,n.image.name,'PATH',repr(n.image.filepath),'SIZE',list(n.image.size),flush=True)
