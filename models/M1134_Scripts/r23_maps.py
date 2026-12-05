from pathlib import Path
import shutil,json
from PIL import Image
import numpy as np
R=Path(__file__).resolve().parents[1];A=R/'M1134_R22_Exterior_Audit';O=R/'M1134_R23_Focused_Exterior';P=O/'PBR_Source';D=O/'CS2_Import'
for folder in ['PBR_Source','CS2_Import']:
 for f in (A/folder).glob('*.png'):
  if not (O/folder/f.name).exists():shutil.copy2(f,O/folder/f.name)
stem='M1134_R23_Details'
for key in ['BaseColor','Normal','Roughness','Metallic','Coat','AO']:shutil.copy2(P/(stem+'_'+key+'.png'),D/(stem+'_'+key+'.png'))
mt=np.array(Image.open(P/(stem+'_Metallic.png')).convert('L'));ct=np.array(Image.open(P/(stem+'_Coat.png')).convert('L'));rr=np.array(Image.open(P/(stem+'_Roughness.png')).convert('L'));packed=np.stack([mt,ct,np.zeros_like(mt),255-rr],axis=-1);Image.fromarray(packed).save(D/(stem+'_MaskMap.png'));Image.new('RGBA',(2048,2048),(0,0,0,255)).save(D/(stem+'_ControlMask.png'));Image.new('RGB',(2048,2048),(0,0,0)).save(D/(stem+'_Emissive.png'))
(O/'MAP_VALIDATION.json').write_text(json.dumps({'atlas':[2048,2048],'MaskMap_RGBA':['metallic','coat','unused zero','1-roughness'],'normal':'Tangent +Y / linear','source_images_unchanged':True,'CS2_shader_tested':False},indent=2));print('R23 native maps prepared')
