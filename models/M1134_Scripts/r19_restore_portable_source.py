import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));audit=json.loads((O/'BUILD_AUDIT.json').read_text());new=set(audit['new_low_objects']);targets={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')and o.name not in new}
names=list(targets)
with bpy.data.libraries.load(str(O/'Work/Geometry_High_Source.blend'),link=False)as(src,dst):
 requested=tuple(n for n in names if n in src.objects);dst.objects=list(requested)
for name,source in zip(requested,dst.objects):
 if source:
  o=targets[name];o.data.materials.clear()
  for m in source.data.materials:o.data.materials.append(m)
  bpy.data.objects.remove(source,do_unlink=True)
print('Restored inherited materials on',len(requested),'objects',flush=True)
old=bpy.data.materials.get('M1134_R19_Details')
if old:old.name='Unused prior detail buffer'
m=bpy.data.materials.new('M1134_R19_Details');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0
for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 path=O/'PBR_Source'/('M1134_R19_Details_'+key+'.png');im=bpy.data.images.load(str(path),check_existing=False);im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';im.use_fake_user=True;data=path.read_bytes();im.pack(data=data,data_len=len(data));t=n.new('ShaderNodeTexImage');t.image=im;t.label=key
 if key=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(t.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],bs.inputs[socket])
 else:l.new(t.outputs['Color'],bs.inputs[socket])
paint=bpy.data.materials.new('R19 finished folded bracket paint');paint.use_nodes=True;pb=paint.node_tree.nodes.get('Principled BSDF');pb.inputs['Base Color'].default_value=(.37,.285,.155,1);pb.inputs['Roughness'].default_value=.64
for name in new:
 o=bpy.data.objects[name];o.data.materials.clear();o.data.materials.append(paint if any(x in name for x in ['lamp yoke cheek','indicator folded support'])else m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
