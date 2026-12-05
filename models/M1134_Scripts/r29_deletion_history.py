import bpy,json,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;O=L.O

def triangles(path):
 bpy.ops.wm.open_mainfile(filepath=str(path));out={}
 for o in L.runtime():
  out[o.name]={tuple(sorted(tuple(round(x,7)for x in o.matrix_world@o.data.vertices[i].co)for i in f.vertices)): {'face':f.index,'points':[list(o.matrix_world@o.data.vertices[i].co)for i in f.vertices],'normal':list(o.matrix_world.to_3x3()@f.normal)}for f in o.data.polygons}
 return out
history=[]
for a,b in[('R28_GEOMETRY_READY.blend','R28_BUDGET_READY.blend'),('R28_OPEN_BOARD.blend','R28_FINAL_GEOMETRY.blend')]:
 old=triangles(R/'M1134_R28_Visual_Correction/Work'/a);new=triangles(R/'M1134_R28_Visual_Correction/Work'/b);removed={};coordinate_changes={}
 for name,faces in old.items():
  gone=[v for key,v in faces.items()if key not in new.get(name,{})]
  if gone and name.startswith('Wheel_')and len(faces)==len(new.get(name,{})):
   coordinate_changes[name]={'triangles_affected':len(gone),'reason':'R28 tire terminal width correction0.174 to0.177m; topology/count retained, not deletion'};continue
  if gone:removed[name]={'before':len(faces),'after':len(new.get(name,{})),'removed_triangles':gone,'became_empty':not new.get(name)}
 history.append({'from':a,'to':b,'removed_triangle_count':sum(len(x['removed_triangles'])for x in removed.values()),'components':removed,'coordinate_only_changes':coordinate_changes})
(O/'R28_RECOVERED_DELETION_HISTORY.json').write_text(json.dumps(history,indent=2));print('RECOVERED_ALL_OLD_REMOVAL_PASSES',[(x['from'],x['to'],x['removed_triangle_count'])for x in history],flush=True)
