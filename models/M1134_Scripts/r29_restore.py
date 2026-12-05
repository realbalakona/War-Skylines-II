import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;O=L.O;base=R/'M1134_R28_Visual_Correction/M1134_R28_EDITABLE.blend';bpy.ops.wm.open_mainfile(filepath=str(base));names=[x['name']for x in json.loads((R/'Independent_Review_R28/emptied_runtime_components.json').read_text())];P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=L.mat('R29 maintained painted metal',(.37,.285,.155),.60);optic=L.mat('R29 opaque vision prism',(.035,.047,.042),.14,.40);dark=L.mat('R29 dark recessed metal',(.035,.038,.034),.75);restored=[]
with bpy.data.libraries.load(str(R/'M1134_R28_Visual_Correction/Work/R28_GEOMETRY_READY.blend'),link=False)as(src,dst):dst.objects=list(names)
for name,src in zip(names,dst.objects):
 target=bpy.data.objects[name];assert L.tri(target)==0;target.data=src.data.copy();target.matrix_world=src.matrix_world.copy();target.data.materials.clear();isglass=any(k in name for k in['vision glass','vision prism']);target.data.materials.append(optic if isglass else dark if any(k in name for k in['cover','outlet'])else paint);target.hide_render=False;target.hide_set(False);target['R29_EXPORT']=True;target['preservation_required']=True;target['double_sided_required']=True
 if isglass:
  center=sum((target.matrix_world@v.co for v in target.data.vertices),Vector())/len(target.data.vertices);n=Vector((0,1,0))if'Driver'in name else Vector((center.x-.58,center.y-.28,0)).normalized()
  for face in target.data.polygons:
   if(target.matrix_world.to_3x3()@face.normal).dot(n)<0:face.flip()
  target.data.update();local=target.matrix_world.to_3x3().inverted()@n;target.data.normals_split_custom_set([local]*len(target.data.loops))
 # Existing paired high-detail sources had been made before the deletion. Use
 # a clean oriented source for each restored surface instead of transferring
 # former atlas islands blindly onto the new atlas.
 high=L.copyhigh(target);P[name]=[high.name];restored.append({'name':name,'restored_triangles':L.tri(target),'representation':'restored runtime surface; explicit two-sided sheet where needed','evidence':'independent matched views and source-stage recovery'})
 bpy.data.objects.remove(src,do_unlink=True)
# Reference PP033 and AFV_m1134winch show a vertical tapered casing, not an X-axis disk.
w=bpy.data.objects['Winch drum exterior silhouette'];new=L.lathe('temporary winch casing',(-1.29,.655,0),(0,0,1),[(1.855,.17,12),(2.131,.15,12)],paint,False);vs=[v.co.copy()for v in new.data.vertices];fs=[p.vertices[:]for p in new.data.polygons]+[tuple(reversed(range(12)))];me=bpy.data.meshes.new('R29 vertical tapered winch casing');me.from_pydata([w.matrix_world.inverted()@p for p in vs],[],fs);me.materials.append(paint);me.update();w.data=me;bpy.data.objects.remove(new,do_unlink=True);h=L.copyhigh(w);P[w.name]=[h.name]
# The old flange at z2.795 was wholly inside the saddle. Place the photographed
# external junction below its underside, connected to shaft and saddle.
o=bpy.data.objects['R27 upper column annular flange'];new=L.lathe('temporary annular junction',(0,-1.25,0),(0,0,1),[(2.717,.2296,12),(2.717,.265,12),(2.739,.265,12)],paint,False);new.data.transform(o.matrix_world.inverted());o.data=new.data;bpy.data.objects.remove(new,do_unlink=True);h=L.copyhigh(o);P[o.name]=[h.name];o['R29_evidence']='PP038/039 mast/saddle junction; exact collar dimensions photo-estimated'
# Rebuild the two lost frame rings with consistent front-facing order and
# the original opening/band dimensions. Opaque prism planes close the pockets.
for index in[4,5]:
 ob=bpy.data.objects[f'Fixed vision housing {index}'];ps=[ob.matrix_world@v.co for v in ob.data.vertices];center=sum(ps,Vector())/len(ps);n=Vector((center.x-.58,center.y-.28,0)).normalized();t=Vector((-n.y,n.x,0));coords=[((p-center).dot(t),p.z)for p in ps];u0=min(x for x,z in coords);u1=max(x for x,z in coords);z0=min(z for x,z in coords);z1=max(z for x,z in coords);front=max((p-center).dot(n)for p in ps);back=min((p-center).dot(n)for p in ps);vs=[]
 for d,shrink in[(front,0),(front,.036),(back,.036)]:
  for u,z in[(u0+shrink,z0+shrink),(u1-shrink,z0+shrink),(u1-shrink,z1-shrink),(u0+shrink,z1-shrink)]:vs.append(center+n*d+t*u+Vector((0,0,z-center.z)))
 fs=[(j,(j+1)%4,4+(j+1)%4,4+j)for j in range(4)]+[(4+j,4+(j+1)%4,8+(j+1)%4,8+j)for j in range(4)];me=bpy.data.meshes.new('R29 preserved vision surround');me.from_pydata([ob.matrix_world.inverted()@p for p in vs],[],fs);me.materials.append(paint);me.update()
 # Ensure front annulus faces point to the external radial hemisphere.
 if(me.polygons[0].normal.dot(ob.matrix_world.to_3x3().inverted()@n))<0:
  for f in me.polygons:f.flip()
 ob.data=me;h=L.copyhigh(ob);P[ob.name]=[h.name]
