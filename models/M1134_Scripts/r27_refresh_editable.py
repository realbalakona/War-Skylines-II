import bpy,bmesh,json,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import'
def uvs():return {o.name:[tuple(u.uv)for u in o.data.uv_layers.active.data]for o in bpy.context.scene.objects if o.name.startswith('Wheel_')and o.get('LOD',0)==0 and not o.get('high_detail_source')}
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_BAKED.blend'));expected=uvs();bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));actual=uvs();assert expected==actual
for o in bpy.context.scene.objects:
 if o.name.startswith('HP R27 round Wheel_')and o.name.endswith('_Rim')and not o.get('R27_hubcap_closed'):
  bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();face=bm.faces.new([bm.verts[i]for i in range(len(bm.verts)-96,len(bm.verts))]);face.normal_update()
  if (o.matrix_world.to_3x3()@face.normal).dot(Vector(o['lathe_axis']))<0:face.normal_flip()
  face.smooth=False;bm.to_mesh(o.data);bm.free();o['R27_hubcap_closed']=True
for im in bpy.data.images:
 p=D/Path(bpy.path.abspath(im.filepath)).name
 if p.exists()and p.name.startswith('M1134_R27_'):
  im.filepath=str(p);im.reload()
  if 'BaseColor'in p.name:im.colorspace_settings.name='sRGB'
  else:im.colorspace_settings.name='Non-Color'
  raw=p.read_bytes();im.pack(data=raw,data_len=len(raw));im.filepath=bpy.path.relpath(str(p))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));(O/'TEXTURE_REFRESH.json').write_text(json.dumps({'wheel_UVs_match_exported_geometry':True,'reason':'close high-detail hub-cap source so normal rays cannot miss its center; no LOD geometry/UV changes','packed_runtime_images_refreshed':True},indent=2));print('PACKED_SOURCE_AND_UVS_VERIFIED',flush=True)
