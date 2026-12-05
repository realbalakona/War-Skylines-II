"""Purpose-built distance representations; opaque far impressions, no alpha cutout."""
import bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils import Vector,Matrix
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_BAKED.blend'));s=bpy.context.scene;base=L.runtime();lods={0:base};report={}
def clone(src,lod):
 o=src.copy();o.data=src.data.copy();s.collection.objects.link(o);o.name=src.name+f'_LOD{lod}';o['source_name']=src.name;o['LOD']=lod;o['R28_EXPORT']=True;o.hide_render=False;o.hide_set(False);return o
def replace(src,new,lod):
 o=clone(src,lod);new.data.transform(o.matrix_world.inverted());o.data=new.data;bpy.data.objects.remove(new,do_unlink=True);return o
def convex(src,lod):
 o=clone(src,lod);bm=bmesh.new();[bm.verts.new(v.co)for v in o.data.vertices];bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00005);res=bmesh.ops.convex_hull(bm,input=list(bm.verts),use_existing_faces=False);bmesh.ops.delete(bm,geom=list(set(res['geom_unused']+res['geom_interior'])),context='VERTS');bmesh.ops.dissolve_limit(bm,angle_limit=.001,verts=list(bm.verts),edges=list(bm.edges));bm.to_mesh(o.data);bm.free();return o
def planar_strip(src,lod):
 ps=[src.matrix_world@v.co for v in src.data.vertices];x=sum(p.x for p in ps)/len(ps);y0=min(p.y for p in ps);y1=max(p.y for p in ps);z0=min(p.z for p in ps);z1=max(p.z for p in ps);new=L.mesh('temporary folded rack sheet',[(x,y,z)for y,z in[(y0,z0),(y1,z0),(y1,z1),(y0,z1)]],[(0,1,2,3)]);return replace(src,new,lod)
def perforated(src,lod,n=4):
 sign=-1 if'rack -1'in src.name else 1;row=0 if'row 0'in src.name else 1;count=14 if row==0 else 20;r=.061 if row==0 else.042;zc=1.99 if row==0 else 1.7;vs=[];fs=[];w=2.34/count
 for j in range(count):
  yc=-3.12+(j+.5)*w;off=len(vs);vs.extend((sign*1.535,yc+r*math.cos(k*math.tau/n),zc+r*math.sin(k*math.tau/n))for k in range(n));vs.extend((sign*1.535,yc+dy,z)for dy,z in[(w/2,zc+.075),(-w/2,zc+.075),(-w/2,zc-.075),(w/2,zc-.075)])
  for q in range(4):fs.extend([tuple(off+i for i in[n+q,q,(q+1)%4]),tuple(off+i for i in[n+q,(q+1)%4,n+(q+1)%4])])
 if sign<0:fs=[tuple(reversed(f))for f in fs]
 return replace(src,L.mesh('temporary distant rack holes',vs,fs),lod)
def wheel(src,lod):
 c=src.location.copy();a=Vector((-1,0,0))if c.x<0 else Vector((1,0,0))
 if lod==2:
  if src.name.endswith('Rim'):return None
  prof=[(-.17,.47,8),(-.11,.55,8),(.105,.55,8),(.177,.275,8)];cap=True
 elif src.name.endswith('Tire'):prof=[(-.17,.47,12),(-.11,.55,12),(.105,.55,12),(.165,.505,12),(.177,.275,12)];cap=False
 else:prof=[(.178,.29,8),(.15,.255,8),(.055,.145,8),(.125,.085,8)];cap=True
 return replace(src,L.lathe('temporary distance wheel',c,a,prof,None,cap),lod)
