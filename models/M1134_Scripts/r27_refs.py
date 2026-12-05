from pathlib import Path
import urllib.request,ssl,concurrent.futures,json
from PIL import Image,ImageOps,ImageDraw
R=Path(__file__).resolve().parents[1];P=R/'M1134_R27_Photo_Correction/References'
def fetch(n):
 try:
  path=P/f'PP_{n:03}.jpg'
  if not path.exists():
   url=f'https://data3.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/images/stryker_atgm_{n:03}_of_103.jpg'
   # Public photographic reference only. Primeportal's certificate has expired;
   # no credentials, cookies, model data or private information are transmitted.
   path.write_bytes(urllib.request.urlopen(url,context=ssl._create_unverified_context(),timeout=18).read())
  with Image.open(path)as im:im.verify()
  return {'number':n,'bytes':path.stat().st_size}
 except Exception as e:return {'number':n,'error':str(e)}
nums=[34,35,36,37,39,43,44,45,84,85,86,89,90,91,92]
results=list(concurrent.futures.ThreadPoolExecutor(max_workers=5).map(fetch,nums));(P/'ADDITIONAL_DOWNLOADS.json').write_text(json.dumps(results,indent=2))
for page,start in enumerate(range(0,len(nums),8)):
 names=[n for n in nums[start:start+8]if (P/f'PP_{n:03}.jpg').exists()];sheet=Image.new('RGB',(1600,640),(245,245,245));draw=ImageDraw.Draw(sheet)
 for i,n in enumerate(names):
  im=ImageOps.contain(Image.open(P/f'PP_{n:03}.jpg'),(400,285));sheet.paste(im,((i%4)*400,(i//4)*320+25));draw.text(((i%4)*400+8,(i//4)*320+5),f'PP{n:03}',fill='black')
 sheet.save(P/f'Extra_Reference_Sheet_{page}.jpg')
print(results)
