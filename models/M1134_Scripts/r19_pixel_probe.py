import bpy
from pathlib import Path
P=Path(r'%USERPROFILE%\Downloads\AT_Asset_Pair\M1134_R19_Focused_Rebuild');bpy.ops.wm.open_mainfile(filepath=str(P/'Verification/LOD0_FBX_Reimport.blend'))
for name in ['Cupola projecting upper rim','Commander hatch handle0','R main lamp bowl']:
 o=bpy.data.objects.get(name);print('OBJ',name)
 for m in o.data.materials:
  print('MAT',m.name)
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:print(n.image.name,n.image.size[:],tuple(n.image.pixels[:4]),n.image.colorspace_settings.name,n.image.filepath)
