from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
d=Path(__file__).resolve().parent
a=Image.open(d.parent/'Final_3K_Asset_Review/Comparisons/APS_upper_check.jpg');b=Image.open(d/'Comparisons/APS_upper_check.jpg')
out=Image.new('RGB',(700,318),'#edefed');pen=ImageDraw.Draw(out);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
for col,im in enumerate((a,b)):
 pen.text((col*350+8,5),('Reviewed 2,990','Repaired 2,996')[col],font=font,fill='black')
 for row,rect in enumerate(((836,244,976,299),(590,528,730,583))):
  out.paste(im.crop(rect).resize((350,138),Image.Resampling.NEAREST),(col*350,30+141*row))
out.save(d/'Comparisons/driver_viewers.jpg',quality=97)

