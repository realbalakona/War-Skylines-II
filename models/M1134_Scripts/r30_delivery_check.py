import bpy,sys,json,hashlib,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;O=R/'M1134_R30_Loaded_Launcher';L.O=O;L.out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R30_EDITABLE.blend'))
obs=[o for o in bpy.context.scene.objects if o.type=='MESH'and o.get('R30_EXPORT')and not o.get('high_detail_source')and o.get('LOD',0)==0]
assert sum(L.tri(o)for o in obs)==6998
used={m for o in obs for m in o.data.materials if m};images=[n.image for m in used for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.image];assert all(im.packed_file for im in images)
for im in images:assert im.name.startswith('M1134_R30'),im.name
for x in ['Winch drum exterior silhouette','Fixed vision housing 4','Fixed vision housing 5','R27 upper column annular flange']:assert bpy.data.objects[x].data.polygons
L.studio();t=Vector((0,0,1.7));L.cam.location=t+Vector((-8,11,6));L.cam.rotation_euler=(t-L.cam.location).to_track_quat('-Z','Y').to_euler();L.cam.data.ortho_scale=8.2;L.lighting(t)
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'))or o.get('LOD',0)!=0;o.hide_set(o.hide_render)
for space in [s for a in bpy.context.screen.areas if a.type=='VIEW_3D'for s in a.spaces if s.type=='VIEW_3D']:
 space.region_3d.view_perspective='CAMERA';space.shading.type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R30_EDITABLE.blend'))
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(O/'M1134_R30_LOD0.glb'));n=sum(L.tri(o)for o in bpy.context.scene.objects if o.type=='MESH');assert n==6998,n
(O/'DELIVERY_REOPEN_CHECK.json').write_text(json.dumps({'packed_blend_reopened':True,'LOD0_triangles':6998,'all_runtime_images_packed':True,'runtime_image_count':len(images),'restored_R29_assemblies_nonempty':True,'GLB_independent_import_triangles':n,'source_R29_sha256':hashlib.sha256((R/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').read_bytes()).hexdigest()},indent=2));print('R30_PACKED_BLEND_AND_GLB_REOPEN_VERIFIED')
