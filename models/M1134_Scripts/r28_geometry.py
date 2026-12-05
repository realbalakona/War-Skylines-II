import bpy,math,json,sys,ast,bmesh
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
R=L.R;O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_P0_VERIFIED.blend'));s=bpy.context.scene;pairs=json.loads((O/'Work/SOURCE_PAIRS.json').read_text())['sources'];sources={k:[bpy.data.objects[n]for n in ns if n in bpy.data.objects]for k,ns in pairs.items()};changes=[]
paint=L.mat('R28 maintained tan paint',(.37,.285,.155),.62);darkpaint=L.mat('R28 protected recess paint',(.25,.19,.105),.75);steel=L.mat('R28 dark bare steel',(.065,.07,.062),.48,.65);rubber=L.mat('R28 tire rubber',(.020,.024,.022),.80)
# Small-scale restrained material variation, not scratches or baked illumination.
for material,amplitude in[(paint,.035),(rubber,.07)]:
 nt=material.node_tree;bs=nt.nodes.get('Principled BSDF');noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=7;noise.inputs['Detail'].default_value=1;mult=nt.nodes.new('ShaderNodeMath');mult.operation='MULTIPLY';mult.inputs[1].default_value=amplitude;add=nt.nodes.new('ShaderNodeMath');add.operation='ADD';add.inputs[1].default_value=bs.inputs['Roughness'].default_value-amplitude/2;nt.links.new(noise.outputs['Fac'],mult.inputs[0]);nt.links.new(mult.outputs[0],add.inputs[0]);nt.links.new(add.outputs[0],bs.inputs['Roughness'])

def replace(o,new):
 before=L.tri(o);me=new.data;me.transform(o.matrix_world.inverted());o.data=me;bpy.data.objects.remove(new,do_unlink=True);o['R28_EXPORT']=True;changes.append({'object':o.name,'before':before,'after':L.tri(o)})
def high(o,target):o['R28_target']=target;o['high_detail_source']=True;o.hide_render=True;o.hide_set(True);return o
def hpstud(c,axis,r,d,m=paint,n=6):
 o=L.lathe('HP R28 hex fastener',c,axis,[(0,r,n),(d*.8,r,n),(d,r*.85,n)],m,True,True)
 for p in o.data.polygons:p.use_smooth=False
 return o
