from pathlib import Path
import urllib.request,json
from pypdf import PdfReader
O=Path('Asset_Work/M1134/M1134_R27_Photo_Correction');p=O/'References/TB55-46-1-2023.pdf'
if not p.exists():urllib.request.urlretrieve('https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf',p)
r=PdfReader(p);hits=[]
for i,page in enumerate(r.pages):
 text=page.extract_text()
 if 'A83852'in text or('M1134'in text and '294'in text):
  hits.append({'pdf_page_index':i,'text':text});print(i,text)
(O/'References/ARMY_DIMENSION_ROWS.json').write_text(json.dumps(hits,indent=2))
