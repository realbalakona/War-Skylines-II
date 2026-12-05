from pathlib import Path
import json,hashlib,collections
from PIL import Image
D=Path(__file__).resolve().parent
r=json.loads((D/'preservation.json').read_text(encoding='utf-8-sig'));files={}
for entry in r:
 p=Path(entry['Path']);assert p.is_file() and hashlib.file_digest(p.open('rb'),'sha256').hexdigest().upper()==entry['Hash'].upper(),p
 grp='Installed' if 'AppData' in p.parts else 'Previous 3K' if 'Abrams_Optimized_3K' in p.parts else 'R4.2'
 files[grp]=files.get(grp,0)+1
maps={p.relative_to(D).as_posix():list(Image.open(p).size) for p in (D/'Models').rglob('*.png')}
(D/'PRESERVATION_CHECK.json').write_text(json.dumps({'allMatched':True,'counts':files,'authoringMapSizes':maps},indent=2));print(files,maps)

