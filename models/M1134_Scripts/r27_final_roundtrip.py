import bpy,ast,json,math
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import';a=json.loads((O/'FBX_VALIDATION.json').read_text());t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='stats'],type_ignores=[]),'stats','exec'),globals());tangents={}
for lod in range(3):
 bpy.ops.wm.read_factory_settings(use_empty=True);p=D/f'M1134_R27_LOD{lod}.fbx';bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False);obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];st=stats(obs);assert st['triangles']==a[str(lod)]['source']['triangles'];assert st['degenerate_triangles']==0;assert max(abs(x-y)for x,y in zip(st['dimensions_m'],a[str(lod)]['source']['dimensions_m']))<1e-4
 origin_error=max((o.location.__class__(a[str(lod)]['object_origins'][o.name])-o.location).length for o in obs);assert origin_error<1e-4
 a[str(lod)]['max_object_origin_error_m']=origin_error
 bad=[];dot=0;loops=0
 for o in obs:
  me=o.data;me.calc_tangents(uvmap=me.uv_layers.active.name)
  for l in me.loops:
   loops+=1;dot=max(dot,abs(l.normal.dot(l.tangent)))
   if not all(math.isfinite(x)for x in l.tangent)or l.tangent.length<.9:bad.append(o.name)
 assert not bad and dot<.001,(lod,bad,dot)
 mats=[]
 for m in {m for o in obs for m in o.data.materials if m}:
  row={'material':m.name,'images':[]};bs=m.node_tree.nodes.get('Principled BSDF')
  for link in list(bs.inputs['Alpha'].links):m.node_tree.links.remove(link)
  bs.inputs['Alpha'].default_value=1;bs.inputs['Emission Strength'].default_value=0
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:
    im=n.image;file=Path(bpy.path.abspath(im.filepath));assert file.exists();raw=im.colorspace_settings.name
    if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB'
    row['images'].append({'file':str(file),'exists':True,'raw_import_colorspace':raw,'authoring_colorspace':im.colorspace_settings.name,'resolution':list(im.size)})
  mats.append(row)
 a[str(lod)]['reimport']=st;a[str(lod)]['materials']=mats;a[str(lod)]['final_independent_factory_reimport']=True;tangents[lod]={'loops_checked':loops,'invalid_tangents':bad,'max_abs_normal_dot_tangent':dot,'FBX_tangent_elements':p.read_bytes().count(b'LayerElementTangent')};bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'))
 if lod==0:(O/'TRIANGLES_BY_OBJECT.json').write_text(json.dumps([{'name':o.name,'group':o.get('group','Other'),'triangles':len(o.data.polygons),'vertices':len(o.data.vertices)}for o in obs],indent=2))
(O/'FBX_VALIDATION.json').write_text(json.dumps(a,indent=2));(O/'TANGENT_VALIDATION.json').write_text(json.dumps(tangents,indent=2));print('FINAL_FACTORY_REIMPORT', {k:v['reimport']['triangles']for k,v in a.items()},flush=True)
