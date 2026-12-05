import bpy,bmesh,ast,json,math,hashlib
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R23_LOD0_ONLY.blend'));s=bpy.context.scene;new=[]
def extract(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
extract('r23_build.py',['mat','sig']);paint=mat('R24 paint',(.37,.285,.155));steel=mat('R24 tube exterior',(.072,.078,.069),.56,.4);dark=mat('R24 bore base',(.008,.012,.009),.86);rope=mat('R24 winch rope',(.13,.14,.13),.53,.65)
extract('r23_build.py',['mark','mesh','remove','tube','cyl']);audit=json.loads((O/'R23_TARGET_AUDIT.json').read_text());protected=audit['protected_signatures']
# Existing angled 4+4 arrangement is retained. Seat complete rear ends clear of the ETS sidewall.
tubes=[o for o in s.objects if o.type=='MESH'and o.name.startswith('Smoke bank ')and'open tube'in o.name];groups={i:[o for o in tubes if o.name.startswith(f'Smoke bank {i} ')]for i in [0,1]};bank_records=[]
for i,members in groups.items():
 axis=Vector(members[0]['lathe_axis']).normalized();centers=[Vector(o['lathe_center'])for o in members];u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u);minx=min((c+.042*(math.cos(j*math.tau/32)*u+math.sin(j*math.tau/32)*v)).x for c in centers for j in range(32));shift=max(0,.844-minx)
 for o in members:remove(o)
 old=bpy.data.objects.get('Smoke bank wedge carrier '+str(i));remove(old)
 centers=[c+Vector((shift,0,0))for c in centers]
 for k,c in enumerate(centers):
  ob=cyl(f'R24 smoke bank {i} tube {k}',c,axis,[(0,.042),(.235,.042)],n=8,m=steel,ref='PP015/083',group='R24 smoke')
  # Actual planar rear closure. No internal support plates or fan apex inside the bore.
  bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table();face=bm.faces.new([bm.verts[j]for j in reversed(range(8))]);bm.to_mesh(ob.data);bm.free();ob.data.materials.append(dark);ob.data.polygons[-1].material_index=1;ob.data.polygons[-1].use_smooth=False;ob['double_sided_required']=True;ob['visual_bore_depth_m']=.235
 c=sum(centers,Vector())/4;f=[c-axis*.001+u*a+v*b for a,b in [(-.10,-.10),(.10,-.10),(.10,.10),(-.10,.10)]];back=[]
 rear_x=min(.834,min(p.x for p in f)-.010)
 for p in f[:2]:q=p.copy();q.x=rear_x;back.append(q)
 mesh(f'R24 smoke bank {i} closed rear carrier',f+back,[(0,1,2,3),(0,4,5,1),(3,2,5,4),(0,3,4),(1,5,2)],paint,'R24 smoke','PP015/083')
 bank_records.append({'bank':i,'outboard_shift_m':shift,'axis_unchanged':list(axis),'tube_length_m':.235,'outside_diameter_m':.084,'centers_m':[list(c)for c in centers]})
# Unsupported black L-run: neither an endpoint connector nor this route is established by PP023/038.
remove('ETS supported external connection')
# Correct only the insert and side housings. Preserve the existing fitted base and ribs exactly.
T=bpy.data.objects['Cable guide flared exit casing'].matrix_world.copy()
for o in list(s.objects):
 if o.type=='MESH'and o.name.startswith(('Cable guide flared exit casing','Cable guide bore depth','Cable guide side roller housing','Visible supported cable')):remove(o)
