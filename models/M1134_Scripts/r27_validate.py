import bpy,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction'
def load(file,names):
 t=ast.parse(file.read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),str(file),'exec'),globals())
load(R/'M1134_R26_Defect_Repair/Audit_Clearance/audit.py',['verts','tree','segdist','pair'])
def aggregate(obs):
 vs=[];fs=[];owners=[]
 for o in obs:
  start=len(vs);vs.extend(verts(o))
  for p in o.data.polygons:fs.append(tuple(start+i for i in p.vertices));owners.append(o.name)
 return BVHTree.FromPolygons(vs,fs),owners
report={}
for lod in range(3):
 bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'));parts={o.get('source_name',o.name):o for o in bpy.context.scene.objects if o.type=='MESH'};obs=list(parts.values());bt,owners=aggregate(obs);smoke={}
 for name,o in parts.items():
  if not name.startswith('R27 smoke bank')or'tube'not in name:continue
  c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);rays=[];bank=name.split('bank ')[1][0]
  for i in range(-2,3):
   for j in range(-2,3):
    if i*i+j*j>4:continue
    hit,no,idx,dist=bt.ray_cast(c+a*.237+u*i*.011+v*j*.011,-a,.245);rays.append({'owner':owners[idx]if hit else None,'distance':dist})
  bad=[r for r in rays if r['owner']!=parts[f'R27 smoke folded support {bank}'].name or r['distance']<.235]
  smoke[name]={'rays':len(rays),'bad':bad,'depth_range_m':[min(r['distance']for r in rays if r['distance']is not None),max(r['distance']for r in rays if r['distance']is not None)]}
 assert len(smoke)==16 and all(not r['bad']for r in smoke.values()),smoke
 tow=[]
 for x in [.06,-.40]:
  for dx,dz in[(0,0),(-.05,0),(.05,0),(0,-.05),(0,.05)]:
   start=Vector((x+dx,-.30,3.015+dz));hit,no,idx,dist=bt.ray_cast(start,Vector((0,-1,0)),1.98);tow.append(owners[idx]if hit else None)
 assert not any(tow),tow
 web=[o for name,o in parts.items()if'continuous perforated web'in name];wt,wo=aggregate(web);holes=[]
 for sign in[-1,1]:
  for row,n,z,radius in [(0,14,1.990,.061),(1,20,1.700,.042)]:
   for i in range(n):
    y=-3.12+(i+.5)*2.34/n;bad=[]
    for dy,dz in[(0,0),(-radius*(.65 if lod==2 else .75),0),(radius*(.65 if lod==2 else .75),0),(0,-radius*(.65 if lod==2 else .75)),(0,radius*(.65 if lod==2 else .75))]:
     hit,no,idx,dist=wt.ray_cast(Vector((sign*1.7,y+dy,z+dz)),Vector((-sign,0,0)),.26)
     if hit:bad.append(wo[idx])
    holes.append({'side_sign_x':sign,'row':row,'index':i,'blocked_in_web':bad})
 assert len(holes)==68 and not any(h['blocked_in_web']for h in holes),holes
 norms={'finite':all(math.isfinite(x)for o in obs for p in o.data.polygons for x in p.normal),'zero_normals':sum(p.normal.length<.9 for o in obs for p in o.data.polygons)};assert norms['finite']and not norms['zero_normals']
 report[str(lod)]={'smoke_bores':smoke,'TOW_rays':tow,'rack_openings':holes,'normals':norms,'sheet_shading':'thin smoke shells, straps and rack sheets require two-sided native shading; editor behavior not tested'}
 if lod==0:
  pairs=[('M240B contoured fixed stock','Documented open hatch lid'),('M240B shaped lower receiver','Receiver supported cradle'),('M240B shaped lower receiver','Receiver supported cradle.001'),('Rounded lower mount cheek','Cupola curved rim gun flange'),('Cupola curved rim gun flange','Rotating substantial cupola upper rim')];checks=[pair(*p)for p in pairs];assert checks[0]['minimum_surface_distance_m']>.10 and checks[0]['edge_crossings']==0;assert checks[1]['edge_crossings']and checks[2]['edge_crossings'];report['0']['gun_clearances']=checks
  mirrors=[]
  for n,o in parts.items():
   if n.startswith('Mirror housing'):
    brackets=[p for p in parts if p.startswith('Mirror bracket')];links=[pair(n,b)for b in brackets];mirrors.append({'housing':n,'nearest_arm':min(links,key=lambda x:x['minimum_surface_distance_m'])})
  report['0']['mirrors']=mirrors
  wheels={}
  for name,o in parts.items():
   if name.startswith('Wheel_'):
    ps=verts(o);wheels[name]={'bounds':[[min(p[k]for p in ps)for k in range(3)],[max(p[k]for p in ps)for k in range(3)]],'normal_map_strengths':[n.inputs['Strength'].default_value for m in o.data.materials for n in m.node_tree.nodes if n.type=='NORMAL_MAP']}
  report['0']['wheels']=wheels
  duplicates={};seen={}
  for o in obs:
   for p in o.data.polygons:
    key=tuple(sorted(tuple(round(x,6)for x in o.matrix_world@o.data.vertices[i].co)for i in p.vertices))
    if key in seen:duplicates.setdefault(seen[key]+' / '+o.name,0);duplicates[seen[key]+' / '+o.name]+=1
    seen[key]=o.name
  report['0']['coincident_faces_across_objects']=duplicates
source=R/'M1134_R26_Defect_Repair/M1134_R26_EDITABLE.blend';report['R26_SHA256']=hashlib.sha256(source.read_bytes()).hexdigest();assert report['R26_SHA256']=='de8cc1f11e3a1028eb6845e1eb07e6f1d5b0b94dbe27a72d5fb96dd52927ac88'
(O/'ATTACHMENT_APERTURE_NORMAL_CHECKS.json').write_text(json.dumps(report,indent=2));print('R27_ATTACHMENTS_AND_APERTURES_CHECKED',flush=True)
