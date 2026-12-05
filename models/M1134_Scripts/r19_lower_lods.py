import bpy,bmesh,ast,json,math,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';D=O/'CS2_Import';P=O/'PBR_Source'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));s=bpy.context.scene
tree=ast.parse((R/'Scripts/r19_export.py').read_text());exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','source_image','create_image','const_image','write','channels','select']],type_ignores=[]),'export_helpers','exec'))
audit=json.loads((O/'BUILD_AUDIT.json').read_text());newparts=[bpy.data.objects[n]for n in audit['new_low_objects']];cupola=[o for o in s.objects if o.type=='MESH'and o.get('group')=='M240 mount'];base=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
roofmat=next(m for m in bpy.data.materials if m.use_nodes and any(n.type=='TEX_IMAGE'and n.image and 'roof cleanup'in n.image.name for n in m.node_tree.nodes))
results={}
def components(me):
 edges=[[]for v in me.vertices]
 for e in me.edges:a,b=e.vertices;edges[a].append(b);edges[b].append(a)
 seen=set();out=[]
 for start in range(len(edges)):
  if start in seen:continue
  seen.add(start);stack=[start];ids=[]
  while stack:
   a=stack.pop();ids.append(a)
   for b in edges[a]:
    if b not in seen:seen.add(b);stack.append(b)
  out.append(ids)
 return out
for lod in [1,2]:
 name='M1134_ATGM_LOD'+str(lod)
 with bpy.data.libraries.load(r'%USERPROFILE%\Downloads\AT_Asset_Pair\M1134_CS2_R12\Work\Baked.blend',link=False)as(src,dst):dst.objects=[name]
 body=dst.objects[0];s.collection.objects.link(body);body.hide_set(False);body.hide_render=False;body.name='M1134_R19_Inherited_LOD'+str(lod);me=body.data;remove=set();removed_components=0;raised=0
 for ids in components(me):
  p=np.array([tuple(me.vertices[i].co)for i in ids]);lo=p.min(axis=0);hi=p.max(axis=0);ax0=min(abs(lo[0]),abs(hi[0]))if lo[0]*hi[0]>0 else 0;ax1=max(abs(lo[0]),abs(hi[0]))
  lamp=ax0>.80 and ax1<1.33 and lo[1]>2.5 and hi[1]<2.94 and lo[2]>1.58 and hi[2]<2.12
  unwanted_plate=lo[0]>-.96 and hi[0]<-.02 and lo[1]>-1.55 and hi[1]<-.45 and lo[2]>2.11 and hi[2]<2.18
  hatch=lo[0]>.15 and hi[0]<1.02 and lo[1]>-.16 and hi[1]<.73 and lo[2]>2.12 and hi[2]<2.18
  if lamp or unwanted_plate:remove.update(ids);removed_components+=1
  elif hatch:
   for i in ids:me.vertices[i].co.z+=.157
   raised+=1
 bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.verts[i]for i in remove],context='VERTS');bm.to_mesh(me);bm.free();me.update()
 # Retain inherited lower-LOD UVs/material artwork; correct only the cleared roof region.
 old=me.materials[0];bs=old.node_tree.nodes.get('Principled BSDF');bc=source_image(bs.inputs['Base Color']);nm=source_image(bs.inputs['Normal']);mask=next(n.image for n in old.node_tree.nodes if n.type=='TEX_IMAGE'and n.image and 'MaskMap'in n.image.name)
 stem='M1134_R19_Inherited_LOD'+str(lod);bc=write(bc,D/(stem+'_BaseColor.png'));nm=write(nm,D/(stem+'_Normal.png'));raw=channels(mask);rough=1-raw[:,:,3];metal=raw[:,:,0];rr=np.ones_like(raw);rr[:,:,:3]=rough[:,:,None];mm=np.ones_like(raw);mm[:,:,:3]=metal[:,:,None]
 rgh=write(create_image(stem+'_Roughness',rr,False),D/(stem+'_Roughness.png'));met=write(create_image(stem+'_Metallic',mm,False),D/(stem+'_Metallic.png'));write(mask,D/(stem+'_MaskMap.png'))
 for suffix in ['ControlMask','Emissive']:write(const_image(stem+'_'+suffix,(0,0,0,1),False),D/(stem+'_'+suffix+'.png'))
 m=bpy.data.materials.new(stem);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;pb=n.get('Principled BSDF');pb.inputs['Emission Strength'].default_value=0
 for im,socket in [(bc,'Base Color'),(nm,'Normal'),(rgh,'Roughness'),(met,'Metallic')]:
  t=n.new('ShaderNodeTexImage');t.image=im
  if socket=='Normal':a=n.new('ShaderNodeNormalMap');a.uv_map='UV0_CS2';l.new(t.outputs['Color'],a.inputs['Color']);l.new(a.outputs[0],pb.inputs[socket])
  else:l.new(t.outputs['Color'],pb.inputs[socket])
 me.materials.clear();me.materials.append(m);me.materials.append(roofmat)
 for p in me.polygons:
  z=[me.vertices[i].co.z for i in p.vertices]
  if min(z)>2.10 and max(z)<2.17:p.material_index=1
 parts=[body]
 for source in newparts+cupola:
  if lod==2 and not any(x in source.name for x in ['main lamp bowl','fluted headlamp lens','indicator shell','amber molded lens','rounded auxiliary hood','swept lamp guard','receiver stepped','shaped fixed stock','rounded heat shield','M240B barrel','M240B pistol grip','mount pintle','mounting flange','projecting upper rim','Recessed cupola vision']):continue
  o=source.copy();o.data=source.data.copy();s.collection.objects.link(o);o.name=source.name+'_LOD'+str(lod);o.hide_render=False;o.hide_set(False);parts.append(o)
  o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
  if count>14 or lod==2 and count>6:
   bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Selective fitting distance reduction','DECIMATE');mod.ratio=.68 if lod==1 else .38;mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 for o in parts:o['lod']=lod
 select(parts)
 for o in parts:
  mod=o.modifiers.new('Explicit export triangles','TRIANGULATE');bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 before=stats(parts)
 bpy.ops.export_scene.fbx(filepath=str(D/('M1134_R19_LOD'+str(lod)+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 results[str(lod)]={'triangles':before['triangles'],'dimensions_m':before['dimensions_m'],'removed_legacy_components':removed_components,'raised_existing_cupola_lid_components':raised,'scope':'Only lamp/gun/cupola inheritance and removed roof plate; inherited body/wheels/rack artwork retained'}
 for o in parts:o.hide_render=True;o.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_ALL_LODS_EDITABLE.blend'))
for lod in [1,2]:
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/('M1134_R19_LOD'+str(lod)+'.fbx')));parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];after=stats(parts);assert after['triangles']==results[str(lod)]['triangles'];results[str(lod)]['FBX_reimport']=after;bpy.ops.wm.save_as_mainfile(filepath=str(O/('Verification/LOD'+str(lod)+'_FBX_Reimport.blend')))
(O/'LOWER_LOD_VALIDATION.json').write_text(json.dumps(results,indent=2));print('Lower-LOD inheritance counts:',{k:v['triangles']for k,v in results.items()},flush=True)
