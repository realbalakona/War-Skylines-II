import bpy,ast,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import';t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select']],type_ignores=[]),'helpers','exec'),globals());a=json.loads((O/'FBX_VALIDATION.json').read_text());bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'))
# Preserve every optical face across the chain; tiny amber lenses must not disappear at the intermediate LOD.
for lod in[1,2]:
 existing={o.get('source_name')for o in bpy.context.scene.objects if o.get('LOD')==lod}
 for src in list(bpy.context.scene.objects):
  if src.type=='MESH'and src.get('LOD',0)==0 and not src.get('high_detail_source')and src.get('group')=='R20 Lens'and src.name not in existing:
   ob=src.copy();ob.data=src.data.copy();bpy.context.scene.collection.objects.link(ob);ob.name=src.name+f'_LOD{lod}';ob['LOD']=lod;ob['source_name']=src.name
allobs=[o for o in bpy.context.scene.objects if o.type=='MESH'and o.get('R27_EXPORT')and not o.get('high_detail_source')]
for lod in[1,2]:
 canonical=f'M1134_R27_Wheels_LOD{lod}';used={m for o in allobs if o.get('LOD')==lod for m in o.data.materials if m and m.name.startswith(canonical)};assert len(used)==1;actual=next(iter(used));old=bpy.data.materials.get(canonical)
 if old and old!=actual:old.name=canonical+'_superseded'
 actual.name=canonical
for m in {m for o in allobs for m in o.data.materials if m}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   path=D/Path(bpy.path.abspath(n.image.filepath)).name;assert path.exists(),path;n.image.filepath=str(path)
for lod in range(3):
 obs=[o for o in allobs if o.get('LOD',0)==lod];st=stats(obs);assert lod!=0 or st['triangles']==a['0']['source']['triangles'];select(obs);bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R27_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True);a[str(lod)]['source']=st;a[str(lod)]['objects']=len(obs);a[str(lod)]['object_origins']={o.name:list(o.location)for o in obs}
for o in allobs:o.hide_render=o.get('LOD',0)!=0;o.hide_set(o.hide_render)
for im in bpy.data.images:
 if im.source=='FILE'and not im.packed_file and Path(bpy.path.abspath(im.filepath)).exists():im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));(O/'FBX_VALIDATION.json').write_text(json.dumps(a,indent=2));print('EXISTING_LODS_EXPORTED',flush=True)
