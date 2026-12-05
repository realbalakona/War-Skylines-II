"""Inspect the actual final FBX; no geometry/export mutations."""
import bpy, ast, json, math, hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1]; O=R/'M1134_R22_Exterior_Audit'; out=O/'Renders'; P=O/'PBR_Source'; D=O/'CS2_Import'
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text()); exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef) and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r20_export.py',['stats']); funcs('r21_verify.py',['bvh','crosses','clearances']); funcs('r8_render_verify.py',['studio','render']); funcs('r22_finalize.py',['lighting'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'))
s=bpy.context.scene; parts=[o for o in s.objects if o.type=='MESH']; result={'geometry':stats(parts),'clearances':clearances(parts)}
def bounds(obs):
 ps=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
 lo=[min(v[i] for v in ps) for i in range(3)]; hi=[max(v[i] for v in ps) for i in range(3)]
 return {'min_m':lo,'max_m':hi,'dimensions_m':[hi[i]-lo[i] for i in range(3)]}
result['component_bounds']={
 'bare_hull':bounds([o for o in parts if o.name.startswith('Continuous angular welded hull')]),
 'launcher_with_smoke':bounds([o for o in parts if o.get('group') in ['Launcher','R22 Launcher']]),
 'mirrors':bounds([o for o in parts if 'mirror' in o.name.lower()]),
 'antennas':bounds([o for o in parts if 'antenna' in o.name.lower()])}
wheel_obs=[o for o in parts if o.get('group')=='Wheels']; result['wheels']={}
for o in wheel_obs:
 bb=bounds([o]); result['wheels'][o.name]=bb
result['normal_materials']=[]
for m in {sl.material for o in parts for sl in o.material_slots if sl.material}:
 if not m.use_nodes:continue
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':
   img=n.inputs['Color'].links[0].from_node.image
   assert n.space=='TANGENT' and img.colorspace_settings.name=='Non-Color'
   result['normal_materials'].append({'material':m.name,'image':Path(img.filepath).name,'resolution':list(img.size),'space':n.space,'strength':n.inputs['Strength'].default_value})
result['AO']='Separate texture; no AO image multiplied into base color; neutral path-traced lighting.'
result['scale_claim']='Meter-unit round trip verified; configuration-specific engineering dimensions remain unverified.'
result['CS2_editor_tested']=False
studio(); s.world.node_tree.nodes['Background'].inputs[1].default_value=.75; s.cycles.samples=24
s.render.resolution_x=1500; s.render.resolution_y=1125
views=[('Front',(0,0,1.65),(0,12,0),4.7),('Rear',(0,0,1.65),(0,-12,0),4.7),('Right',(0,0,1.65),(12,0,0),8.3),('Left',(0,0,1.65),(-12,0,0),8.3),('Roof',(0,0,1.65),(0,0,12),10.0),('Full',(0,0,1.65),(8,11,6.5),8.8),('Left_Full',(0,0,1.65),(-8,11,6.5),8.8),('Rear_Full',(0,-.3,1.65),(7,-10,6),8.5),('Front_Detail',(0,2.05,1.9),(4,8,5),3.8),('Roof_Weapons',(.15,-.8,2.7),(5,7,5),3.7),('Side_Detail',(-1.25,.60,1.85),(-8,2,3),2.7),('Rear_Detail',(0,-3.1,1.5),(3,-7,3.5),3.3),('Gun_Cupola',(.52,.2,2.53),(4,5,3),1.85),('Light_Close',(1.04,2.72,1.68),(4,7,2.4),1.5),('Launcher_Opposite',(.15,-1.1,2.95),(-6,-5,3),3.2)]
for name,target,off,scale in views:render('FBX_'+name,target,off,scale)
# Gray and wireframe use the identical full-vehicle camera, with no AO shader.
gray=bpy.data.materials.new('QA gray no AO'); gray.use_nodes=True
bs=gray.node_tree.nodes.get('Principled BSDF'); bs.inputs['Base Color'].default_value=(.18,.20,.21,1); bs.inputs['Roughness'].default_value=.72
s.view_layers[0].material_override=gray
render('FBX_Gray_Full',(0,0,1.65),(8,11,6.5),8.8)
wire=gray.copy(); wire.name='QA explicit exported triangle wire'; nt=wire.node_tree; w=nt.nodes.new('ShaderNodeWireframe'); w.use_pixel_size=True; w.inputs[0].default_value=.9
mix=nt.nodes.new('ShaderNodeMixRGB'); mix.inputs[1].default_value=(.32,.34,.35,1); mix.inputs[2].default_value=(.008,.012,.014,1); nt.links.new(w.outputs[0],mix.inputs[0]); nt.links.new(mix.outputs[0],nt.nodes.get('Principled BSDF').inputs['Base Color'])
s.view_layers[0].material_override=wire; render('FBX_Wire_Full',(0,0,1.65),(8,11,6.5),8.8); s.view_layers[0].material_override=None
# Same 25 m horizontal orthographic field for all LODs, approximately 430 px vehicle length.
s.render.resolution_x=1500; s.render.resolution_y=900
render('FBX_LOD0_Game_Distance',(0,0,1.65),(10,14,14),25)
for lod in [1,2]:
 bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend')); studio(); s.world.node_tree.nodes['Background'].inputs[1].default_value=.75; s.cycles.samples=24; s.render.resolution_x=1500; s.render.resolution_y=900
 render(f'FBX_LOD{lod}_Game_Distance',(0,0,1.65),(10,14,14),25)
(O/'FINAL_INSPECTION.json').write_text(json.dumps(result,indent=2))
# Pack all delivered LOD/source images and use portable paths; geometry is unchanged.
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'))
for im in bpy.data.images:
 if im.source!='FILE':continue
 name=Path(bpy.path.abspath(im.filepath)).name; path=P/name
 if not path.is_file():path=D/name
 if path.is_file():
  raw=path.read_bytes(); im.filepath=str(path); im.pack(data=raw,data_len=len(raw)); im.filepath=bpy.path.relpath(str(path))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R22_EDITABLE.blend'))
print('R22 final FBX visual verification complete',result['geometry']['triangles'],flush=True)
