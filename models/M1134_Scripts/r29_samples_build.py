"""Build two handed representatives, gate the actual wheel/lamp bake before propagation."""
import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_P0_BUDGETED.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R29 maintained painted metal'];hardware=L.mat('R29 painted wheel hardware',(.31,.235,.12),.55,.1);rubber=L.mat('R29 tire rubber compound',(.019,.024,.021),.76);treadmat=L.mat('R29 maintained tread rubber',(.024,.029,.025),.74);steel=L.mat('R29 small unpainted recess',(.025,.029,.027),.55,.55)
# Restrained rubber response variation is local material variation, not baked light.
for m in[rubber,treadmat]:
 nt=m.node_tree;p=nt.nodes.get('Principled BSDF');p.inputs['Coat Weight'].default_value=.04;noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=6;noise.inputs['Detail'].default_value=1;mul=nt.nodes.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=.06;add=nt.nodes.new('ShaderNodeMath');add.operation='ADD';add.inputs[1].default_value=.73;nt.links.new(noise.outputs['Fac'],mul.inputs[0]);nt.links.new(mul.outputs[0],add.inputs[0]);nt.links.new(add.outputs[0],p.inputs['Roughness'])
tire=[(-.17,.47,4),(-.11,.55,16),(.105,.55,24),(.165,.505,16),(.177,.275,24)];rim=[(.178,.290,24),(.178,.275,24),(.140,.205,8),(.173,.195,8),(.150,.140,8),(.175,.085,8)]
def install(o,new):new.data.transform(o.matrix_world.inverted());o.data=new.data;bpy.data.objects.remove(new,do_unlink=True)
def smooth_rim(o,profile):
 a=Vector((-1,0,0))if o.location.x<0 else Vector((1,0,0));rings=[i for i,(_,_,n)in enumerate(profile)for j in range(n)];ns=[]
 for f in o.data.polygons:
  k=min(rings[i]for i in f.vertices)
  for li in f.loop_indices:
   p=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co-o.location;rad=(p-a*p.dot(a)).normalized()
   if k==len(profile)-1:n=a
   else:dd=profile[k+1][0]-profile[k][0];dr=profile[k+1][1]-profile[k][1];n=(a*(-dr)+rad*dd).normalized()
   ns.append(o.matrix_world.to_3x3().inverted()@n)
 o.data.normals_split_custom_set(ns)
def stud(c,a,r,h,m):
 ob=L.lathe('HP R29 beveled hex nut',c,a,[(0,r,6),(h*.72,r,6),(h,r*.84,6)],m,True,True)
 for f in ob.data.polygons:f.use_smooth=False
 return ob
for side in['L','R']:
 c=bpy.data.objects[f'Wheel_{side}1_Tire'].location.copy();a=Vector((-1,0,0))if side=='L'else Vector((1,0,0));u=Vector((0,1,0));v=a.cross(u)
 for kind,profile in[('Tire',tire),('Rim',rim)]:
  o=bpy.data.objects[f'Wheel_{side}1_{kind}'];before=L.tri(o);install(o,L.lathe('Temporary R29 wheel',c,a,profile,rubber if kind=='Tire'else paint,kind=='Rim'));o['R28_profile_counts']=[n for d,r,n in profile];o['R29_EXPORT']=True
  if kind=='Tire':o['R29_tire_profile']=json.dumps(profile)
  else:smooth_rim(o,profile);o['R29_texel_weight']=1.65
  L.select([o]);mod=o.modifiers.new('R29 sample frozen triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  if kind=='Rim':
   base=L.copyhigh(o);base.data.materials.clear();base.data.materials.append(paint);P[o.name]=[base.name];bt=BVHTree.FromPolygons([base.matrix_world@x.co for x in base.data.vertices],[f.vertices[:]for f in base.data.polygons])
   def seat(radius,angle):return bt.ray_cast(c+a*2+(u*math.cos(angle)+v*math.sin(angle))*radius,-a,3)[0]
   # Direct PP043 count:20 outer fasteners,8 larger wheel nuts. Radii are
   # photographic estimates relative to the preserved0.29m rim radius.
   for count,radius,r,h,phase in[(20,.213,.0085,.006,math.radians(8)),(8,.133,.0155,.008,0)]:
    for j in range(count):
     q=seat(radius,phase+j*math.tau/count);assert q is not None;washer=L.lathe('HP R29 seated fastener washer',q+a*.0002,a,[(0,r*1.26,24),(.0012,r*1.26,24)],hardware,True,True);nut=stud(q+a*.0014,a,r,h,hardware);P[o.name]+=[washer.name,nut.name]
   # The cover has a compact flat center and cast radial ears, rather than
   # another large conical hub. Geometry remains high source only.
   cover=L.lathe('HP R29 cast hub cover',c,a,[(.166,.111,96),(.177,.095,96)],paint,True,True);P[o.name].append(cover.name)
   for degrees in[12,-8,59,131,176,198,243,308]:
    ang=math.radians(degrees);rad=u*math.cos(ang)+v*math.sin(ang);t=-u*math.sin(ang)+v*math.cos(ang);q=c+rad*.112+a*.173;vs=[c+rad*rr+t*tt+a*d for d in[.163,.174]for rr,tt in[(.092,-.012),(.132,-.014),(.132,.014),(.092,.012)]];ear=L.mesh('HP R29 cast cover fastening ear',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],paint,hp=True)
    if ear.data.polygons[0].normal.dot(a)<0:
     for f in ear.data.polygons:f.flip()
    bolt=stud(q+a*.0015,a,.006,.004,hardware);P[o.name]+=[ear.name,bolt.name]
   centerhole=L.lathe('HP R29 hub center bore impression',c+a*.1773,a,[(0,.006,32),(.0006,.006,32)],steel,True,True);P[o.name].append(centerhole.name)
   # Documented valve/air fitting is at the lower-left part of the wheel face.
   q=seat(.149,math.radians(220));valve=stud(q+a*.001,a,.009,.012,steel);P[o.name].append(valve.name)
  else:
   # Preserve the existing correct lettering sources while replacing the
   # underspecified four-lane checker-like tread with broad staggered blocks.
   keep=[n for n in P[o.name]if'tire marking'in n];base=L.lathe('HP R29 round tire source',c,a,[(d,r,128)for d,r,n in profile],rubber,False,True);P[o.name]=[base.name]+keep
   for j in range(36):
    for lane,x in enumerate([-.075,0,.075]):
     ang=(j+(.45 if lane==1 else 0))*math.tau/36;rad=u*math.cos(ang)+v*math.sin(ang);t=-u*math.sin(ang)+v*math.cos(ang);theta=(-1 if lane!=1 else 1)*.24;A=a*math.cos(theta)+t*math.sin(theta);B=a*math.sin(theta)-t*math.cos(theta);q=c+a*x+rad*.550;vs=[q+A*dx+B*dy+rad*dz for dx,dy,dz in[(-.034,-.032,-.003),(.034,-.025,-.003),(.034,.032,-.003),(-.034,.025,-.003),(-.034,-.032,.005),(.034,-.025,.005),(.034,.032,.005),(-.034,.025,.005)]];h=L.mesh('HP R29 broad staggered tread block',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],treadmat,hp=True);assert h.data.polygons[0].normal.dot(rad)>.9;P[o.name].append(h.name)
    ang=(j+.2)*math.tau/36;rad=u*math.cos(ang)+v*math.sin(ang);t=-u*math.sin(ang)+v*math.cos(ang);n=(a*.6+rad*.8).normalized();A=a*.8-rad*.6;B=-t;q=c+a*.137+rad*.528;vs=[q+A*x+B*y+n*z for x,y,z in[(-.025,-.030,-.002),(.025,-.030,-.002),(.025,.030,-.002),(-.025,.030,-.002),(-.025,-.030,.004),(.025,-.030,.004),(.025,.030,.004),(-.025,.030,.004)]];h=L.mesh('HP R29 shoulder tread continuation',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],treadmat,hp=True);assert h.data.polygons[0].normal.dot(n)>.9;P[o.name].append(h.name)