# Sources for existing outward prisms are checked explicitly, never the repaired mirrors.
for ob in L.runtime():
 if ob.name.startswith('Recessed external vision prism'):
  center=sum((ob.matrix_world@v.co for v in ob.data.vertices),Vector())/len(ob.data.vertices);n=Vector((center.x-.58,center.y-.28,0)).normalized()
  for f in ob.data.polygons:
   if(ob.matrix_world.to_3x3()@f.normal).dot(n)<0:f.flip()
  ob.data.update();ob.data.normals_split_custom_set([ob.matrix_world.to_3x3().inverted()@n]*len(ob.data.loops));ob.data.materials.clear();ob.data.materials.append(optic);h=L.copyhigh(ob);P[ob.name]=[h.name]
for ob in L.runtime():ob['R29_EXPORT']=True
for ob in bpy.context.scene.objects:
 if ob.type=='MESH':ob.hide_render=bool(ob.get('high_detail_source'))or ob.get('LOD',0)!=0;ob.hide_set(ob.hide_render)
registry={n:{'required':True,'minimum_triangles':1 if n=='ETS elevation bearing'else 2,'actual_triangles':L.tri(bpy.data.objects[n]),'world_surface_area':sum(p.area for p in bpy.data.objects[n].data.polygons),'decision':'restore visible or underside sheet; do not infer invisibility from outward-only rays'}for n in names}
(O/'PRESERVATION_REGISTRY.json').write_text(json.dumps(registry,indent=2));(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));(O/'CUMULATIVE_GEOMETRY_LEDGER.json').write_text(json.dumps([{'stage':'P0 restoration','changes':restored,'casing':'reconstructed vertical tapered drum from PP033/AFV reference','flange':'old hidden ring replaced by seated external annular junction','triangles':sum(L.tri(o)for o in L.runtime())}],indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_P0_RESTORED.blend'));print('P0_RESTORED_COUNTS',sum(L.tri(o)for o in L.runtime()),[(n,L.tri(bpy.data.objects[n]))for n in names],flush=True)
for tag,file in[('R28',base),('R29_P0',O/'Work/R29_P0_RESTORED.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(file));L.studio();L.s.cycles.samples=12;L.s.render.resolution_x=1400;L.s.render.resolution_y=1000
 for ob in bpy.context.scene.objects:
  if ob.type=='MESH':ob.hide_render=bool(ob.get('high_detail_source'))or ob.get('LOD',0)!=0
 for name,t,off,z in[('Winch',(-1.35,.66,1.97),(-7,.7,1.3),1.25),('Cupola',(.58,.28,2.32),(-5,-4,2),1.6),('Mast',(0,-1.25,2.68),(4,3,1),1.3)]:L.render(tag+'_'+name,t,off,z)

