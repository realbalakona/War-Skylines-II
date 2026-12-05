from pathlib import Path
from PIL import Image
import numpy as np,shutil,json
R=Path(__file__).resolve().parents[1];A=R/'M1134_R23_Focused_Exterior';O=R/'M1134_R24_Tube_Guide_Repair';P=O/'PBR_Source';D=O/'CS2_Import'
for folder in ['PBR_Source','CS2_Import']:
 for f in (A/folder).glob('*.png'):
  if not(O/folder/f.name).exists():shutil.copy2(f,O/folder/f.name)
stem='M1134_R24_Details'
for key in ['BaseColor','Normal','Roughness','Metallic','Coat','AO']:shutil.copy2(P/f'{stem}_{key}.png',D/f'{stem}_{key}.png')
metal=np.array(Image.open(P/f'{stem}_Metallic.png').convert('L'));coat=np.array(Image.open(P/f'{stem}_Coat.png').convert('L'));rough=np.array(Image.open(P/f'{stem}_Roughness.png').convert('L'));Image.fromarray(np.stack([metal,coat,np.zeros_like(metal),255-rough],axis=-1)).save(D/f'{stem}_MaskMap.png');Image.new('RGBA',(1024,1024),(0,0,0,255)).save(D/f'{stem}_ControlMask.png');Image.new('RGB',(1024,1024),(0,0,0)).save(D/f'{stem}_Emissive.png')
(O/'MAP_VALIDATION.json').write_text(json.dumps({'new_atlas':[1024,1024],'mask_RGBA':['metallic','coat','unused zero','gloss=1-roughness'],'selected_CS2_shader_tested':False},indent=2));print('R24 native maps prepared')
