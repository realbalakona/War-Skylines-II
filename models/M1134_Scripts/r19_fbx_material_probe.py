import bpy
from pathlib import Path
P=Path(r'%USERPROFILE%\Downloads\AT_Asset_Pair\M1134_R19_Focused_Rebuild');bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(P/'CS2_Import/M1134_R19_LOD0.fbx'))
for m in bpy.data.materials:
 if not m.use_nodes:continue
 print('MAT',m.name)
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE':print(n.name,n.image.name if n.image else None,n.image.has_data if n.image else None,n.image.filepath if n.image else None)
 print('NORMAL',[(l.from_node.type,l.from_node.name)for l in m.node_tree.nodes['Principled BSDF'].inputs['Normal'].links])
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Verification/Unverified_FBX.blend'))
