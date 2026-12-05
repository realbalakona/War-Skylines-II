import bpy,sys,json,hashlib
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'));rows=[];missing=[];unpacked=[]
for im in bpy.data.images:
 if im.source not in ['FILE','TILED']:continue
 f=Path(bpy.path.abspath(im.filepath));row={'name':im.name,'path':str(f),'exists':f.is_file(),'packed':bool(im.packed_file),'users':im.users};rows.append(row)
 if not row['exists']and not row['packed']:missing.append(row)
 if not row['packed']:unpacked.append(row)
pair=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());source_missing={name:[n for n in names if n not in bpy.data.objects]for name,names in pair.items()};source_missing={k:v for k,v in source_missing.items()if v}
(O/'EDITABLE_REOPEN_CHECK.json').write_text(json.dumps({'image_files':rows,'unresolvable':missing,'not_packed':unpacked,'missing_high_source_objects':source_missing,'LOD0_triangles':sum(L.tri(o)for o in L.runtime())},indent=2));assert not missing,missing;assert not source_missing,source_missing
print('EDITABLE_REOPEN_PATHS_AND_SOURCES_VERIFIED',len(rows),'images',flush=True)
