import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';P=O/'PBR_Source';report={}
for name in ['M1134_R20_EDITABLE.blend','M1134_R20_ALL_LODS_EDITABLE.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(O/name));cache={};count=0
 for m in bpy.data.materials:
  if not m.use_nodes:continue
  for n in m.node_tree.nodes:
   if n.type!='TEX_IMAGE'or not n.image:continue
   path=P/Path(bpy.path.abspath(n.image.filepath)).name
   if not path.is_file():continue
   key=(str(path),n.image.colorspace_settings.name)
   if key not in cache:
    im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name=key[1];raw=path.read_bytes();im.pack(data=raw,data_len=len(raw));cache[key]=im
   n.image=cache[key];count+=1
 bpy.ops.wm.save_as_mainfile(filepath=str(O/name));report[name]={'image_nodes_rebound_to_full_PBR_sources':count,'packed_source_images':len(cache)}
(O/'EDITABLE_IMAGE_VALIDATION.json').write_text(json.dumps(report,indent=2));print('Packed full-resolution PBR images into both editable files',flush=True)
