import bpy,bmesh,ast,json,math
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R27_DETAIL_GEOMETRY.blend'));s=bpy.context.scene;new=[];featurelog=[]
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r23_build.py',['mat']);paint=bpy.data.materials['R27 construction tan'];steel=bpy.data.materials['R27 rods'];dark=mat('R27 source recess',(.025,.029,.025),.78);rubber=mat('R27 source rubber',(.019,.023,.021),.82);optic=mat('R27 neutral opaque lens reflector',(.24,.255,.25),.20,.72);red=mat('R27 rear red lens source',(.20,.008,.006),.27);glass=mat('R27 source prism tint',(.038,.034,.044),.20,.12)
funcs('r23_build.py',['mesh','mark','tube','cyl','extrude','remove']);runtime=lambda:[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
def count(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def high(o,target):
 o['high_detail_source']=True;o['R27_target']=target;o.hide_render=True;o.hide_set(True)
 if o in new:new.remove(o)
 return o
def copy_source(o):
 h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP R27 final '+o.name;return high(h,o.name)
def hpbox(name,c,ds,target,m=paint):
 bpy.ops.mesh.primitive_cube_add(size=1,location=c);o=bpy.context.object;o.name=name;o.scale=ds;o.data.materials.append(m);mod=o.modifiers.new('Manufactured small bevel','BEVEL');mod.width=.0012;mod.segments=2;return high(o,target)
def hpstud(c,axis,target,r=.009,d=.003,m=paint):return high(cyl('HP R27 photographed fastener',c,axis,[(0,r),(d,r*.85)],n=12,m=m,caps=True),target)
def hptube(name,points,r,target,m=paint,n=10):return high(tube(name,points,r,n=n,m=m),target)
def targettree(o):return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons])
# The PP002 opposite rack uses two retainers; the pioneer-tool side has three in
# PP033/041/042. Preserve the distinction rather than mechanically mirroring it.
for prefix in ['R27 bent rack strap 1 -0.9','R27 rack foot washer 1 -0.9']:
 o=bpy.data.objects.get(prefix)
 if o:remove(o)
