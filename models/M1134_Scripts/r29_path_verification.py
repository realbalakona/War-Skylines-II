import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
from io_scene_fbx import parse_fbx
O=L.O;rows={}
for lod in range(3):
 path=O/'CS2_Import'/f'M1134_R29_LOD{lod}.fbx';root,version=parse_fbx.parse(str(path));found=[]
 def walk(n):
  if n.id==b'RelativeFilename':
   value=n.props[0].decode('utf-8');p=path.parent/value;found.append({'relative':value,'exists':p.is_file()});assert not Path(value).is_absolute()and p.is_file(),value
  for x in n.elems:walk(x)
 walk(root);rows[lod]={'relative_texture_references':found,'count':len(found)}
(O/'FBX_RELATIVE_PATH_CHECK.json').write_text(json.dumps(rows,indent=2));print('FBX_RELATIVE_TEXTURE_PATHS_VERIFIED',flush=True)
