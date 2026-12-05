from pathlib import Path
source=Path(__file__).with_name('comparisons.py').read_text(encoding='utf-8-sig')
pre=source[:source.index('inputs=')];post=source[source.index('def frame('):source.index('def sheet(')]
exec(pre)
inputs=[unpack(D/'Runtime'/v/'M1A2Abrams',0)]
exec(post)
models=[pose(inputs[0],0,0)]
rows=[]
for cam in ([-1.3,.8,1.5],[1.4,.75,-1.5],[0,1,0]):
 frame(cam);im=render(0)
 if cam==[0,1,0]:im=im.transpose(Image.Transpose.ROTATE_90)
 im=im.crop(im.getchannel('A').getbbox());row=[]
 for px in (155,300,600):
  row.append(bg(im.resize((px,round(im.height*px/im.width)),Image.Resampling.LANCZOS)))
 rows.append(row)
widths=(155,300,600);board=Image.new('RGB',(1100,sum(max(i.height for i in r)+36 for r in rows)), '#eceeef')
d=ImageDraw.Draw(board);y=0
for name,row in zip(('Front quarter','Rear quarter','Overhead'),rows):
 x=6;h=max(im.height for im in row)
 for px,im in zip(widths,row):
  d.text((x,y+3),f'{name}   {px} px',font=font,fill='#232b30');board.paste(im,(x,y+25+(h-im.height)//2));x+=px+14
 y+=h+36
board.save(R/(v+'_upper_check.jpg'),quality=96)

