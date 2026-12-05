"""Make final editable references local, without reloading or rewriting image pixels."""
import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O.resolve();file=O/'M1134_R29_EDITABLE.blend';bpy.ops.wm.open_mainfile(filepath=str(file));rows=[]
for im in bpy.data.images:
 if im.source!='FILE':continue
 p=Path(bpy.path.abspath(im.filepath)).resolve();assert p.is_relative_to(O)and p.is_file(),(im.name,p);assert im.packed_file,im.name
 old=im.filepath;im.filepath=bpy.path.relpath(str(p),start=str(O));rows.append({'image':im.name,'relative_path':im.filepath,'packed':True})
bpy.ops.wm.save_as_mainfile(filepath=str(file));(O/'EDITABLE_RELATIVE_PATHS.json').write_text(json.dumps(rows,indent=2));print('EDITABLE_PACKED_PIXELS_PRESERVED_RELATIVE_PATHS',len(rows),flush=True)
