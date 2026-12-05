import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L;import r29_checks as C
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R29 maintained painted metal'];steel=bpy.data.materials['R29 small unpainted recess'];edgepaint=L.mat('R29 restrained panel paint variation',(.345,.265,.147),.64);ledger=json.loads((O/'CUMULATIVE_GEOMETRY_LEDGER.json').read_text());changes=[]
# The sample was inspected before this propagation. Preserve all existing origins.
for side in['L','R']:
 for kind in['Tire','Rim']:
  src=bpy.data.objects[f'Wheel_{side}1_{kind}']
  for i in[2,3,4]:
   ob=bpy.data.objects[f'Wheel_{side}{i}_{kind}'];origin=ob.location.copy();old=L.tri(ob);ob.data=src.data.copy()
   for key in['R28_profile_counts','R29_tire_profile','R29_texel_weight','R29_seam_vertices']:
    if key in src:ob[key]=src[key]
   assert(ob.location-origin).length<1e-8;changes.append({'name':ob.name,'before':old,'after':L.tri(ob),'reason':'propagate approved handed wheel profile; same origin/diameter/track','origin':list(origin)})
# Seat the junction around the polygonal shaft with a small genuine overlap.
flange=bpy.data.objects['R27 upper column annular flange']
for v in flange.data.vertices:
 p=flange.matrix_world@v.co;rad=Vector((p.x,p.y+1.25,0))
 if abs(rad.length-.2296)<.0001:p.x=rad.x*.218/.2296;p.y=-1.25+rad.y*.218/.2296;v.co=flange.matrix_world.inverted()@p
hp=L.copyhigh(flange);P[flange.name]=[hp.name];changes.append({'name':flange.name,'reason':'inner annulus seated into shaft; no floating seam','triangles':L.tri(flange)})

def tree(o):return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[p.vertices[:]for p in o.data.polygons])
def add(ob,target):P.setdefault(target,[]).append(ob.name);return ob

def fastener(target,c,axis,r=.007,height=.003,material=paint):
 return add(L.lathe('HP R29 photographed surface fastener',c,axis,[(0,r,6),(height*.7,r,6),(height,r*.85,6)],material,True,True),target)

def projected_panel(target,xy,axis,raise_m=.0025):
 ob=bpy.data.objects[target];bt=tree(ob);n=Vector(axis);outer=[]
 for p in xy:
  hit=bt.ray_cast(Vector(p)+n*4,-n,8)[0]
  if hit is None:return
  outer.append(hit+n*.0003)
 center=sum(outer,Vector())/len(outer);inner=[p*.97+center*.03+n*raise_m for p in outer];vs=outer+inner;fs=[(i,(i+1)%len(outer),len(outer)+(i+1)%len(outer),len(outer)+i)for i in range(len(outer))]+[tuple(range(len(outer),len(vs)))];h=L.mesh('HP R29 reference access-cover edge and face',vs,fs,edgepaint,hp=True)
 for f in h.data.polygons:
  if f.normal.dot(n)<0:f.flip()
 add(h,target)
 for p in inner:
  c=p*.88+center*.12;fastener(target,c+n*.0003,n)
# PP038 exposes two columns of service-cover divisions on the launcher bottom.
enc='ETS pitched twin enclosure'
for y in[-1.94,-1.30,-.66]:
 for x0,x1 in[(-.61,-.22),(-.18,.21)]:projected_panel(enc,[(x0,y-.22,2.8),(x1,y-.22,2.8),(x1,y+.22,2.8),(x0,y+.22,2.8)],(0,0,-1))
bpy.data.objects[enc]['R29_texel_weight']=1.45
# PP081: raised thin top panel outline and photographed edge fastening rows.
projected_panel(enc,[(-.65,-2.08,4),(.18,-2.08,4),(.18,-.56,4),(-.65,-.56,4)],(0,0,1),.0012)
for target in['Closed driver armored hatch','Restored gunner roof hatch','Restored rear loader hexagonal hatch','Upper glacis access plate','Rear armored ramp','Ramp pedestrian access']:
 ob=bpy.data.objects[target];faces=sorted(ob.data.polygons,key=lambda f:f.area,reverse=True);f=faces[0];ps=[ob.matrix_world@ob.data.vertices[i].co for i in f.vertices];center=sum(ps,Vector())/len(ps);normal=(ob.matrix_world.to_3x3()@f.normal).normalized();ob['R29_texel_weight']=1.4
 # Add corner attachment seats, not a hull-wide decorative dot grid.
 for p in ps[:4]:fastener(target,p*.82+center*.18+normal*.001,normal,.0065,.003)
