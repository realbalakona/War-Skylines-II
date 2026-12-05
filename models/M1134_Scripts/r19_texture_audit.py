import bpy,json
from pathlib import Path
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';result={}
for label,file in [('backup',O/'Backup/M1134_R18_EDITABLE_UNCHANGED.blend'),('final',O/'M1134_R19_EDITABLE.blend'),('FBX',O/'Verification/LOD0_FBX_Reimport.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(file));data=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH'or o.get('group')not in ['Hull','Wheels']:continue
  maps=[]
  for m in o.data.materials:
   if not m.use_nodes:continue
   bs=m.node_tree.nodes.get('Principled BSDF');fields={}
   for socket in ['Base Color','Normal','Roughness']:
    n=bs.inputs[socket].links[0].from_node if bs.inputs[socket].is_linked else None
    if n and n.type=='NORMAL_MAP':n=n.inputs['Color'].links[0].from_node
    if n and n.type=='TEX_IMAGE':fields[socket]={'image':n.image.name,'size':list(n.image.size),'file':n.image.filepath}
   maps.append({'material':m.name,'maps':fields})
  data.append({'object':o.name,'materials':maps})
 result[label]=data
(O/'TEXTURE_BINDING_AUDIT.json').write_text(json.dumps(result,indent=2));print(json.dumps(result['final'][-3:],indent=2))
