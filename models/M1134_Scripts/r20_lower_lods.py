import bpy,bmesh,ast,json,shutil,math
from pathlib import Path
import numpy as np
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';D=O/'CS2_Import';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));s=bpy.context.scene
tree=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select']],type_ignores=[]),'helpers','exec'))
sources=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')and o.get('group')in ['R20 Cupola','R20 Mount','R20 Lights','R20 Lens','R20 Gun','Launcher']]
roof_candidates=[]
for o in s.objects:
 if o.type=='MESH'and o.get('group')=='Hull':
  for p in o.data.polygons:
   z=sum((o.matrix_world@o.data.vertices[i].co).z for i in p.vertices)/len(p.vertices)
   if 2.10<z<2.16 and(o.matrix_world.to_3x3()@p.normal).z>.8:roof_candidates.append((p.area,o.data.materials[p.material_index]))
roofmat=max(roof_candidates,key=lambda a:a[0])[1]
def islands(me):
 edges=[[]for v in me.vertices]
 for e in me.edges:a,b=e.vertices;edges[a].append(b);edges[b].append(a)
 seen=set();result=[]
 for start in range(len(edges)):
  if start in seen:continue
  stack=[start];seen.add(start);ids=[]
  while stack:
   a=stack.pop();ids.append(a)
   for b in edges[a]:
    if b not in seen:seen.add(b);stack.append(b)
  result.append(ids)
 return result
results={}
for lod in [1,2]:
 with bpy.data.libraries.load(str(O/'Backup/R19_LOD_SOURCES.blend'),link=False)as(src,dst):dst.objects=['M1134_R19_Inherited_LOD'+str(lod)]
 body=dst.objects[0];s.collection.objects.link(body);body.name='M1134_R20_Inherited_LOD'+str(lod);body.hide_set(False);body.hide_render=False;me=body.data;remove=set();removed=0
 for ids in islands(me):
  pts=np.array([tuple(me.vertices[i].co)for i in ids]);lo=pts.min(axis=0);hi=pts.max(axis=0);dims=hi-lo
  cup=lo[0]>.08 and hi[0]<1.12 and lo[1]>-.30 and hi[1]<.86 and lo[2]>2.14 and hi[2]<2.36
  launcher=lo[0]>-.96 and hi[0]<.96 and hi[1]<-.10 and lo[1]>-2.5 and lo[2]>2.134 and not(dims[0]<.11 and dims[1]<.11 and dims[2]>.6)
  if cup or launcher:remove.update(ids);removed+=1
 bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.verts[i]for i in remove],context='VERTS');bm.to_mesh(me);bm.free();me.update()
 stem='M1134_R20_Inherited_LOD'+str(lod);oldstem='M1134_R19_Inherited_LOD'+str(lod)
 for key in ['BaseColor','Normal','Roughness','Metallic','MaskMap','ControlMask','Emissive']:shutil.copy2(O/'Backup/Inherited_LOD_Textures'/(oldstem+'_'+key+'.png'),D/(stem+'_'+key+'.png'))
 m=bpy.data.materials.new(stem);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0
 for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic')]:
  im=bpy.data.images.load(str(D/(stem+'_'+key+'.png')),check_existing=False);im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';raw=Path(im.filepath_raw).read_bytes();im.pack(data=raw,data_len=len(raw));t=n.new('ShaderNodeTexImage');t.image=im
  if key=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(t.outputs[0],nm.inputs['Color']);l.new(nm.outputs[0],bs.inputs[socket])
  else:l.new(t.outputs[0],bs.inputs[socket])
 me.materials.clear();me.materials.append(m);me.materials.append(roofmat);parts=[body]
 for src in sources:
  if lod==2 and any(k in src.name for k in ['Interior vision cover','inner retaining strap','lock handle','recessed upper slit','lower apertures','side marker','front sight','carrying handle','visible side handle','operating handle','pivot recessed cap','yoke joined foot','visible headlamp side pivot','Hatch hinge pin']):continue
  o=src.copy();o.data=src.data.copy();s.collection.objects.link(o);o.hide_set(False);o.hide_render=False;o.name=src.name+'_LOD'+str(lod);parts.append(o);o.data.calc_loop_triangles();count=len(o.data.loop_triangles)
  ratio={'R20 Cupola':.32,'R20 Mount':.24,'R20 Lights':.23,'R20 Lens':.44,'R20 Gun':.25,'Launcher':.45}[src.get('group')]
  if lod==2:ratio*=.48
  if count>10:ratio=max(ratio,4/count)
  if count>10:
   mod=o.modifiers.new('Selective silhouette distance reduction','DECIMATE');mod.ratio=ratio;mod.use_collapse_triangulate=True;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
  o['LOD']=lod
 select(parts)
 for o in parts:
  bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Explicit export triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name)
  bm=bmesh.new();bm.from_mesh(o.data);bad=[f for f in bm.faces if f.calc_area()<1e-11];seen=set()
  for f in bm.faces:
   key=tuple(sorted(tuple(round(v.co[i],7)for i in range(3))for v in f.verts))
   if key in seen and f not in bad:bad.append(f)
   seen.add(key)
  if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
  loose=[v for v in bm.verts if not v.link_faces]
  if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
  bm.to_mesh(o.data);bm.free();o.data.update()
 bpy.context.view_layer.update();a=stats(parts);rawgroups={};rawverts=0;badtri=0
 for o in parts:
  o.data.calc_loop_triangles();rawgroups[o.get('group','Other')]=rawgroups.get(o.get('group','Other'),0)+len(o.data.loop_triangles);rawverts+=len(o.data.vertices);badtri+=sum(t.area<1e-11 for t in o.data.loop_triangles)
 a['triangles']=sum(rawgroups.values());a['groups']=rawgroups;a['vertices']=rawverts;a['degenerate_triangles']=badtri;results[str(lod)]=a;results[str(lod)]['removed_legacy_components']=removed
 bpy.ops.export_scene.fbx(filepath=str(D/('M1134_R20_LOD'+str(lod)+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 for o in parts:o.hide_set(True);o.hide_render=True
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R20_ALL_LODS_EDITABLE.blend'));(O/'LOWER_LOD_BUILD.json').write_text(json.dumps(results,indent=2));print('R20 lower LODs',{k:v['triangles']for k,v in results.items()},flush=True)