# Re-establish the visible perforated guard impression on the correct port
# between-wheel side of the hull. These are backed micro-recesses in the bake,
# not claimed see-through runtime geometry or an exact hidden hole count.
name='Continuous angular welded hull';bt=tree(bpy.data.objects[name]);guard=0
for yy in[1.20,1.245,1.29,1.335,1.38,1.425,1.47]:
 for zz in[1.00,1.045,1.09,1.135,1.18]:
  hit,no,idx,dist=bt.ray_cast(Vector((-3,yy,zz)),Vector((1,0,0)),5)
  if hit is None:continue
  normal=Vector((-1,0,0));ring=L.lathe('HP R29 visible perforated guard lip',hit,normal,[(.0005,.008,16),(.0018,.008,16),(.0006,.006,16)],paint,False,True);back=L.lathe('HP R29 visible backed guard recess',hit,normal,[(.0007,.006,16)],steel,True,True);add(ring,name);add(back,name);guard+=1
# PP041/042 rod crosses the lower segment of the upper holes, rather than
# sitting entirely below the openings. Preserve both sides' asymmetry elsewhere.
for ob in L.runtime():
 if ob.name.startswith('R27 rack ')and'retaining rod'in ob.name:
  ps=[ob.matrix_world@v.co for v in ob.data.vertices];old=(min(p.z for p in ps)+max(p.z for p in ps))/2;delta=1.950-old
  for v in ob.data.vertices:p=ob.matrix_world@v.co;p.z+=delta;v.co=ob.matrix_world.inverted()@p
  for name in P[ob.name]:bpy.data.objects[name].location.z+=delta
  changes.append({'name':ob.name,'rod_center_z_before':old,'rod_center_z_after':1.95,'reference':'PP041/042, placement photograph-estimated'})
# Keep six true tool-board holes and add seated captive hardware on solid ligaments.
target='R27 port pioneer tool carrier';ob=bpy.data.objects[target];bt=tree(ob);ob['R29_texel_weight']=1.55
for y,z in[(-1.15,1.54),(-1.63,1.54),(-2.36,1.54),(-2.92,1.54),(-1.64,1.26),(-2.45,1.26),(-2.90,1.27)]:
 hit=bt.ray_cast(Vector((-3,y,z)),Vector((1,0,0)),4)[0]
 if hit:fastener(target,hit+Vector((-.001,0,0)),(-1,0,0),.008,.004)
# Preserve empty carriers; make their supporting folded edges legible in the bake.
for target in['Rear folded stowage tray -1','Rear folded stowage tray 1','R27 upper rear lamp carrier -1','R27 upper rear lamp carrier 1']:
 ob=bpy.data.objects[target];ob['R29_texel_weight']=1.8
 face=max(ob.data.polygons,key=lambda f:f.area);ps=[ob.matrix_world@ob.data.vertices[i].co for i in face.vertices];n=(ob.matrix_world.to_3x3()@face.normal).normalized();center=sum(ps,Vector())/len(ps)
 for p in ps[:3]:fastener(target,p*.8+center*.2+n*.001,n,.006,.003)
# Winch case source: controlled rolled lower edge plus the photographed bottom
# cover. The visible housing is a protected runtime surface, not baked away.
w=bpy.data.objects['Winch drum exterior silhouette'];h=L.lathe('HP R29 rounded winch can source',(-1.29,.655,0),(0,0,1),[(1.855,.168,128),(1.860,.171,128),(1.870,.170,128),(2.123,.151,128),(2.131,.148,128)],paint,False,True);P[w.name]=[h.name];bottom=L.lathe('HP R29 winch underside cover',(-1.29,.655,1.855),(0,0,-1),[(.0003,.168,128),(.001,.08,96)],paint,True,True);add(bottom,w.name)
# All protected assemblies remain nonempty before baking or export.
(O/'ALL_RUNTIME_PRESERVATION.json').write_text(json.dumps({o.name:{'triangles':L.tri(o),'area':sum(p.area for p in o.data.polygons)}for o in L.runtime()},indent=2));(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));ledger.append({'stage':'P1 propagation and P2 source refinement','changes':changes,'guard_recesses':guard,'triangles':sum(L.tri(o)for o in L.runtime()),'whole_components_deleted':[]});(O/'CUMULATIVE_GEOMETRY_LEDGER.json').write_text(json.dumps(ledger,indent=2));C.checkpoint('R29_Geometry_Locked',render=True);bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_GEOMETRY_READY.blend'));print('R29_GEOMETRY_READY',sum(L.tri(o)for o in L.runtime()),flush=True)