# Higher silhouette resolution goes to facing tire/outer rim, not hidden backs.
tirep=[(-.17,.47,8),(-.11,.55,16),(.105,.55,24),(.165,.505,24),(.174,.275,12)];rimp=[(.178,.29,24),(.178,.275,24),(.15,.255,12),(.055,.145,8),(.125,.085,8)]
for o in list(L.runtime()):
 if o.get('group')!='Wheels':continue
 c=o.location.copy();axis=Vector((-1,0,0))if c.x<0 else Vector((1,0,0));profiles=tirep if o.name.endswith('Tire')else rimp;new=L.lathe('R28 replacement',c,axis,profiles,rubber if o.name.endswith('Tire')else paint,not o.name.endswith('Tire'));replace(o,new)
 if '1_'not in o.name:continue
 hp_profile=[(d,r,128)for d,r,n in profiles]
 if o.name.endswith('Rim'):hp_profile=[(d,r,128)for d,r in[(.178,.29),(.18,.275),(.16,.255),(.145,.245),(.06,.17),(.06,.125),(.13,.105),(.13,.08)]]
 h=high(L.lathe('HP R28 round '+o.name,c,axis,hp_profile,rubber if o.name.endswith('Tire')else paint,not o.name.endswith('Tire'),True),o.name);sources[o.name]=[h]
 if o.name.endswith('Rim'):
  bt=BVHTree.FromPolygons([v.co for v in h.data.vertices],[p.vertices[:]for p in h.data.polygons])
  for count,radius,r in[(20,.265,.009),(8,.175,.019),(8,.106,.006)]:
   for j in range(count):
    a=(j+.12)*math.tau/count;point=c+Vector((axis.x*2,radius*math.cos(a),radius*math.sin(a)));hit=bt.ray_cast(point,-axis)[0]
    if hit is None:continue
    sources[o.name].append(high(L.lathe('HP R28 fastener washer',hit,axis,[(0,r*1.28,16),(.002,r*1.28,16)],paint,True,True),o.name));sources[o.name].append(high(hpstud(hit+axis*.002,axis,r,.014 if count==8 else .006),o.name))
  # Clearly visible central recessed feature and valve/air connection at lower left.
  sources[o.name].append(high(L.lathe('HP R28 hub center recess',c+axis*.130,axis,[(.0002,.008,24),(.001,.008,24)],steel,True,True),o.name))
  for y,z in[(-.14,-.12)]:sources[o.name].append(high(hpstud(c+axis*.105+Vector((0,y,z)),axis,.009,.018,steel,8),o.name))
 else:
  u=Vector((0,1,0));v=axis.cross(u)
  for j in range(40):
   for lane,x in enumerate([-.105,-.035,.035,.105]):
    a=(j+(lane%2)*.43)*math.tau/40;rad=u*math.cos(a)+v*math.sin(a);tan=-u*math.sin(a)+v*math.cos(a);center=c+axis*x+rad*.551;angle=(-1 if lane%2 else 1)*.34;A=axis*math.cos(angle)+tan*math.sin(angle);B=-axis*math.sin(angle)+tan*math.cos(angle);vs=[center+A*dx+B*dy+rad*dz for dx,dy,dz in[(-.030,-.026,-.003),(.030,-.019,-.003),(.030,.026,-.003),(-.030,.019,-.003),(-.030,-.026,.004),(.030,-.019,.004),(.030,.026,.004),(-.030,.019,.004)]];block=L.mesh('HP R28 tread block',vs,[(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],rubber,hp=True);sources[o.name].append(high(block,o.name))
  # Reuse correctly oriented photographed lettering, but not the rejected old tread.
  sources[o.name]+=[ob for ob in s.objects if ob.get('high_detail_source')and ob.get('R27_target')==o.name and 'tire marking'in ob.name]
# Main lens: modest convex depth, not a uniform gray polygon.
optic=L.mat('R28 fluted opaque optical assembly',(.37,.39,.38),.14,.70);amber=L.mat('R28 molded amber lens',(.48,.105,.006),.22)
for m in[optic,amber]:m.node_tree.nodes.get('Principled BSDF').inputs['Coat Weight'].default_value=.25
for o in list(L.runtime()):
 if 'retained R19 reflector lens'in o.name:
  pts=[o.matrix_world@v.co for v in o.data.vertices];c=Vector(((min(p.x for p in pts)+max(p.x for p in pts))/2,max(p.y for p in pts),(min(p.z for p in pts)+max(p.z for p in pts))/2));radius=min(max(p.x for p in pts)-min(p.x for p in pts),max(p.z for p in pts)-min(p.z for p in pts))/2
  new=L.lathe('R28 lens',c,(0,1,0),[(0,radius,16),(.004,radius*.72,8)],optic,True);replace(o,new);hp=high(L.lathe('HP R28 curved lamp lens',c,(0,1,0),[(0,radius,96),(.003,radius*.8,96),(.005,radius*.4,96),(.0055,radius*.06,96)],optic,True,True),o.name);sources[o.name]=[hp]
 if 'D profile amber optic'in o.name:
  hp=L.copyhigh(o);hp.data.materials.clear();hp.data.materials.append(amber)
  for p in hp.data.polygons:p.use_smooth=False
  sources[o.name]=[hp]
# Controlled molded lens relief: generated X/Z, no fan geometry or fixed light spots.
for m,isamber in[(optic,False),(amber,True)]:
 nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');tc=nt.nodes.new('ShaderNodeTexCoord');sep=nt.nodes.new('ShaderNodeSeparateXYZ');nt.links.new(tc.outputs['Generated'],sep.inputs[0]);multi=nt.nodes.new('ShaderNodeMath');multi.operation='MULTIPLY';multi.inputs[1].default_value=math.tau*30
 if not isamber:nt.links.new(sep.outputs['X'],multi.inputs[0])
 else:
  vals=[]
  for name in ['X','Z']:
   sub=nt.nodes.new('ShaderNodeMath');sub.operation='SUBTRACT';sub.inputs[1].default_value=.5;nt.links.new(sep.outputs[name],sub.inputs[0]);sq=nt.nodes.new('ShaderNodeMath');sq.operation='MULTIPLY';nt.links.new(sub.outputs[0],sq.inputs[0]);nt.links.new(sub.outputs[0],sq.inputs[1]);vals.append(sq)
  add=nt.nodes.new('ShaderNodeMath');add.operation='ADD';nt.links.new(vals[0].outputs[0],add.inputs[0]);nt.links.new(vals[1].outputs[0],add.inputs[1]);sqrt=nt.nodes.new('ShaderNodeMath');sqrt.operation='SQRT';nt.links.new(add.outputs[0],sqrt.inputs[0]);nt.links.new(sqrt.outputs[0],multi.inputs[0])
 sine=nt.nodes.new('ShaderNodeMath');sine.operation='SINE';nt.links.new(multi.outputs[0],sine.inputs[0]);bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.00011 if not isamber else .000035;bump.inputs['Strength'].default_value=.35;nt.links.new(sine.outputs[0],bump.inputs['Height']);nt.links.new(bump.outputs[0],bs.inputs['Normal'])
# Replace old overlaid board boxes by actual recessed high-source pockets.
board=bpy.data.objects['R27 port pioneer tool carrier'];holes=[(-1.36,1.49,.46,.09),(-2.1,1.49,.52,.09),(-2.76,1.49,.25,.09),(-1.85,1.32,.52,.09),(-2.43,1.32,.27,.09),(-2.82,1.32,.22,.09)];ys=sorted(set([-3.08,-.98]+[y+sg*w/2 for y,z,w,h in holes for sg in[-1,1]]));zs=sorted(set([1.21,1.57]+[z+sg*h/2 for y,z,w,h in holes for sg in[-1,1]]));vs=[];fs=[]
outline=[(v.co.y,v.co.z)for v in board.data.vertices[:8]]
def inside(y,z):
 odd=False
 for a,b in zip(outline,outline[1:]+outline[:1]):
  if(a[1]>z)!=(b[1]>z)and y<(b[0]-a[0])*(z-a[1])/(b[1]-a[1])+a[0]:odd=not odd
 return odd
for y0,y1 in zip(ys,ys[1:]):
 for z0,z1 in zip(zs,zs[1:]):
  yc=(y0+y1)/2;zc=(z0+z1)/2
  if not inside(yc,zc)or any(abs(yc-y)<w/2-1e-6 and abs(zc-z)<h/2-1e-6 for y,z,w,h in holes):continue
  k=len(vs);vs.extend([(-1.357,y0,z0),(-1.357,y0,z1),(-1.357,y1,z1),(-1.357,y1,z0)]);fs.append((k,k+1,k+2,k+3))
highboard=high(L.mesh('HP R28 pocketed tool board face',vs,fs,paint,hp=True),board.name);sources[board.name]=[highboard]
for y,z,w,h in holes:
 rings=[];vs=[]
 for x,inset in[(-1.357,0),(-1.353,.003),(-1.337,.003)]:
  ring=[(x,y-w/2+inset,z-h/2+inset),(x,y-w/2+inset,z+h/2-inset),(x,y+w/2-inset,z+h/2-inset),(x,y+w/2-inset,z-h/2+inset)];rings.append(len(vs));vs.extend(ring)
 fs=[(j*4+i,j*4+(i+1)%4,(j+1)*4+(i+1)%4,(j+1)*4+i)for j in range(2)for i in range(4)]+[(8,9,10,11)];pocket=high(L.mesh('HP R28 tool pocket walls and backing',vs,fs,paint,hp=True),board.name);pocket.data.materials.append(darkpaint);pocket.data.polygons[-1].material_index=1;sources[board.name].append(pocket)
# Fasteners/retainer strips sit on the new manufactured surface, not beneath it.
for y,z in[(-1.15,1.53),(-1.63,1.54),(-2.36,1.54),(-2.92,1.54),(-1.64,1.26),(-2.45,1.26),(-2.9,1.27)]:sources[board.name].append(high(hpstud((-1.359,y,z),(-1,0,0),.012,.004),board.name))
# Clean source-target plate pairs remove the confirmed normal edge contamination.
for o in L.runtime():
 if o.name.startswith(('Upper shoulder armor','Wheel opening folded lip'))or o.name=='Continuous angular welded hull':
  hp=L.copyhigh(o);hp.data.materials.clear();hp.data.materials.append(paint);sources[o.name]=[hp]
# Mirror normal fix is retained; source frame gets paint and pane gets optical response.
for o in s.objects:
 if o.get('high_detail_source')and 'mirror'in o.name.lower():
  if 'pane'in o.name.lower():
   m=L.mat('R28 mirror optical response',(.07,.08,.075),.16,.75);o.data.materials.clear();o.data.materials.append(m)
  elif 'rim'in o.name.lower():o.data.materials.clear();o.data.materials.append(paint)
# Freeze topology before final bakes.
for o in L.runtime():
 L.select([o]);mod=o.modifiers.new('R28 frozen triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
for o in L.runtime():
 if o.name not in sources:sources[o.name]=[L.copyhigh(o)]
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps({k:[o.name for o in obs]for k,obs in sources.items()},indent=2));(O/'GEOMETRY_STAGE_COUNTS.json').write_text(json.dumps({'total':sum(L.tri(o)for o in L.runtime()),'changes':changes},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_SAMPLES_GEOMETRY.blend'));print('R28_SAMPLE_GEOMETRY',sum(L.tri(o)for o in L.runtime()),flush=True)

