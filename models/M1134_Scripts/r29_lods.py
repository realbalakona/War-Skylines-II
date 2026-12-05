"""Retain R28's distance meshes; inherit only the necessary restoration/profile changes."""
import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L;import r29_checks as C
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_BAKED.blend'));s=bpy.context.scene;base=L.runtime();reg=json.loads((O/'PRESERVATION_REGISTRY.json').read_text());changes=[];paint=bpy.data.materials['R29 maintained painted metal']
def clone(src,lod):
 ob=src.copy();ob.data=src.data.copy();s.collection.objects.link(ob);ob.name=src.name+f'_LOD{lod}';ob['LOD']=lod;ob['source_name']=src.name;ob['R29_EXPORT']=True;ob.hide_render=True;ob.hide_set(True);return ob

def replace(src,ob,new):
 new.data.transform(ob.matrix_world.inverted());ob.data=new.data;bpy.data.objects.remove(new,do_unlink=True)
for ob in s.objects:
 if ob.type=='MESH'and not ob.get('high_detail_source')and ob.get('LOD')in[1,2]and len(ob.data.polygons):ob['R29_EXPORT']=True
for name in reg:
 src=bpy.data.objects[name];dst=bpy.data.objects.get(name+'_LOD1')
 if dst is None or not len(dst.data.polygons):
  if dst:bpy.data.objects.remove(dst,do_unlink=True)
  dst=clone(src,1)
  if name=='Winch drum exterior silhouette':
   new=L.lathe('temp mid winch',(-1.29,.655,0),(0,0,1),[(1.855,.17,12),(2.131,.15,12)],paint,False);vs=[v.co for v in new.data.vertices];fs=[f.vertices[:]for f in new.data.polygons]+[tuple(reversed(range(12)))];me=bpy.data.meshes.new('Mid winch closed lower face');me.from_pydata(vs,[],fs);me.update();new.data=me;replace(src,dst,new)
  if name=='R27 upper column annular flange':replace(src,dst,L.lathe('temp mid junction',(0,-1.25,0),(0,0,1),[(2.717,.218,8),(2.717,.265,8),(2.739,.265,8)],paint,False))
  changes.append({'level':1,'source':name,'triangles':L.tri(dst),'method':'restored representation; no entire-assembly culling'})
# Preserve handed origins and coherent rim/tire contact, simplify only the
# nested inner profile for the mid-distance wheel.
for ob in list(s.objects):
 if ob.type!='MESH'or ob.get('LOD')!=1 or not ob.name.startswith('Wheel_'):continue
 c=ob.location.copy();a=Vector((-1,0,0))if c.x<0 else Vector((1,0,0));tire='Tire'in ob.name
 profile=[(-.17,.47,12),(-.11,.55,12),(.105,.55,12),(.165,.505,12),(.177,.275,8)]if tire else[(.178,.29,8),(.178,.275,8),(.15,.190,8),(.175,.085,8)]
 replace(None,ob,L.lathe('temporary inherited mid wheel',c,a,profile,paint,not tire));ob['R29_EXPORT']=True
# Far vision band is an existing continuous opaque prism-band proxy. It is a
# deliberate equivalent, rather than a requirement to repeat every tiny pane.
winch=bpy.data.objects['Winch drum exterior silhouette'];dst=bpy.data.objects.get('Winch drum exterior silhouette_LOD2')
if dst is None:
 dst=clone(winch,2);new=L.lathe('temp far winch',(-1.29,.655,0),(0,0,1),[(1.855,.17,8),(2.131,.15,8)],paint,False);vs=[v.co for v in new.data.vertices];fs=[p.vertices[:]for p in new.data.polygons]+[tuple(reversed(range(8)))];me=bpy.data.meshes.new('Far winch lower face');me.from_pydata(vs,[],fs);me.update();new.data=me;replace(winch,dst,new);changes.append({'level':2,'source':winch.name,'triangles':L.tri(dst),'method':'small silhouette proxy'})
# Bring the retained mid rods to the revised, photographed upper-row position.
for ob in s.objects:
 if ob.type=='MESH'and ob.get('LOD')==1 and'retaining rod'in ob.name:
  points=[ob.matrix_world@v.co for v in ob.data.vertices];delta=1.95-(min(p.z for p in points)+max(p.z for p in points))/2
  for v in ob.data.vertices:p=ob.matrix_world@v.co;p.z+=delta;v.co=ob.matrix_world.inverted()@p
report={}
for lod,size in[(1,2048),(2,1024)]:
 parts=[o for o in s.objects if o.type=='MESH'and o.get('R29_EXPORT')and o.get('LOD')==lod and not o.get('high_detail_source')and len(o.data.polygons)]
 for ob in parts:
  L.select([ob]);mod=ob.modifiers.new('Inherited LOD frozen triangles','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 hs=[L.copyhigh(o)for o in base];extra=[];dark=L.mat('R29 far-only opaque recess',(.035,.028,.018),.88)
 if lod==2:
  for sign in[-1,1]:
   for z0,z1 in[(1.915,2.065),(1.625,1.775)]:extra.append(L.mesh('BAKE ONLY far rack backing',[(sign*1.51,y,z)for y,z in[(-3.12,z0),(-.78,z0),(-.78,z1),(-3.12,z1)]],[(0,1,2,3)],dark,hp=True))
  for o in base:
   if'smoke bank'in o.name and'tube'in o.name:
    c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);extra.append(L.mesh('BAKE ONLY far bore backing',[c+a*.2+u*x+v*y for x,y in[(-.038,-.038),(.038,-.038),(.038,.038),(-.038,.038)]],[(0,1,2,3)],dark,hp=True))
  for x in[.06,-.4]:
   for y in[-.47,-2.18]:extra.append(L.mesh('BAKE ONLY far missile-port impression',[(x+dx,y,3.015+dz)for dx,dz in[(-.17,-.17),(.17,-.17),(.17,.17),(-.17,.17)]],[(0,1,2,3)],dark,hp=True))
 sources={o.name:[]for o in parts};sources[parts[0].name]=hs+extra;ims=L.baked_pair(f'LOD{lod}',parts,sources,size,cage=.035 if lod==1 else .07,explode=False);m=L.material_maps(f'LOD{lod}',ims)
 for ob in parts:ob.data.materials.clear();ob.data.materials.append(m);ob.hide_render=True;ob.hide_set(True)
 for ob in hs+extra:bpy.data.objects.remove(ob,do_unlink=True)
 report[lod]={'triangles':sum(L.tri(o)for o in parts),'materials':1,'texture_resolution':size,'method':'retained R28 distance geometry; restored required assemblies and inherited shallow wheel appearance'if lod==1 else'retained R28 opaque impression proxies; added visible winch casing','preservation_equivalents':'far opaque continuous vision band and shaft/saddle replace micro optical frames/flange'if lod==2 else'nonempty individual restored components'}
 C.checkpoint('R29_After_LOD'+str(lod)+'_Bake',render=False);bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Work/R29_LOD{lod}_BAKED.blend'))
for ob in base:ob.hide_render=False;ob.hide_set(False)
(O/'LOD_CHANGE_LEDGER.json').write_text(json.dumps({'changes':changes,'final':report},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'));print('R29_DISTANCE_LODS_READY',report,flush=True)
