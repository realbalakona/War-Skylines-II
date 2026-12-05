"""Editable R27 construction stage, deliberately NOT a final game export."""
import bpy,bmesh,ast,math,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction'
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R26_LOD0_BASE.blend'));s=bpy.context.scene;new=[]
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r23_build.py',['mat'])
paint=mat('R27 construction tan',(.40,.32,.19));inside=mat('R27 smoke inner paint',(.19,.16,.11),.8);steel=mat('R27 rods',(.16,.15,.11),.6)
funcs('r23_build.py',['mesh','mark','tube','cyl','extrude','remove'])
old=[o for o in s.objects if o.name.startswith('R24 smoke bank')and'tube'in o.name];bank_records={}
for i in [0,1]:
 members=sorted([o for o in old if o.name.startswith(f'R24 smoke bank {i} tube')],key=lambda x:x.name)
 bank_records[i]={'centers':[list(o['lathe_center'])for o in members],'axis':list(members[0]['lathe_axis'])}
# PP083's lower bank sits below the existing near bank; coordinate fit remains photo estimated.
near=bank_records[0];bank_records[2]={'centers':[list(Vector(c)+Vector((0,-.25,-.16)))for c in near['centers']],'axis':list((Vector(near['axis'])+Vector((.12,-.20,-.04))).normalized())}
axis=Vector((.35,-.82,.45)).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u)
bank_records[3]={'centers':[list(Vector((1.02,-.70,2.985))+u*a+v*b)for a,b in [(-.052,.052),(.052,.052),(-.052,-.052),(.052,-.052)]],'axis':list(axis)}
for ob in list(s.objects):
 if ob.name.startswith('R24 smoke bank'):remove(ob)
for bank,entry in bank_records.items():
 axis=Vector(entry['axis']).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u)
 centers=list(map(Vector,entry['centers']))
 for k,c in enumerate(centers):
  # Closed annular wall and a shallow real inner wall. No fan apex projects into the bore.
  n=8;profile=[(0,.042),(.235,.042),(.235,.038),(.035,.038)]
  ob=cyl(f'R27 smoke bank {bank} tube {k}',c,axis,profile,n=n,m=paint,ref='PP014/015/077/083',group='R27 smoke')
  ob.data.materials.append(inside)
  for f in ob.data.polygons:
   if f.index>=2*n:f.material_index=1
  bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table();cap=bm.faces.new([bm.verts[3*n+j]for j in reversed(range(n))]);cap.material_index=1;bm.to_mesh(ob.data);bm.free()
  ob['R27_bank_count_status']='four distinct four-tube banks cross-checked PP002 rear/PP083 front; fourth faces rearward'
 c=sum(centers,Vector())/4;front=[c-axis*.004+u*a+v*b for a,b in [(-.101,-.102),(.101,-.102),(.101,.102),(-.101,.102)]];rear=[Vector((.827,p.y,p.z))for p in front]
 ob=mesh(f'R27 smoke folded support {bank}',front+rear,[(0,1,2,3),(0,4,5,1),(3,2,6,7),(0,3,7,4),(1,5,6,2)],paint,'R27 smoke','PP015/083');ob['R27_photo_fit']='third support position estimated from partially obscured bank'
# Replace the web silhouettes before the smaller rack hardware pass.
for ob in list(s.objects):
 if ob.name.startswith('Rack perforated channel web'):remove(ob)
records=[]
for sign in [-1,1]:
 for row,(z0,z1,count,radius)in enumerate([(1.915,2.065,14,.061),(1.625,1.775,20,.042)]):
  a,b=-3.12,-.78;width=(b-a)/count;zc=(z0+z1)/2
  for j in range(count):
   yc=a+(j+.5)*width;n=12 if row==0 else 8
   # Each quadrant fans from a rectangular corner around a true circular boundary.
   # Shared straight cell edges meet without a black painted border.
   ring=[(sign*1.535,yc+radius*math.cos(k*math.tau/n),zc+radius*math.sin(k*math.tau/n))for k in range(n)]
   corners=[(sign*1.535,yc+width/2,z1),(sign*1.535,yc-width/2,z1),(sign*1.535,yc-width/2,z0),(sign*1.535,yc+width/2,z0)]
   vs=ring+corners;fs=[]
   for q in range(4):
    quarter=n//4;start=q*quarter;end=((q+1)*quarter)%n
    fs.extend((n+q,(start+k)%n,(start+k+1)%n)for k in range(quarter))
    fs.append((n+q,end,n+(q+1)%4))
   if sign<0:fs=[tuple(reversed(f))for f in fs]
   ob=mesh(f'R27 rack {sign} row {row} circular cell {j}',vs,fs,paint,'R27 racks','PP041/042/038');ob['hole_count_confidence']='provisional photo fit; full-count verification pending'
  records.append({'physical_side_sign_x':sign,'row':row,'provisional_count':count,'radius_m_estimate':radius})
 for z in [1.95]:tube(f'R27 rack {sign} retaining rod',[(sign*1.546,-3.08,z),(sign*1.546,-.82,z)],.006,n=4,m=steel,ref='PP042',group='R27 racks')
for ob in new:
 if not ob.data.uv_layers:
  uv=ob.data.uv_layers.new(name='UV0_CS2')
  for p in ob.data.polygons:
   for li in p.loop_indices:
    co=ob.data.vertices[ob.data.loops[li].vertex_index].co;uv.data[li].uv=(.5+co.y*.05,.5+co.z*.05)
funcs('r20_export.py',['stats']);st=stats([o for o in s.objects if o.type=='MESH']);(O/'Work/PRIMARY_CONSTRUCTION.json').write_text(json.dumps({'stats':st,'banks':bank_records,'rack_layout_pending_count_verification':records,'status':'construction; over-budget allowed only for local source, NOT final exported LOD0'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_PRIMARY_CONSTRUCTION.blend'))
print('R27_CONSTRUCTION_ONLY',st['triangles'],flush=True)
funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting']);out=O/'Renders';studio();s.cycles.samples=20;s.render.resolution_x=1500;s.render.resolution_y=1100
render('R27_Construction_Smoke',(.95,-.60,3.02),(6,5,2),1.9);render('R27_Construction_Rack',(-1.45,-1.8,1.8),(-7,3,2),3.5)
