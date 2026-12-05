import bpy,ast,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import'
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select']],type_ignores=[]),'helpers','exec'),globals())
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
for m in {m for o in obs for m in o.data.materials if m}:
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   p=D/Path(bpy.path.abspath(n.image.filepath)).name;assert p.exists();n.image.filepath=str(p)
select(obs);bpy.ops.export_scene.fbx(filepath=str(D/'M1134_R27_LOD0.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'M1134_R27_LOD0.fbx'),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);a=json.loads((O/'FBX_VALIDATION.json').read_text());assert st['triangles']==a['0']['source']['triangles'];assert max(abs(x-y)for x,y in zip(st['dimensions_m'],a['0']['source']['dimensions_m']))<1e-4;rows=[]
for m in {m for o in obs for m in o.data.materials if m}:
 row={'material':m.name,'images':[]};bs=m.node_tree.nodes.get('Principled BSDF')
 for link in list(bs.inputs['Alpha'].links):m.node_tree.links.remove(link)
 bs.inputs['Alpha'].default_value=1;bs.inputs['Emission Strength'].default_value=0
 for n in m.node_tree.nodes:
  if n.type=='TEX_IMAGE'and n.image:
   im=n.image;p=Path(bpy.path.abspath(im.filepath));assert p.exists();raw=im.colorspace_settings.name
   if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB'
   row['images'].append({'file':str(p),'exists':True,'raw_import_colorspace':raw,'authoring_colorspace':im.colorspace_settings.name,'resolution':list(im.size)})
 rows.append(row)
a['0']['reimport']=st;a['0']['materials']=rows;a['0']['portable_relative_textures']=True;(O/'FBX_VALIDATION.json').write_text(json.dumps(a,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));print('PORTABLE_LOD0_VERIFIED',flush=True)
