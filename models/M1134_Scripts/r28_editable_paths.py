import bpy,json
from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R28_Visual_Correction');bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));bad=[]
for im in bpy.data.images:
 if im.source=='FILE'and not Path(bpy.path.abspath(im.filepath)).is_file():bad.append({'image':im.name,'path':im.filepath,'users':im.users,'packed':bool(im.packed_file)})
print('MISSING_PATHS',bad,flush=True)