z=1.802;cz=z+.180
outline=[(-.075,-.120),(.075,-.120),(.100,-.095),(.100,.095),(.075,.120),(-.075,.120),(-.100,.095),(-.100,-.095)]
inner=[(-.061,-.098),(.061,-.098),(.079,-.080),(.079,.080),(.061,.098),(-.061,.098),(-.079,.080),(-.079,-.080)]
vs=[(x,y,cz+zz)for y,profile in [(2.585,outline),(2.588,inner),(2.500,inner)]for x,zz in profile];n=8
ob=mesh('R24 compact rounded guide insert',vs,[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(2)for i in range(n)],paint,'R24 guide','PP057/096');ob.matrix_world=T.copy();ob['double_sided_required']=True
# Recessed rear shadow surface conceals the unmodeled winch interior; no functional mechanism claimed.
ob=mesh('R24 guide rear recess',[(.081*math.cos(i*math.tau/8),2.464,cz-.040+.103*math.sin(i*math.tau/8))for i in range(8)],[tuple(reversed(range(8)))],dark,'R24 guide','PP057/096');ob.matrix_world=T.copy()
for sign in [-1,1]:
 profile=[(2.44,z+.070),(2.55,z+.070),(2.55,z+.285),(2.530,z+.305),(2.44,z+.305)];vs=[(sign*x,y,zz)for x in [.092,.155]for y,zz in profile];fs=[tuple(range(5,10)),tuple(reversed(range(5)))]+[(i,(i+1)%5,(i+1)%5+5,i+5)for i in range(5)]
 ob=mesh('R24 cast guide side bank '+str(sign),vs,fs,paint,'R24 guide','PP057/096');ob.matrix_world=T.copy()
# Only the photographed exposed rope eye; both ends enter the dark rear recess.
ob=tube('R24 exposed winch rope eye',[(-.024,2.455,cz),(0,2.630,cz),(.024,2.455,cz)],.012,n=4,m=rope,ref='PP057/096',group='R24 guide');ob.matrix_world=T.copy()
sources={}
for low in list(new):
 if low.get('lathe_profile'):
  c=low['lathe_center'];axis=low['lathe_axis'];profile=json.loads(low['lathe_profile']);hp=cyl('HP '+low.name,c,axis,profile,n=32,m=steel);new.remove(hp)
  bm=bmesh.new();bm.from_mesh(hp.data);bm.verts.ensure_lookup_table();bm.faces.new([bm.verts[j]for j in reversed(range(32))]);bm.to_mesh(hp.data);bm.free();hp.data.materials.append(dark);hp.data.polygons[-1].material_index=1;hp.data.polygons[-1].use_smooth=False
 elif low.get('tube_points'):
  hp=tube('HP '+low.name,json.loads(low['tube_points']),low['tube_radius'],n=12,m=rope);new.remove(hp);hp.matrix_world=low.matrix_world.copy()
 else:
  hp=low.copy();hp.data=low.data.copy();s.collection.objects.link(hp);hp.name='HP '+low.name;mod=hp.modifiers.new('Local edge source','BEVEL');mod.width=.0012;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.5
 hp['high_detail_source']=True;hp.hide_render=True;hp.hide_set(True);sources[low.name]=[hp.name];low['R24_atlas']=True
 # Three shallow vertical flutes on each cast side bank, copied from the existing detail references.
 if low.name.startswith('R24 cast guide side bank'):
  sign=1 if low.name.endswith('1')and not low.name.endswith('-1')else-1
  for y in [2.455,2.490,2.525]:
   h=cyl('HP guide side flute',(sign*.155,y,z+.080),(0,0,1),[(0,.0045),(.205,.0045)],n=10,m=paint);new.remove(h);h.matrix_world=T.copy();h['high_detail_source']=True;h.hide_render=True;h.hide_set(True);sources[low.name].append(h.name)
for name,signature in protected.items():assert sig(bpy.data.objects[name])==signature,name
extract('r20_export.py',['stats']);runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];a=stats(runtime);print('PROPOSED',a,flush=True)
assert a['triangles']<7000 and a['degenerate_triangles']==0
(O/'BUILD_VALIDATION.json').write_text(json.dumps({'baseline_triangles':6982,'stats':a,'protected_signatures':protected,'affected':[o.name for o in new],'high_sources':sources,'banks':bank_records,'black_L_run_removed':'route and endpoint unsupported by PP023/038; original ended above roof','guide_old_outer_width_height_depth_m':[.248,.330,.195],'guide_new_insert_outer_width_height_depth_m':[.200,.240,.088],'guide_dimensions_status':'photographic fit, not measured manufacturer component dimensions'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));print('R24 geometry ready',a['triangles'],'triangles; protected',len(protected),'meshes',flush=True)
