import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
bpy.ops.wm.open_mainfile(filepath=str(L.O/'Work/R28_FINAL_GEOMETRY.blend'));(L.O/'Work/RUNTIME_OBJECTS.json').write_text(json.dumps([{'name':o.name,'group':o.get('group','Other'),'triangles':L.tri(o),'origin':list(o.location),'bounds':[[min((o.matrix_world@v.co)[k]for v in o.data.vertices),max((o.matrix_world@v.co)[k]for v in o.data.vertices)]for k in range(3)]}for o in L.runtime()],indent=2))
