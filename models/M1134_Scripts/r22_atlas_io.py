"""Pillow bridge for Blender, which does not bundle Pillow. Usage: prepare|write."""
from pathlib import Path
from PIL import Image
import numpy as np, sys
O=Path(__file__).resolve().parents[1]/'M1134_R22_Exterior_Audit'
keys=['BaseColor','Roughness','Metallic','Coat','Normal']
if sys.argv[-1]=='prepare':
 data={k:np.asarray(Image.open(O/f'PBR_Source/M1134_R22_Details_{k}.png').convert('RGBA'))[::-1].copy() for k in keys}
 np.savez_compressed(O/'Work/ATLAS_ENCODED_INPUT.npz',**data)
elif sys.argv[-1]=='write':
 data=np.load(O/'Work/ATLAS_ENCODED_OUTPUT.npz')
 for k in data.files:Image.fromarray(data[k][::-1].astype('uint8')).save(O/f'PBR_Source/M1134_R22_Details_{k}.png')
else:raise SystemExit('Use prepare or write')