# Column diameter is a photo-derived ratio correction, not an engineering value.
# PP038/039 show a substantially narrower shaft than R26's 0.82 m cylinder.
column=bpy.data.objects['ETS round rotating column'];ps=[column.matrix_world@v.co for v in column.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;cy=(min(p.y for p in ps)+max(p.y for p in ps))/2;z0=min(p.z for p in ps);z1=max(p.z for p in ps)
for o in list(s.objects):
 if o==column or o.get('R27_target')==column.name:
  for v in o.data.vertices:
   p=o.matrix_world@v.co;p.x=cx+(p.x-cx)*.56;p.y=cy+(p.y-cy)*.56;v.co=o.matrix_world.inverted()@p
column['R27_rebake']=True;featurelog.append({'feature':'mast shaft','reference':'PP038/039, normalized against enclosure width','change':'diameter 0.82 to 0.4592 m; height retained','confidence':'photographic estimate; perspective prevents engineering calibration'})
flange=cyl('R27 upper column annular flange',(cx,cy,0),(0,0,1),[(z1-.008,.228),(z1+.008,.30)],n=12,m=paint,ref='PP038/039',group='R27 launcher')
for i in range(12):hpstud((cx+.274*math.cos(i*math.tau/12),cy+.274*math.sin(i*math.tau/12),z1+.009),(0,0,1),flange.name,.008,.003)
# Keep the lower red units; replace excessive separate dark seal rings with a bake.
for o in list(runtime()):
 if o.name.startswith('Rear red lens recessed seal'):remove(o)
for sign in [-1,1]:
 x=sign*1.22;y=-3.455;z=1.70
 o=mesh(f'R27 upper rear lamp carrier {sign}',[(x+dx,y+dy,z+dz)for dx,dy,dz in[(-.075,0,-.055),(.075,0,-.055),(.075,0,.055),(-.075,0,.055),(-.075,.075,-.055),(.075,.075,-.055),(.075,.075,.055),(-.075,.075,.055)]],[(0,1,2,3),(0,4,5,1),(3,2,6,7)],paint,'R27 rear lights','PP003/040')
 high(cyl('HP R27 upper rear red optic',(x,y-.001,z),(0,-1,0),[(0,.044),(.008,.044)],n=32,m=red,caps=True),o.name)
 featurelog.append({'feature':f'upper rear light {sign}','reference':'PP003/040','change':'separate round optic in supported carrier, opaque daylight fallback','confidence':'layout high; dimensions estimated'})
# The primary PP032/033 vehicle has two erected flat wire-cutter stanchions.
# They are documented exterior fittings, not guessed antennas or an AFV hybrid.
for i,(x,y,z)in enumerate([(-.93,1.47,2.035),(.93,-.30,2.125)]):
 profile=[(y-.025,z),(y+.025,z),(y+.025,z+.80),(y+.10,z+.80),(y+.10,z+.85),(y-.025,z+.85)];vs=[(xx,yy,zz)for xx in[x-.004,x+.004]for yy,zz in profile];mesh(f'R27 documented wire cutter {i}',vs,[(0,1,2,3,4,5),(1,7,8,2),(4,10,11,5)],paint,'R27 roof','PP031/032/033')['double_sided_required']=True
featurelog.append({'feature':'two erected wire cutters','reference':'PP031/032/033; Army Stryker crew training identifies two crew-protection cutters','change':'thin sheet silhouette with hooked top; baseline display pose','confidence':'identity/presence high; heights/locations photographic estimates'})
# Keep the photographed winch recess open; refine the visible drum/casing's
# elliptical cross-section without adding hidden winch mechanisms.
drum=bpy.data.objects['Winch drum exterior silhouette'];vs=[(-1.17-d,.655+.17*math.cos(i*math.tau/8),1.99+.14*math.sin(i*math.tau/8))for d in[0,.29]for i in range(8)];fs=[(i,(i+1)%8,8+(i+1)%8,8+i)for i in range(8)]+[tuple(range(8,16))];me=bpy.data.meshes.new('R27 reference winch casing');me.from_pydata([drum.matrix_world.inverted()@Vector(p)for p in vs],[],fs);me.update();me.materials.append(paint);drum.data=me
for p in me.polygons:p.use_smooth=len(p.vertices)==4
drum['R27_source_rebuilt']=True
for o in runtime():
 if o.name.startswith('Antenna foot'):
  bm=bmesh.new();bm.from_mesh(o.data);top=max(v.co.z for v in bm.verts);ring=[v for v in bm.verts if abs(v.co.z-top)<.0001]
  if len(ring)==4:
   center=sum((v.co for v in ring),Vector())/4;ring.sort(key=lambda v:math.atan2(v.co.y-center.y,v.co.x-center.x))
   try:bm.faces.new(ring)
   except ValueError:pass
   bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data)
  bm.free()
 if o.name.startswith('Antenna whip'):
  top=max(v.co.z for v in o.data.vertices);pts=[v for v in o.data.vertices if abs(v.co.z-top)<.0001]
  if pts:
   c=sum((v.co for v in pts),Vector())/len(pts)
   for v in pts:v.co.x=c.x+(v.co.x-c.x)*.35;v.co.y=c.y+(v.co.y-c.y)*.35
# Make the slender retaining rods terminate in the folded rack ends, and return
# each strap foot to the web rather than leaving its washer floating outboard.
for o in runtime():
 if o.name.startswith('R27 rack')and'retaining rod'in o.name:
  sign=1 if sum(v.co.x for v in o.data.vertices)>0 else-1
  for v in o.data.vertices:
   v.co.x-=sign*.007
   if v.co.y<-2:v.co.y-=.033
   else:v.co.y+=.047
 if o.name.startswith('R27 bent rack strap'):
  for v in o.data.vertices:
   if v.co.z<1.70:v.co.x=(1 if v.co.x>0 else-1)*1.536
 if o.name.startswith('R27 rack foot washer'):
  for v in o.data.vertices:v.co.x=(1 if v.co.x>0 else-1)*1.537
