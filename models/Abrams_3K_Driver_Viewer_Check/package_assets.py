from pathlib import Path
import zipfile,json,hashlib
from PIL import Image
D=Path(__file__).resolve().parent;M=D/'Models/M1A2Abrams'
def archive(path,pairs,extra=None):
 with zipfile.ZipFile(path,'w',zipfile.ZIP_DEFLATED,compresslevel=2) as z:
  for source,name in pairs:z.write(source,name)
  if extra:z.writestr('settings.json',json.dumps(extra,indent=2))
 with zipfile.ZipFile(path) as z:
  assert not z.testzip()
  for source,name in pairs:assert hashlib.sha256(z.read(name)).digest()==hashlib.sha256(source.read_bytes()).digest()
for v in ('APS','NoAPS'):
 name='M1A2Abrams_'+v;root=D/'Runtime'/v/'M1A2Abrams';pairs=[];shared={}
 for channel in ('BaseColor','Normal','MaskMap','Emissive','ControlMask'):
  n=name+'_'+channel+'.png';pairs.append((M/('M1A2Abrams_'+channel+'.png'),n))
  for i in [1,2]:shared[f'{name}_LOD{i}_{channel}.png']=n
 for i in range(3):pairs.append((D/'FBX'/v/f'{name}_LOD{i}.fbx',name+(f'_LOD{i}' if i else '')+'.fbx'))
 archive(D/(name+'_Import.zip'),pairs,{'sharedAssets':shared})
 archive(D/(name+'_Runtime.zip'),[(p,'M1A2Abrams/'+p.name) for p in root.iterdir() if p.name!='EXPORT_VALIDATION.json'])

files=[p for n in ('Models','FBX','Runtime','Comparisons') for p in (D/n).rglob('*') if p.is_file()]
files.extend(p for p in D.iterdir() if p.is_file() and (p.suffix in ('.py','.csv','.json','.md') or (p.suffix=='.zip' and p.name.startswith('M1A2Abrams_'))))
archive(D/'Abrams_3K_Driver_Viewer_Delivery.zip',[(p,p.relative_to(D).as_posix()) for p in files])
print('Five ZIPs verified byte for byte')
