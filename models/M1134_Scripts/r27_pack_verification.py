import bpy
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction'
for lod in range(3):
 p=O/f'Verification/LOD{lod}_FBX_Reimport.blend';bpy.ops.wm.open_mainfile(filepath=str(p))
 for im in bpy.data.images:
  if im.source=='FILE':
   source=Path(bpy.path.abspath(im.filepath));assert source.exists();im.pack();im.filepath=bpy.path.relpath(str(source))
 bpy.ops.wm.save_as_mainfile(filepath=str(p))
print('PORTABLE_VERIFICATION_SCENES_PACKED',flush=True)