# Gather source geometry before adding relief. Select the highest-detail retained
# original per target; separate authored additions remain in the source map.
sources={}
for o in runtime():
 candidates=[h for h in s.objects if h.type=='MESH'and h.get('high_detail_source')and h.get('R27_target')==o.name]
 if o.name.startswith('Mirror housing'):
  candidates=[h for h in candidates if 'mirror pressed rim'in h.name or 'mirror pane'in h.name]
 elif o.get('group')=='Wheels':candidates=[]
 if o.get('R27_source_rebuilt'):candidates=[]
 base_candidates=[h for h in candidates if h.name.endswith(o.name)]
 if base_candidates:
  base=max(base_candidates,key=count);sources[o.name]=[base]+[h for h in candidates if h not in base_candidates]
 else:sources[o.name]=[copy_source(o)]+candidates
 if o.name.startswith('Mirror housing'):
  sources[o.name]=candidates
def add(o,target):
 if o not in sources.setdefault(target,[]):sources[target].append(o)
 return o
def box(name,c,ds,target,m=paint):return add(hpbox(name,c,ds,target,m),target)
def stud(c,axis,target,r=.009,d=.003,m=paint):return add(hpstud(c,axis,target,r,d,m),target)
def wire(name,pts,r,target,m=paint):return add(hptube(name,pts,r,target,m),target)
# Closed protective door remains closed. Hinge/latch relief and its short top lead
# follow PP014/083; no optics are painted on the cover.
name='ETS closed protective sensor door'
for z in [2.94,3.13]:box('HP R27 sensor hinge leaf',(.775,-.321,z),(.026,.010,.055),name)
box('HP R27 sensor top fitting',(.68,-.327,3.303),(.09,.025,.018),name)
wire('HP R27 sensor short upper lead',[(.68,-.322,3.315),(.73,-.323,3.34),(.78,-.325,3.315)],.003,name,steel)
for x,z in [(.426,2.92),(.426,3.23),(.76,2.94),(.76,3.20)]:stud((x,-.330,z),(0,1,0),name,.007,.003)
# Launcher underside service plates and folded rails, PP038/039. Fine fasteners
# are grouped at actual panel corners instead of a decorative hull-wide grid.
name='ETS pitched twin enclosure'
for y in [-1.88,-1.25,-.63]:
 box('HP R27 underside service cover',(-.22,y,2.826),(.80,.36,.008),name)
 for x in [-.56,.12]:
  for yy in [y-.13,y+.13]:stud((x,yy,2.820),(0,0,-1),name,.007,.003)
for x in [-.73,.20]:box('HP R27 underside folded rail',(x,-1.25,2.818),(.018,1.60,.025),name)
for y in [-2.10,-1.66,-1.20,-.75,-.39]:
 for x in [-.82,.30]:stud((x,y,3.205),(0,0,1),name,.007,.003)
