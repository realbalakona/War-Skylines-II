import bpy,ast
import numpy as np
from pathlib import Path
R=Path(r'%USERPROFILE%\Downloads\War_Skylines_II_FACTORY_ECONOMY\Asset_Work\M1134');O=R/'M1134_R19_Focused_Rebuild'
for p in [O/'Backup/M1134_R18_EDITABLE_UNCHANGED.blend',O/'Work/Geometry_High_Source.blend',O/'M1134_R19_EDITABLE.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(p));m=bpy.data.objects['Cupola projecting upper rim'].data.materials[0];bs=m.node_tree.nodes['Principled BSDF'];print('SOURCE',p.name,m.name,tuple(bs.inputs['Base Color'].default_value),[(l.from_node.type,l.from_node.name)for l in bs.inputs['Base Color'].links])
 if bs.inputs['Base Color'].is_linked:
  im=bs.inputs['Base Color'].links[0].from_node.image;print('BC',im.filepath,tuple(im.pixels[:4]))
D=O/'Work';P=O/'PBR_Source';t=ast.parse((R/'Scripts/r19_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['create_image','const_image','write']],type_ignores=[]),'helpers','exec'))
for c,name,col in [((.37,.285,.155,1),'TestPaint',True),((.5,.5,1,1),'TestNormal',False)]:
 im=const_image(name,c,col);print('CREATED',name,tuple(im.pixels[:4]));write(im,D/(name+'.png'));print('WRITTEN',tuple(im.pixels[:4]));fresh=bpy.data.images.load(str(D/(name+'.png')),check_existing=False);print('READ',tuple(fresh.pixels[:4]))