# Opaque reflector/glass composite: no painted studio highlight, no emission
# or untested transmission. Curved reflector normals carry actual reflection.
reflector=L.mat('R29 aluminized reflector composite',(.64,.67,.69),.12,.9);rb=reflector.node_tree.nodes.get('Principled BSDF');rb.inputs['Coat Weight'].default_value=.45;seal=L.mat('R29 lamp rubber seal',(.010,.012,.010),.38)
nt=reflector.node_tree;tc=nt.nodes.new('ShaderNodeTexCoord');sep=nt.nodes.new('ShaderNodeSeparateXYZ');nt.links.new(tc.outputs['Generated'],sep.inputs[0]);mul=nt.nodes.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=math.tau*30;nt.links.new(sep.outputs['X'],mul.inputs[0]);sine=nt.nodes.new('ShaderNodeMath');sine.operation='SINE';nt.links.new(mul.outputs[0],sine.inputs[0]);bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.00012;bump.inputs['Strength'].default_value=.4;nt.links.new(sine.outputs[0],bump.inputs['Height']);nt.links.new(bump.outputs[0],rb.inputs['Normal'])
for o in L.runtime():
 if'retained R19 reflector lens'not in o.name:continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;cy=min(p.y for p in ps);cz=(min(p.z for p in ps)+max(p.z for p in ps))/2;r=(max(p.x for p in ps)-min(p.x for p in ps))/2;c=Vector((cx,cy,cz));h=L.lathe('HP R29 fluted reflector lens composite',c,(0,1,0),[(0,r,128),(-.006,r*.8,128),(-.018,r*.4,128),(-.022,r*.07,128)],reflector,True,True);edge=L.lathe('HP R29 sealed lens edge',c,(0,1,0),[(.0001,r,128),(-.0005,r*.975,128)],seal,False,True);bulb=L.lathe('HP R29 central reflector bulb seat',c,(0,1,0),[(-.020,.008,48),(-.014,.006,48)],reflector,True,True);P[o.name]=[h.name,edge.name,bulb.name];o['R29_texel_weight']=2.2
# Every sample cohort uses the same intended final atlas resolution.
(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_SAMPLE_GEOMETRY.blend'));sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()}
for label,parts,size,cage in[('WheelSample',[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']],2048,.025),('LampSample',[o for o in L.runtime()if any(k in o.name for k in['retained R19 reflector','D profile amber','rounded headlamp bowl','D shaped indicator frame'])],1024,.04)]:
 ims=L.baked_pair(label,parts,sources,size,cage=cage);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_SAMPLES_BAKED.blend'));L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1600;L.s.render.resolution_y=1200
for name,t,off,z in[('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Tread',(-1.3,2.05,.65),(-4,4,1.8),1.5),('Lamp',(-1.1,2.7,1.8),(-3,7,2),1.4)]:L.render('R29_Sample_'+name,t,off,z)
for m in [m for o in L.runtime()for m in o.data.materials if m and m.name.startswith('M1134_R29_')]:
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=0
L.render('R29_Sample_Wheel_NormalOff',(-1.3,2.05,.55),(-6,1.8,1),1.35);L.render('R29_Sample_Lamp_NormalOff',(-1.1,2.7,1.8),(-3,7,2),1.4)
print('R29_SAMPLES_RENDERED_BEFORE_PROPAGATION',flush=True)