featurelog.append({'feature':'launcher panels/rails/cover hardware','reference':'PP014/038/039/081/083','change':'local geometric source for normal/roughness transfer; primary enclosure profile retained','confidence':'major feature identity high; small offsets photographic estimates'})
# Mirrors: create an actual high-detail annular pressed front around the inset
# reflective pane; the low front is an opaque reflected-material fallback.
for o in runtime():
 if not o.name.startswith('Mirror housing'):continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];lo=[min(p[k]for p in ps)for k in range(3)];hi=[max(p[k]for p in ps)for k in range(3)];c=Vector(((lo[0]+hi[0])/2,lo[1],(lo[2]+hi[2])/2));front=sorted({(round(p.x,6),round(p.z,6))for p in ps if abs(p.y-lo[1])<.00001},key=lambda q:math.atan2(q[1]-c.z,q[0]-c.x));vs=[(x,c.y,z)for x,z in front]+[(c.x+(x-c.x)*.82,c.y+.004,c.z+(z-c.z)*.90)for x,z in front];n=len(front)
 frame=high(mesh('HP R27 mirror pressed front rim',vs,[(i,(i+1)%n,n+(i+1)%n,n+i)for i in range(n)],paint,'HP mirror'),o.name);add(frame,o.name)
 stud((c.x,c.y+.045,c.z-.09),(0,1,0),o.name,.012,.006)
# Main lamp base color has no fixed white studio catchlight. Subtle manufactured
# lens fluting is a normal/bump source; reflection is calculated by the renderer.
for side in ['L','R']:
 name=side+' retained R19 reflector lens'
 for h in sources.get(name,[]):
  h.data.materials.clear();h.data.materials.append(optic)
 nt=optic.node_tree;bs=nt.nodes.get('Principled BSDF')
 if not nt.nodes.get('Fine molded flutes'):
  tc=nt.nodes.new('ShaderNodeTexCoord');wave=nt.nodes.new('ShaderNodeTexWave');wave.name='Fine molded flutes';wave.bands_direction='X';wave.inputs['Scale'].default_value=45;bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.3;bump.inputs['Distance'].default_value=.00012;nt.links.new(tc.outputs['Generated'],wave.inputs['Vector']);nt.links.new(wave.outputs['Color'],bump.inputs['Height']);nt.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
 target=side+' rounded headlamp bowl';sgn=1 if side=='R'else-1
 wire('HP R27 lamp rear wiring',[(sgn*1.05,2.70,1.80),(sgn*1.11,2.67,1.77),(sgn*1.15,2.68,1.72)],.003,target,steel)
 target=side+' side marker mounting housing'
 # Restore the original optic's source as an addition for the integrated marker.
 for h in s.objects:
  if h.get('high_detail_source')and h.get('R27_target')==target and h not in sources[target]:sources[target].append(h)
# Engine grille: dark shallow backing, a framed louver source and finer crossmesh.
name='Engine deck vent';part=bpy.data.objects.get(name)
if part:
 ps=[part.matrix_world@v.co for v in part.data.vertices];x0=min(p.x for p in ps)+.025;x1=max(p.x for p in ps)-.025;y0=min(p.y for p in ps)+.025;y1=max(p.y for p in ps)-.025;tr=targettree(part)
 def deck(x,y):
  hit=tr.ray_cast(Vector((x,y,5)),Vector((0,0,-1)))[0];return hit.z if hit else 2.0
 # Frame is retained from R26; the new relief replaces a parallel-line-only reading.
 for j in range(28):
  y=y0+(j+.5)*(y1-y0)/28;z=(deck(x0,y)+deck(x1,y))/2+.002
  box('HP R27 engine grille louver',((x0+x1)/2,y,z),(x1-x0,.006,.005),name,steel)
 for j in range(7):
  x=x0+(j+.5)*(x1-x0)/7
  wire('HP R27 grille cross mesh',[(x,y0,deck(x,y0)+.003),(x,y1,deck(x,y1)+.003)],.0018,name,steel)
