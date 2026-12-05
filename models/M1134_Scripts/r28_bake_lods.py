import bpy,sys,json
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_BAKED.blend'));s=bpy.context.scene;base=L.runtime();report={}
with bpy.data.libraries.load(str(O/'Work/R28_DISTANCE_GEOMETRY.blend'),link=False)as(src,dst):dst.objects=[n for n in src.objects if n.endswith(('_LOD1','_LOD2'))]
for ob in dst.objects:s.collection.objects.link(ob);ob.hide_render=True;ob.hide_set(True)
# Retain a supporting prism-band envelope rather than leaving the far rim floating.
ring=bpy.data.objects['Rotating substantial cupola upper rim'];ps=[ring.matrix_world@v.co for v in ring.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;cy=(min(p.y for p in ps)+max(p.y for p in ps))/2;r=(max(p.x for p in ps)-min(p.x for p in ps))/2;z1=min(p.z for p in ps);z0=min((o.matrix_world@v.co).z for o in base if o.name.startswith('Fixed vision housing')for v in o.data.vertices)
ob=L.lathe('Fixed cupola lower bearing seat_LOD2',(cx,cy,0),(0,0,1),[(z0,r-.035,8),(z1,r-.035,8)],None);ob['LOD']=2;ob['source_name']='Fixed cupola lower bearing seat';ob.hide_render=True;ob.hide_set(True)

for lod,size in[(1,2048),(2,1024)]:
 parts=[o for o in s.objects if o.type=='MESH'and o.get('R28_EXPORT')and o.get('LOD')==lod];hs=[L.copyhigh(o)for o in base];extras=[];dark=L.mat('Distance-only opaque recess impression',(.035,.028,.018),.88)
 if lod==2:
  for sign in[-1,1]:
   for z0,z1 in[(1.915,2.065),(1.625,1.775)]:extras.append(L.mesh('BAKE ONLY far rack recess',[(sign*1.51,y,z)for y,z in[(-3.12,z0),(-.78,z0),(-.78,z1),(-3.12,z1)]],[(0,1,2,3)],dark,hp=True))
  for o in base:
   if 'smoke bank'in o.name and'tube'in o.name:
    c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);extras.append(L.mesh('BAKE ONLY far smoke recess',[c+a*.20+u*x+v*y for x,y in[(-.038,-.038),(.038,-.038),(.038,.038),(-.038,.038)]],[(0,1,2,3)],dark,hp=True))
  for x in[.06,-.40]:
   for y in[-.47,-2.18]:extras.append(L.mesh('BAKE ONLY far TOW dark impression',[(x+dx,y,3.015+dz)for dx,dz in[(-.17,-.17),(.17,-.17),(.17,.17),(-.17,.17)]],[(0,1,2,3)],dark,hp=True))
 sources={o.name:[]for o in parts};sources[parts[0].name]=hs+extras;ims=L.baked_pair(f'LOD{lod}',parts,sources,size,cage=.07,explode=False);mat=L.material_maps(f'LOD{lod}',ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(mat);o.hide_render=True;o.hide_set(True)
 for o in hs+extras:bpy.data.objects.remove(o,do_unlink=True)
 report[lod]={'triangles':sum(L.tri(o)for o in parts),'texture_size':size,'material_count':1,'representation':'source-projected geometry with opaque far recess impressions; no alpha cutout'if lod==2 else'4-sector physical rack perforations and smoke mouths; wheel contours12 sectors'}
 bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Work/R28_LOD{lod}_BAKED.blend'))
for o in base:o.hide_render=False;o.hide_set(False)
s.unit_settings.system='METRIC';s.unit_settings.scale_length=1
(O/'DISTANCE_BAKE.json').write_text(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));print('R28_ALL_LODS_BAKED',report,flush=True)
