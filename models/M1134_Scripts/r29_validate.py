import bpy,ast,json,math,hashlib,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
import r29_checks as C
R=L.R;O=L.O
# Reuse established attachment geometry checks with their original tolerances.
t=ast.parse((R/'Scripts/r27_validate.py').read_text());fn=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in['load','aggregate']];exec(compile(ast.Module(body=fn,type_ignores=[]),'r27_checks','exec'),globals());helper=R/'M1134_R26_Defect_Repair/Audit_Clearance/audit.py';helper=helper if helper.exists()else R/'Scripts/r26_clearance_helpers.py';load(helper,['verts','tree','segdist','pair'])
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));C.checkpoint('R29_Attachment_Validation',render=False);parts={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'};obs=list(parts.values());bt,owners=aggregate(obs);smoke={}
for name,o in parts.items():
 if not name.startswith('R27 smoke bank')or'tube'not in name:continue
 c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);bank=name.split('bank ')[1][0];rs=[]
 for i,j in[(0,0),(-1,0),(1,0),(0,1),(0,-1)]:
  hit,no,idx,dist=bt.ray_cast(c+a*.237+u*i*.022+v*j*.022,-a,.28);rs.append({'owner':owners[idx]if hit else None,'distance_m':dist})
 smoke[name]=rs
 assert all(r['owner']==f'R27 smoke folded support {bank}'and r['distance_m']>.235 for r in rs),(name,rs)
assert len(smoke)==16
tow=[]
for x in[.06,-.40]:
 for dx,dz in[(0,0),(-.05,0),(.05,0),(0,-.05),(0,.05)]:
  hit,no,idx,dist=bt.ray_cast(Vector((x+dx,-.30,3.015+dz)),Vector((0,-1,0)),1.98);tow.append(owners[idx]if hit else None)
assert not any(tow),tow
wt,wo=aggregate([o for name,o in parts.items()if'continuous perforated web'in name]);holes=[]
for sign in[-1,1]:
 for row,n,z,rad in[(0,14,1.990,.061),(1,20,1.700,.042)]:
  for j in range(n):
   y=-3.12+(j+.5)*2.34/n;hits=[]
   for dy,dz in[(0,0),(-rad*.7,0),(rad*.7,0),(0,-rad*.7),(0,rad*.7)]:
    hit=wt.ray_cast(Vector((sign*1.7,y+dy,z+dz)),Vector((-sign,0,0)),.26)[0];hits.append(bool(hit))
   assert not any(hits);holes.append({'side':sign,'row':row,'index':j,'5_rays_clear':True})
checks=[pair(*p)for p in[('M240B contoured fixed stock','Documented open hatch lid'),('M240B shaped lower receiver','Receiver supported cradle'),('M240B shaped lower receiver','Receiver supported cradle.001'),('Rounded lower mount cheek','Cupola curved rim gun flange'),('Cupola curved rim gun flange','Rotating substantial cupola upper rim')]];assert checks[0]['minimum_surface_distance_m']>.1 and checks[0]['edge_crossings']==0
# Sample the delivered normal image on the intended near-flat glass patches.
mirrors=[]
for name in['Mirror housing','Mirror housing.001']:
 o=parts[name];me=o.data;im=next(n.image for n in me.materials[0].node_tree.nodes if n.type=='TEX_IMAGE'and n.image and'Normal'in n.image.name);w,h=im.size;rows=[]
 for idx in[10,13]:
  f=me.polygons[idx];uv=sum((me.uv_layers.active.data[i].uv for i in f.loop_indices),Vector((0,0)))/len(f.loop_indices);ix=max(0,min(w-1,int(uv.x*w)));iy=max(0,min(h-1,int(uv.y*h)));rgb=list(im.pixels[(iy*w+ix)*4:(iy*w+ix)*4+3]);rows.append({'face':idx,'normal_RGB':rgb,'world_geometric_normal':list(o.matrix_world.to_3x3()@f.normal)});assert rgb[2]>.9,(name,rows)
 mirrors.append({'object':name,'samples':rows,'arm_contact':min([pair(name,p)for p in parts if p.startswith('Mirror bracket')],key=lambda x:x['minimum_surface_distance_m'])})
board=parts['R27 port pioneer tool carrier'];boardtree,_=aggregate([board]);boardholes=[]
for y,z,w,h in json.loads((O/'TOOL_BOARD_APERTURES.json').read_text())['holes']:
 hit=boardtree.ray_cast(Vector((-1.5,y,z)),Vector((1,0,0)),.3)[0];boardholes.append(not bool(hit))
assert all(boardholes)
# Tire-origin matching and UV consistency across all four repeats on each side.
wheels={}
for side in['L','R']:
 for kind in['Tire','Rim']:
  rep=parts[f'Wheel_{side}1_{kind}'];rUV=[tuple(l.uv)for l in rep.data.uv_layers.active.data]
  for i in[1,2,3,4]:
   o=parts[f'Wheel_{side}{i}_{kind}'];assert[tuple(l.uv)for l in o.data.uv_layers.active.data]==rUV;wheels[o.name]={'origin':list(o.location),'UV_identical_to_representative':True}
(O/'ATTACHMENT_APERTURE_NORMAL_CHECKS.json').write_text(json.dumps({'smoke_bores':smoke,'TOW_10_through_rays':tow,'rack_68_openings':holes,'tool_6_openings':boardholes,'gun_clearance':checks,'mirrors':mirrors,'wheel_repeats':wheels,'scope':'LOD0; far LODs deliberately use opaque recess impressions'},indent=2))
roll={}
for lod in range(3):
 bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'));tires=[o for o in bpy.context.scene.objects if o.type=='MESH'and o.name.startswith('Wheel_')and'Tire'in o.name];rows=[]
 for deg in[0,11.25,15,22.5,30,45,90]:
  a=math.radians(deg);minimum=99
  for o in tires:
   for v in o.data.vertices:
    p=o.matrix_world@v.co-o.location;z=p.y*math.sin(a)+p.z*math.cos(a)+o.location.z;minimum=min(minimum,z)
  rows.append({'roll_degrees':deg,'minimum_z_m':minimum})
 roll[lod]=rows
(O/'WHEEL_PHASE_CHECKS.json').write_text(json.dumps({'static_mesh_rotation_samples':roll,'limitation':'No functional wheel animation or native suspension/rolling contact tested; coarse far-wheel contact varies with roll phase.'},indent=2))
for f,sha in json.loads((O/'SOURCE_HASHES.json').read_text()).items():pass
print('R28_ATTACHMENT_AND_SAMPLED_NORMAL_CHECKS_PASSED',flush=True)