featurelog.append({'feature':'engine grille','reference':'PP032/092','change':'framed shallow louvers with crossmesh source, preserved opaque backing','confidence':'construction high; fine pitch simplified'})
# Viewer connector/lead follows the photographed low deck route, not a new sensor.
name='Driver viewer compact body'
box('HP R27 viewer connector',(-.525,1.69,2.045),(.025,.035,.026),name,steel)
wire('HP R27 viewer visible lead',[(-.525,1.70,2.035),(-.51,1.66,2.015),(-.49,1.63,2.005)],.004,name,steel)
# Photographed between-wheel perforated guard: relief/backing is baked into the
# existing hull surface, with no invented hidden drivetrain or open hull cavity.
name='Continuous angular welded hull';tr=targettree(bpy.data.objects[name])
for yy in [1.22,1.28,1.34,1.40,1.46]:
 for zz in [1.00,1.06,1.12,1.18]:
  hit=tr.ray_cast(Vector((-3,yy,zz)),Vector((1,0,0)))[0]
  if hit:add(high(cyl('HP R27 visible guard perforation',hit+Vector((-.001,0,0)),(-1,0,0),[(0,.009),(.001,.009)],n=12,m=dark,caps=True),name),name)
featurelog.append({'feature':'visible underbody guard','reference':'PP033/044/045','change':'perforated guard relief on existing backing; underbody kept economical','confidence':'visible side supported; hidden/rear suspension not reconstructed'})
# Pioneer carrier: high-detail recess frames, captive washers and relief straps.
# Rectangular dark backings are material/depth sources, never painted outlines.
name='R27 port pioneer tool carrier'
for y,z,w,h in [(-1.36,1.49,.46,.09),(-2.10,1.49,.52,.09),(-2.76,1.49,.25,.09),(-1.85,1.32,.52,.09),(-2.43,1.32,.27,.09),(-2.82,1.32,.22,.09)]:
 box('HP R27 tool board recessed backing',(-1.359,y,z),(.003,w,h),name,paint)
 for yy in [y-w/2,y+w/2]:box('HP R27 tool window edge',(-1.363,yy,z),(.004,.008,h),name)
 for zz in [z-h/2,z+h/2]:box('HP R27 tool window edge',(-1.363,y,zz),(.004,w,.008),name)
for y,z in [(-1.15,1.53),(-1.63,1.54),(-2.36,1.54),(-2.92,1.54),(-1.64,1.26),(-2.45,1.26),(-2.90,1.27)]:stud((-1.366,y,z),(-1,0,0),name,.012,.004)
for y,z,w in [(-1.48,1.40,.36),(-2.22,1.40,.44),(-2.77,1.39,.22)]:wire('HP R27 photographed empty tool retainer',[(-1.364,y-w/2,z),(-1.366,y+w/2,z)],.004,name)
featurelog.append({'feature':'pioneer board','reference':'PP033/041/042 versus plain opposite side PP002','change':'one sided carrier; recess/retainer/captive-fastener bake sources; no guessed tools or mirrored board','confidence':'feature identity high; scaled placement estimated'})
# New straps keep the large washer in geometry; the bolt and stamped bends bake.
for o in runtime():
 if o.name.startswith('R27 rack foot washer'):
  ps=[o.matrix_world@v.co for v in o.data.vertices];c=sum(ps,Vector())/len(ps);sign=1 if c.x>0 else-1;stud(c,(sign,0,0),o.name,.017,.005)
 if o.name.startswith('R27 bent rack strap'):
  ps=[o.matrix_world@v.co for v in o.data.vertices];y=sum(p.y for p in ps)/len(ps);sign=1 if sum(p.x for p in ps)>0 else-1
  box('HP R27 strap pressed edge',(sign*1.558,y,1.91),(.003,.027,.23),o.name)
