import bpy,json
from pathlib import Path
R=Path(r'%USERPROFILE%\Downloads\AT_Asset_Pair');bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R18_Exterior/M1134_R18_EDITABLE.blend'))
a=[]
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  o.data.calc_loop_triangles();a.append((o.name,o.get('group'),len(o.data.loop_triangles),list(o.dimensions)))
(R/'M1134_R19_Focused_Rebuild/Source_inventory.json').write_text(json.dumps(a,indent=2))
print([(n,g,t)for n,g,t,d in a if g in ['M240 mount','M240B exterior','Launcher']])