for lod in[1,2]:
 obs=[]
 for src in base:
  name=src.name.lower();g=src.get('group');o=None;n=L.tri(src)
  if g=='Wheels':o=wheel(src,lod)
  elif 'continuous perforated web'in name:o=perforated(src,lod)if lod==1 else planar_strip(src,lod)
  elif g=='R27 smoke'and 'tube'in name:
   if lod==2:continue
   c=Vector(src['lathe_center']);a=Vector(src['lathe_axis']);o=replace(src,L.lathe('temporary smoke',c,a,[(0,.042,4),(.235,.042,4),(.235,.038,4)],None),lod)
  elif lod==2 and g=='R27 smoke':
   bank=int(src.name.rsplit(' ',1)[1]);members=[x for x in base if x.name.startswith(f'R27 smoke bank {bank} tube')];vs=[src.matrix_world.inverted()@(x.matrix_world@v.co)for x in members+[src]for v in x.data.vertices];temp=clone(src,lod);temp.data=bpy.data.meshes.new('Bank outer envelope');temp.data.from_pydata(vs,[],[]);o=convex(temp,lod);bpy.data.objects.remove(temp,do_unlink=True);o.name=src.name+f"_LOD{lod}";o["source_name"]=src.name
  elif lod==1:
   if any(k in name for k in['foot washer','operating handle','grab handle','hex fastener','hinge pin','spring envelope','retaining lead','tether','shackle transverse','guide diagonal','lamp side pivot','yoke side','yoke joined','guard welded foot']):continue
   if g=='R20 Gun'and not any(k in name for k in['barrel','stock','receiver','heat shield','pistol grip','feed cover']):continue
   if g=='R20 Mount'and not any(k in name for k in['flange','stepped pintle','supported cradle','transverse pivot']):continue
   if 'interior vision cover'in name:continue
   if any(k in name for k in['fixed vision housing','rounded headlamp bowl','D shaped indicator frame','Documented open hatch'.lower(),'carrier','mirror housing','shackle']):o=convex(src,lod)
   elif g=='R20 Cupola'and any(k in name for k in['lower bearing seat','upper rim']):
    ps=[src.matrix_world@v.co for v in src.data.vertices];z0=min(p.z for p in ps);z1=max(p.z for p in ps);cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;cy=(min(p.y for p in ps)+max(p.y for p in ps))/2;r=max(max(p.x for p in ps)-min(p.x for p in ps),max(p.y for p in ps)-min(p.y for p in ps))/2;o=replace(src,L.lathe('temporary ring',(cx,cy,0),(0,0,1),[(z0,r,12),(z1,r,12),(z1,r-.04,12)],None),lod)
   else:o=clone(src,lod)
  else:
   keep=(name in['continuous angular welded hull','wheel clearance side plate','wheel clearance side plate.001','rear armored ramp','ramp pedestrian access','closed driver armored hatch','ets pitched twin enclosure','ets round rotating column','early ets offset sight housing','documented open hatch lid','rotating substantial cupola upper rim','m240b barrel','m240b contoured fixed stock','m240b shaped lower receiver','short stepped pintle','mirror housing','mirror housing.001','restored rear loader hexagonal hatch']or name.startswith('upper shoulder armor')or'continuous formed lamp guard'in name or'rounded headlamp bowl'in name or'd profile amber optic'in name or'retained r19 reflector'in name or'folded channel return'in name or'bent rack strap'in name or'rear folded stowage tray'in name or'rear mud flap'in name or'rear tail lamp housing'in name or'driver angled vision housing'in name)
   if not keep:continue
   if name=='rotating substantial cupola upper rim':
    ps=[src.matrix_world@v.co for v in src.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;cy=(min(p.y for p in ps)+max(p.y for p in ps))/2;z0=min(p.z for p in ps);z1=max(p.z for p in ps);r=(max(p.x for p in ps)-min(p.x for p in ps))/2;o=replace(src,L.lathe('temporary far cupola',(cx,cy,0),(0,0,1),[(z0,r,8),(z1,r,8),(z1,r-.06,8)],None),lod)
   elif name.startswith('upper shoulder')or name in['continuous angular welded hull','wheel clearance side plate','wheel clearance side plate.001','rear armored ramp','ramp pedestrian access']:o=clone(src,lod)
   else:o=convex(src,lod)
  if o:
   # Local distance fitting simplification; never whole-model decimation.
   protect=any(k in name for k in ['wheel_','continuous angular','shoulder armor','clearance side plate','perforated web','smoke bank','tube mouth','inner sleeve','tube collar'])
   if not protect and L.tri(o)>10:
    ratio=.50 if lod==1 else .32
    if any(k in name for k in ['stock','receiver','enclosure','hatch lid']):ratio=.70 if lod==1 else .50
    L.select([o]);mod=o.modifiers.new('Distance fitting reduction','DECIMATE');mod.ratio=ratio;mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
   bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();obs.append(o)
 lods[lod]=obs;report[lod]={'triangles':sum(L.tri(o)for o in obs),'objects':len(obs)}
 for o in obs:o.hide_render=True;o.hide_set(True)
print('DISTANCE_COUNTS',report,flush=True);(O/'DISTANCE_GEOMETRY.json').write_text(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_DISTANCE_GEOMETRY.blend'))


