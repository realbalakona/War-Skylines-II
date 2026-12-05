"""Reuse the verified local bake implementation for each lower-LOD wheel mesh."""
from pathlib import Path
import sys
p=Path(__file__).with_name('r27_bake.py');t=p.read_text();lod=int(sys.argv[-1]);assert lod in[1,2]
a=t.index('bpy.ops.wm.open_mainfile');b=t.index('for im in bpy.data.images:',a)
t=t[:a]+f"bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R27_EDITABLE.blend'));s=bpy.context.scene;data=json.loads((O/'Work/HIGH_DETAIL_SOURCES.json').read_text());target_lod={lod};low=[o for o in s.objects if o.type=='MESH'and o.get('LOD')==target_lod and not o.get('high_detail_source')and o.get('R27_EXPORT')]\n"+t[b:]
t=t.replace("o['R27_EXPORT']=True;o['LOD']=0","o['R27_EXPORT']=True;o['LOD']=target_lod")
t=t.replace("o.name in ['Wheel_L1_Tire','Wheel_R1_Tire','Wheel_L1_Rim','Wheel_R1_Rim']", "o.name in [n+f'_LOD{target_lod}'for n in ['Wheel_L1_Tire','Wheel_R1_Tire','Wheel_L1_Rim','Wheel_R1_Rim']]")
a=t.index("groups=[('Body'");b=t.index('def select(obs)',a)
t=t[:a]+"groups=[(f'Wheels_LOD{target_lod}',representatives,1024 if target_lod==1 else 512)];records={};newmats={}\n\n"+t[b:]
t=t.replace("data['sources'].get(part.name,[])","data['sources'].get(part.get('source_name',part.name),[])")
t=t.replace("s.render.bake.cage_extrusion=.035;s.render.bake.max_ray_distance=.12", "s.render.bake.cage_extrusion=.12;s.render.bake.max_ray_distance=.28")
t=t.replace("f'Wheel_{side}1_{kind}'","f'Wheel_{side}1_{kind}_LOD{target_lod}'").replace("f'Wheel_{side}{i}_{kind}'","f'Wheel_{side}{i}_{kind}_LOD{target_lod}'")
t=t.replace("newmats.get('Wheels',src.data.materials[0])","newmats[f'Wheels_LOD{target_lod}']")
t=t.replace("o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))","o.hide_render=bool(o.get('high_detail_source'))or o.get('LOD',0)!=0;o.hide_set(o.hide_render)")
t=t.replace("(O/'BAKE_REPORT.json')","(O/f'LOD{target_lod}_WHEEL_BAKE_REPORT.json')").replace("filepath=str(O/'Work/R27_BAKED.blend')","filepath=str(O/'M1134_R27_EDITABLE.blend')")
exec(compile(t,str(p),'exec'),{'__file__':str(p),'__name__':'__main__'})