# Driver, deck and hatch fasteners are reused locations from the existing local
# photo work, with spring coils and cap/cover relief carried in the bake.
for name in ['Closed driver armored hatch','Restored gunner roof hatch','Restored rear loader hexagonal hatch','Upper glacis access plate']:
 o=bpy.data.objects.get(name)
 if not o:continue
 faces=sorted(o.data.polygons,key=lambda p:p.area,reverse=True);f=next((p for p in faces if (o.matrix_world.to_3x3()@p.normal).z>.6),faces[0]);ps=[o.matrix_world@o.data.vertices[i].co for i in f.vertices];c=sum(ps,Vector())/len(ps)
 for p in ps[::max(1,len(ps)//4)][:4]:q=c*.15+p*.85;stud(q+Vector((0,0,.001)),(0,0,1),name,.008,.0025)
for name in ['Rear loader major spring barrel','Rear loader hinge spring envelope']:
 o=bpy.data.objects.get(name)
 if not o:continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];a=min(p.x for p in ps);b=max(p.x for p in ps);cy=sum(p.y for p in ps)/len(ps);cz=sum(p.z for p in ps)/len(ps);rr=max(math.hypot(p.y-cy,p.z-cz)for p in ps);pts=[(a+(b-a)*i/160,cy+(rr-.002)*math.cos(i*math.tau/12),cz+(rr-.002)*math.sin(i*math.tau/12))for i in range(161)];wire('HP R27 loader spring winding',pts,.002,name,steel)
# Rear carrier lips, gussets and loops remain geometric in the local detail source.
for name in ['Rear folded stowage tray -1','Rear folded stowage tray 1']:
 o=bpy.data.objects.get(name)
 if not o:continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];a=[min(p[k]for p in ps)for k in range(3)];b=[max(p[k]for p in ps)for k in range(3)]
 for x in [a[0],b[0]]:wire('HP R27 carrier folded rim',[(x,a[1],a[2]+(b[2]-a[2])*.48),(x,b[1],b[2])],.003,name)
 for x in [a[0]+.035,b[0]-.035]:wire('HP R27 empty carrier strap loop',[(x,b[1]-.002,b[2]-.025),(x,b[1]-.018,b[2]-.025),(x,b[1]-.018,b[2]-.055),(x,b[1]-.002,b[2]-.055)],.003,name)
# Wheel sources: true round profiles plus reference-supported hardware. Only one
# wheel per physical side is baked, then UVs are reused without mirrored lettering.
for side in ['L','R']:
 tire=bpy.data.objects[f'Wheel_{side}1_Tire'];rim=bpy.data.objects[f'Wheel_{side}1_Rim'];world=tire.matrix_world;sign=1 if (world@Vector((.17,0,0))).x>0 else-1;center=world@Vector((0,0,0));axis=(world.to_3x3()@Vector((1,0,0))).normalized();u=(world.to_3x3()@Vector((0,1,0))).normalized();v=(world.to_3x3()@Vector((0,0,1))).normalized()
 for low,profiles,m in [(tire,[(-.17,.47),(-.11,.55),(.11,.55),(.173,.505),(.177,.4),(.16,.265)],rubber),(rim,[(.178,.29),(.17,.255),(.045,.135),(.112,.08)],paint)]:
  h=high(cyl('HP R27 round '+low.name,center,axis,profiles,n=96,m=m),low.name);sources[low.name]=[h]
 # Shoulder/block layout from PP043 and PP033; small tread forms are baked.
 for j in range(36):
  for lane,x in enumerate([-.105,-.035,.035,.105]):
   a=(j+(lane%2)*.45)*math.tau/36;radial=u*math.cos(a)+v*math.sin(a);tangent=-u*math.sin(a)+v*math.cos(a);c=center+axis*x+radial*.550
   ob=box('HP R27 offroad tread block',c,(.065,.048,.009),tire.name,rubber);ob.rotation_euler=Matrix((axis,tangent,radial)).transposed().to_euler()
 rt=targettree(rim)
 for number,radius,size in [(20,.265,.008),(8,.174,.016)]:
  for j in range(number):
   a=j*math.tau/number;yy=center.y+radius*math.cos(a);zz=center.z+radius*math.sin(a);hit=rt.ray_cast(Vector((sign*3,yy,zz)),Vector((-sign,0,0)))[0]
   if hit:stud(hit+Vector((sign*.001,0,0)),(sign,0,0),rim.name,size,.006 if number==20 else .012)
 # Correctly oriented embossing from the clearly legible tire in PP043.
 for text,radius,start,step,size in [('MICHELIN',.455,118,-8,.026),('12.00 R20',.414,119,-7,.021)]:
  for i,ch in enumerate(text):
   if ch==' ':continue
   a=math.radians(start+step*i);U=Vector((0,sign,0));Z=Vector((0,0,1));normal=Vector((sign,0,0));p=center+U*(radius*math.cos(a))+Z*(radius*math.sin(a));hit=targettree(tire).ray_cast(Vector((sign*3,p.y,p.z)),Vector((-sign,0,0)))[0]
   if hit is None:continue
   tangent=U*math.sin(a)-Z*math.cos(a);vertical=normal.cross(tangent);curve=bpy.data.curves.new('R27 photographic tire emboss','FONT');curve.body=ch;curve.size=size;curve.extrude=.0005;curve.bevel_depth=.00015;ob=bpy.data.objects.new('HP R27 tire marking '+ch,curve);s.collection.objects.link(ob);ob.location=hit+normal*.0004;ob.rotation_euler=Matrix((tangent,vertical,normal)).transposed().to_euler();curve.materials.append(rubber);bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.convert(target='MESH');add(high(ob,tire.name),tire.name)
