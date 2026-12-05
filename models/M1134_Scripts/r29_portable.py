import bpy,sys,hashlib,json
from pathlib import Path
O=Path(__file__).resolve().parents[1]/'M1134_R29_Accuracy_Restoration';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'));cache=O/'Source_Maps_Archive';cache.mkdir(exist_ok=True);rows=[]
import re
for im in bpy.data.images:
 if im.get('R29_final_runtime'):continue
 if im.packed_file:
  raw=bytes(im.packed_file.data);name=re.sub(r'[^a-zA-Z0-9._-]+','_',im.name)[:100];p=cache/(hashlib.sha256(raw).hexdigest()[:10]+'_'+name+'.png');p.write_bytes(raw);im.filepath=str(p);rows.append({'image':im.name,'cache_file':p.name,'bytes':len(raw)})
(O/'EDITABLE_SOURCE_TEXTURE_CACHE.json').write_text(json.dumps(rows,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'));print('EDITABLE_SOURCE_MAPS_PORTABLE',len(rows),flush=True)
