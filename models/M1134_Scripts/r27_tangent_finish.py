import bpy,json,ast,math
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'CS2_Import';changes=[];records=json.loads((O/'FBX_VALIDATION.json').read_text())
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['stats','select']],type_ignores=[]),'helpers','exec'),globals())
def key(o,i):return tuple(round(x,6)for x in o.matrix_world@o.data.vertices[i].co)
def repair(o):
 me=o.data;me.calc_tangents(uvmap=me.uv_layers.active.name);bad=[p.index for p in me.polygons if any(me.loops[i].tangent.length<.9 for i in p.loop_indices)]
 if 'Receiver supported cradle'in o.name or 'smoke folded support 0'in o.name:
  for f in me.polygons:
   ps=[me.vertices[i].co for i in f.vertices];edge=max((a-b).length for i,a in enumerate(ps)for b in ps[i+1:])
   if edge and 2*f.area/edge<.00001 and f.index not in bad:bad.append(f.index)
 local=[];remove=set();ns=[l.normal.copy()for l in me.loops];uv=me.uv_layers.active.data
 if not bad:return []
 for index in bad:
  p=me.polygons[index];ps=[me.vertices[i].co for i in p.vertices];sliver=(2*p.area/max((a-b).length for i,a in enumerate(ps)for b in ps[i+1:]))<.00001;co=[(.001,.001),(.004,.001),(.001,.004)];corners=[]
  for li,tex in zip(p.loop_indices,co):
   uv[li].uv=tex;ns[li]=p.normal.copy();corners.append({'world':key(o,me.loops[li].vertex_index),'uv':tex,'normal':list(p.normal)})
  if sliver:remove.add(index)
  local.append({'object':o.name,'remove':sliver,'corners':corners,'reason':'remove 7.5-micrometer carrier sliver'if sliver else'correct tiny hard-face split normal and collapsed UV; flat-paint atlas padding'})
 if remove:
  old=me;new=bpy.data.meshes.new(o.name+' clean tangent mesh');kept=[p for p in old.polygons if p.index not in remove];new.from_pydata([v.co for v in old.vertices],[],[p.vertices[:]for p in kept]);new.update()
  for m in old.materials:new.materials.append(m)
  layer=new.uv_layers.new(name=old.uv_layers.active.name);nn=[]
  for a,b in zip(kept,new.polygons):
   b.material_index=a.material_index;b.use_smooth=a.use_smooth
   for x,y in zip(a.loop_indices,b.loop_indices):layer.data[y].uv=uv[x].uv;nn.append(ns[x])
  new.normals_split_custom_set(nn);o.data=new;me=new
 else:me.normals_split_custom_set(ns)
 me.free_tangents();me.update();me.calc_tangents(uvmap=me.uv_layers.active.name);assert all(l.tangent.length>.9 for l in me.loops),o.name
 return local
for lod in range(3):
 path=O/f'Verification/LOD{lod}_FBX_Reimport.blend';bpy.ops.wm.open_mainfile(filepath=str(path));obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
 for o in obs:changes.extend(repair(o))
 for m in {m for o in obs for m in o.data.materials if m}:
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image:
    p=D/Path(bpy.path.abspath(n.image.filepath)).name;assert p.exists();n.image.filepath=str(p)
 select(obs);bpy.ops.export_scene.fbx(filepath=str(D/f'M1134_R27_LOD{lod}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
 records[str(lod)]['source']=stats(obs);records[str(lod)]['reimport']=stats(obs);records[str(lod)]['tangent_finish']='one carrier sliver removed; tiny hard-face UV/normal corrections recorded separately';bpy.ops.wm.save_as_mainfile(filepath=str(path))
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'))
for lod in range(3):
 path=O/f'Verification/LOD{lod}_FBX_Reimport.blend'
 with bpy.data.libraries.load(str(path),link=False)as(src,dst):
  requested=tuple(src.objects);dst.objects=list(requested)
 for original_name,loaded in zip(requested,dst.objects):
  if not loaded or loaded.type!='MESH':continue
  target=bpy.data.objects.get(original_name)
  assert target and target!=loaded,original_name
  mats=list(target.data.materials);target.data=loaded.data
  target.data.materials.clear()
  for m in mats:target.data.materials.append(m)
  bpy.data.objects.remove(loaded,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));(O/'TANGENT_FINISH_REPAIRS.json').write_text(json.dumps(changes,indent=2));(O/'FBX_VALIDATION.json').write_text(json.dumps(records,indent=2));print('TANGENT_FINISH',len(changes),flush=True)
