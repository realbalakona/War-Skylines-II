import bpy,ast,json,hashlib,sys
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';out=O/'Renders';v=json.loads((O/'FBX_VALIDATION.json').read_text());bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));source={}
for lod in range(3):
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'and o.get('R27_EXPORT')and not o.get('high_detail_source')and o.get('LOD',0)==lod];n=0
 for o in obs:o.data.calc_loop_triangles();n+=len(o.data.loop_triangles)
 assert n==v[str(lod)]['reimport']['triangles'],(lod,n);source[lod]={'triangles':n,'objects':len(obs),'materials':sorted({m.name for o in obs for m in o.data.materials if m})}
used={n.image for o in bpy.context.scene.objects if o.type=='MESH'for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.image};missing=[im.name for im in used if im.source=='FILE'and not im.packed_file and not Path(bpy.path.abspath(im.filepath)).exists()];assert not missing
(O/'EDITABLE_REOPEN_CHECK.json').write_text(json.dumps({'LOD_counts':source,'missing_used_images':missing,'used_images':len(used),'all_used_file_images_packed':all(im.packed_file for im in used if im.source=='FILE')},indent=2))
if '--check-only'in sys.argv:raise SystemExit(0)
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));studio();s.cycles.samples=24;s.render.resolution_x=2200;s.render.resolution_y=1600;render('R27_Main',(0,0,1.70),(-8,11,6),8.5)
wire=bpy.data.materials.new('Final evaluated triangle wire');wire.use_nodes=True;nt=wire.node_tree;bs=nt.nodes.get('Principled BSDF');wn=nt.nodes.new('ShaderNodeWireframe');wn.inputs['Size'].default_value=.0018;mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.25,.25,.25,1);mix.inputs[2].default_value=(.008,.008,.008,1);nt.links.new(wn.outputs[0],mix.inputs[0]);nt.links.new(mix.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.7;s.view_layers[0].material_override=wire;render('R27_Wireframe',(0,0,1.7),(-8,11,6),8.5);print('FINAL_EDITABLE_AND_VIEWS_VERIFIED',flush=True)
