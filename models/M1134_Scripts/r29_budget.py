import bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_P0_RESTORED.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R29 maintained painted metal'];ledger=json.loads((O/'CUMULATIVE_GEOMETRY_LEDGER.json').read_text());changes=[]
# A single rectangle with the same circular hole loops needs fewer triangles
# than separately tessellating 34 adjoining cells. No aperture is simplified.
for ob in L.runtime():
 if 'continuous perforated web'not in ob.name:continue
 sign=-1 if'rack -1'in ob.name else 1;row=0 if'row 0'in ob.name else 1;count=14 if row==0 else 20;rad=.061 if row==0 else.042;zc=1.99 if row==0 else 1.70;z0,z1=zc-.075,zc+.075;bm=bmesh.new();loops=[]
 for points in [[(sign*1.535,y,z)for y,z in[(-3.12,z0),(-.78,z0),(-.78,z1),(-3.12,z1)]]]+[[(sign*1.535,-3.12+(j+.5)*2.34/count+rad*math.cos(k*math.tau/8),zc+rad*math.sin(k*math.tau/8))for k in range(8)]for j in range(count)]:
  ring=[bm.verts.new(p)for p in points];loops.append(ring)
 edges=[bm.edges.new((ring[i],ring[(i+1)%len(ring)]))for ring in loops for i in range(len(ring))];bmesh.ops.triangle_fill(bm,edges=edges,normal=Vector((sign,0,0)),use_beauty=True);me=bpy.data.meshes.new('R29 exact-shape welded perforation strip');bm.to_mesh(me);bm.free();me.update()
 for f in me.polygons:
  if f.normal.x*sign<0:f.flip()
 before=L.tri(ob);area=sum(p.area for p in ob.data.polygons);newarea=sum(p.area for p in me.polygons);assert abs(area-newarea)<.00001,(ob.name,area,newarea);me.materials.append(paint);ob.data=me;ob['double_sided_required']=True;ob['preservation_required']=True;changes.append({'name':ob.name,'before':before,'after':L.tri(ob),'reason':'remove redundant collinear outer-cell boundaries, same8-sector hole coordinates and counts','surface_area_before':area,'surface_area_after':newarea});h=L.copyhigh(ob);P[ob.name]=[h.name]
# Tiny mounting feet remain circular and seated. Twelve contour points have a
# maximum submillimeter radial deviation from the old16-sided mounting foot.
for ob in L.runtime():
 if not ob.name.startswith('R27 rack foot washer'):continue
 ps=[ob.matrix_world@v.co for v in ob.data.vertices];c=sum(ps,Vector())/len(ps);axis=Vector((-1,0,0))if c.x<0 else Vector((1,0,0));before=L.tri(ob);new=L.lathe('temporary foot',c,axis,[(0,.058,12)],paint,True);new.data.transform(ob.matrix_world.inverted());ob.data=new.data;bpy.data.objects.remove(new,do_unlink=True);changes.append({'name':ob.name,'before':before,'after':L.tri(ob),'reason':'small circular foot16 to12 contour vertices; no component deletion','maximum_radial_change_m':.058*(math.cos(math.pi/16)-math.cos(math.pi/12))})
# Reinvest12 of the saved triangles in the restored drum's visible curvature.
w=bpy.data.objects['Winch drum exterior silhouette'];before=L.tri(w);new=L.lathe('temporary winch',(-1.29,.655,0),(0,0,1),[(1.855,.17,16),(2.131,.15,16)],paint,False);vs=[v.co.copy()for v in new.data.vertices];fs=[p.vertices[:]for p in new.data.polygons]+[tuple(reversed(range(16)))];me=bpy.data.meshes.new('R29 curved tapered winch casing');me.from_pydata([w.matrix_world.inverted()@p for p in vs],[],fs);me.materials.append(paint);me.update()
for f in me.polygons:f.use_smooth=len(f.vertices)==4
w.data=me;bpy.data.objects.remove(new,do_unlink=True);h=L.copyhigh(w);P[w.name]=[h.name];changes.append({'name':w.name,'before':before,'after':L.tri(w),'reason':'rounder restored casing profile16 sectors'})
# Freeze targets; preserve explicit registry across every budget stage.
for ob in L.runtime():
 L.select([ob]);mod=ob.modifiers.new('R29 frozen triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
registry=json.loads((O/'PRESERVATION_REGISTRY.json').read_text())
for name,req in registry.items():assert L.tri(bpy.data.objects[name])>=req['minimum_triangles'],name
n=sum(L.tri(o)for o in L.runtime());assert n<=7000,n;ledger.append({'stage':'Exact-shape budget recovery','changes':changes,'triangles':n,'whole_components_deleted':[],'outward_ray_culling':'disabled; diagnostics only'});(O/'CUMULATIVE_GEOMETRY_LEDGER.json').write_text(json.dumps(ledger,indent=2));(O/'Work/SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_P0_BUDGETED.blend'));print('BUDGETED_P0',n,changes,flush=True)
