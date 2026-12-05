import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];D=R/'Delivery/M1134_R19_Focused_Rebuild';result={}
expected=[json.loads((D/'FBX_VALIDATION.json').read_text())['after']['triangles']]+[json.loads((D/'LOWER_LOD_VALIDATION.json').read_text())[str(i)]['triangles']for i in [1,2]]
for lod in [0,1,2]:
 bpy.ops.wm.read_factory_settings(use_empty=True);path=D/'CS2_Import'/('M1134_R19_LOD'+str(lod)+'.fbx');bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
 triangles=0;points=[];paths=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  o.data.calc_loop_triangles();triangles+=len(o.data.loop_triangles);points.extend(o.matrix_world@v.co for v in o.data.vertices)
 for im in bpy.data.images:
  if im.source!='FILE':continue
  p=Path(bpy.path.abspath(im.filepath)).resolve();assert p.is_file()and p.is_relative_to(D.resolve()),str(p);assert len(im.pixels)>0;paths.append(str(p.relative_to(D)))
 assert triangles==expected[lod]and (lod>0 or triangles<5000)
 result[str(lod)]={'triangles':triangles,'dimensions_m':[max(p[i]for p in points)-min(p[i]for p in points)for i in range(3)],'all_images_resolve_inside_delivered_folder':True,'images':paths}
(D/'Verification/DELIVERED_FBX_CHECK.json').write_text(json.dumps(result,indent=2));print('All three delivered FBX files independently reimported; all images resolve inside delivery folder',flush=True)