featurelog.append({'feature':'wheel face and tire detail','reference':'PP033/043/044/045','change':'20 outer fasteners, eight large inner nuts, off-road tread source and verified readable markings; repeated side-specific UVs planned','confidence':'hardware counts from visible wheel; fine relief/letter placement photographic estimate'})
# Conform the manufactured tool carrier as one plane parallel to the existing
# hull side. Original construction stood too far outboard at the bottom edge.
boardnames={o.name for o in runtime()if o.get('group')=='R27 tool carrier'}
for o in list(s.objects):
 if o.name in boardnames or o.get('R27_target')in boardnames:
  for v in o.data.vertices:
   p=o.matrix_world@v.co;p.x+=.087-.3015873*(p.z-1.4);v.co=o.matrix_world.inverted()@p
  o.data.update()
for y,z in [(-1.15,1.38),(-2.90,1.36)]:
 hulltree=targettree(bpy.data.objects['Continuous angular welded hull']);hit=hulltree.ray_cast(Vector((-3,y,z)),Vector((1,0,0)))[0];outer=-1.258-.3015873*(z-1.4)
 if hit:
  ob=mesh('R27 tool carrier seated tab',[(x,yy,z)for x,yy in[(hit.x-.001,y-.018),(outer,y-.018),(outer,y+.018),(hit.x-.001,y+.018)]],[(0,1,2,3)],paint,'R27 tool carrier','PP041/042');ob['double_sided_required']=True;sources[ob.name]=[copy_source(ob)]
# Add all newly authored sources and guarantee a source for new flange/lamp parts.
for h in list(s.objects):
 if h.get('high_detail_source')and h.get('R27_target')in sources and h.name.startswith('HP R27 photographed fastener'):add(h,h['R27_target'])
for o in new:
 if not o.get('high_detail_source'):
  o['R27_rebake']=True
  if not o.data.uv_layers:o.data.uv_layers.new(name='UV0_CS2')
  if o.name not in sources:sources[o.name]=[copy_source(o)]
for o in s.objects:
 if o.get('high_detail_source'):o.hide_render=True;o.hide_set(True)
 else:o.hide_render=False;o.hide_set(False)
data={'low_triangles':sum(count(o)for o in runtime()),'sources':{n:[h.name for h in hs]for n,hs in sources.items()},'features':featurelog,'status':'geometry and editable local sources; bake/export/QA pending'}
(O/'Work/HIGH_DETAIL_SOURCES.json').write_text(json.dumps(data,indent=2));assert data['low_triangles']<=7000,data['low_triangles'];bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_HIGH_READY.blend'));print('HIGH_READY',data['low_triangles'],'sources',sum(len(h)for h in sources.values()),flush=True)
