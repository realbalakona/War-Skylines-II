import bpy,bmesh,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BASE.blend'));s=bpy.context.scene;new=[]
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r23_build.py',['mat','sig']);paint=mat('M1134_R25_Paint',(.37,.285,.155));steel=mat('M1134_R25_Steel',(.045,.052,.045),.65,.35);funcs('r23_build.py',['mark','mesh','tube','cyl','remove']);funcs('r20_export.py',['stats'])
affected=lambda o:any(o.name.startswith(n)for n in ['Tube interior shaded cap','TOW dark inner sleeve','Port exhaust downturned','Winch shoulder protective','R24 exposed winch rope eye'])
protected={o.name:sig(o)for o in s.objects if o.type=='MESH'and not affected(o)}
for o in list(s.objects):
 if o.type=='MESH'and o.name.startswith('Tube interior shaded cap'):remove(o)
for o in list(s.objects):
 if o.type=='MESH'and o.name.startswith('TOW dark inner sleeve'):
  pts=[o.matrix_world@v.co for v in o.data.vertices];cx=(min(p.x for p in pts)+max(p.x for p in pts))/2;cz=(min(p.z for p in pts)+max(p.z for p in pts))/2;name=o.name;remove(o)
  ob=cyl(name,(cx,-2.225,cz),(0,1,0),[(0,.132),(1.90,.132)],n=12,m=steel,group='Launcher');ob['state']='empty/open at both ends'
for name in ['Port exhaust downturned armored deflector','Winch shoulder protective hood']:
 o=bpy.data.objects[name]
 for v in o.data.vertices:
  if abs(v.co.z-2.13)<1e-4:v.co.z+=.006
 bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();indices=(0,3,7,4)if name.startswith('Port')else(3,7,4,0)
 try:bm.faces.new([bm.verts[i]for i in indices])
 except ValueError:pass
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.materials.clear();o.data.materials.append(paint)
# Continuous rounded eye, not two independent crossed rods. Return ends remain in the rear recess.
o=bpy.data.objects['R24 exposed winch rope eye'];T=o.matrix_world.copy();remove(o)
o=tube('R25 continuous winch rope eye',[(-.024,2.455,1.982),(-.024,2.59,1.982),(0,2.63,1.982),(.024,2.59,1.982),(.024,2.455,1.982)],.012,n=3,m=steel,group='R25 guide',ref='PP057/096');o.matrix_world=T
for ob in new:
 ob.data.uv_layers.new(name='UV0_CS2')
 for loop in ob.data.uv_layers.active.data:loop.uv=(.5,.5)
for name,signature in protected.items():assert sig(bpy.data.objects[name])==signature,name
parts=[o for o in s.objects if o.type=='MESH'];st=stats(parts);assert st['triangles']<7000 and st['degenerate_triangles']==0
(O/'BUILD_VALIDATION.json').write_text(json.dumps({'stats':st,'protected':protected,'configuration':'early display, empty TOW apertures open at both ends; no missiles/caps invented','shoulder':'6 mm coplanar-overlap repair, closed inboard boundaries; genuine outboard opening preserved','guide':'continuous exposed rope eye; hidden winch return not reconstructed'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/CORRECTED.blend'));print('R25 corrected',st,flush=True)
