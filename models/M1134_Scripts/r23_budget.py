import bpy,bmesh,ast,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
audit=json.loads((O/'BUILD_AUDIT.json').read_text());protected=audit['protected_signatures'];changes={}
for o in parts:
 if o.name in protected:continue
 bm=bmesh.new();bm.from_mesh(o.data);seen=set();bad=[]
 for f in bm.faces:
  key=tuple(sorted(tuple(round(v.co[i],7)for i in range(3))for v in f.verts))
  if key in seen:bad.append(f)
  seen.add(key)
 if bad:
  changes[o.name]={'duplicate_triangles':sum(len(f.verts)-2 for f in bad)};bmesh.ops.delete(bm,geom=bad,context='FACES')
 bm.to_mesh(o.data);bm.free()
vs=[];fs=[]
for o in parts:
 off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
tree=BVHTree.FromPolygons(vs,fs)
directions=[Vector((math.sqrt(1-(z:=1-2*(i+.5)/160)**2)*math.cos(i*2.399963),math.sqrt(1-z*z)*math.sin(i*2.399963),z))for i in range(160)]+[Vector(x)for x in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]]
for o in parts:
 if o.name in protected or not o.get('R23_atlas')or any(k in o.name.lower()for k in ['vision','prism','shadow','bearing','tube','bore']):continue
 hidden=[]
 for p in o.data.polygons:
  pts=[o.matrix_world@o.data.vertices[i].co for i in p.vertices];c=sum(pts,Vector())/len(pts);samples=[c]+[c*.05+v*.95 for v in pts];visible=False
  dirs=[(o.matrix_world.to_3x3()@p.normal).normalized()]+directions
  for pt in samples:
   if any(tree.ray_cast(pt+d*.00008,d,30)[0]is None for d in dirs):visible=True;break
  if not visible:hidden.append(p.index)
 if hidden:
  changes.setdefault(o.name,{})['hidden_triangles']=sum(len(o.data.polygons[i].vertices)-2 for i in hidden);bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i]for i in hidden],context='FACES');bm.to_mesh(o.data);bm.free()
t=ast.parse((R/'Scripts/r20_export.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='stats'],type_ignores=[]),'stats','exec'))
# Move the shallow 13 mm outer tube-rim bevel into the bake. Keep all 16
# circumferential segments, the circular bore and attachment to the enclosure.
for name in ['TOW tube mouth','TOW tube mouth.001']:
 o=bpy.data.objects[name];h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP R23 shallow rim '+name;h['high_detail_source']=True;h.hide_render=True;h.hide_set(True);audit['source_names'][name]=[h.name];audit['affected'].append(name);o['R23_atlas']=True
 ps=[o.matrix_world@v.co for v in o.data.vertices];n=16;me=bpy.data.meshes.new('Circular mouth with baked outer bevel');me.from_pydata(ps[:n]+ps[2*n:3*n],[],[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]);me.materials.append(o.data.materials[0]);o.matrix_world.identity();o.data=me
 changes[name]={'shallow_bevel_triangles_moved_to_bake':32}
after=stats(parts);assert after['triangles']<7000;audit['post_face_cleanup']=changes;audit['after']=after['triangles'];audit['stats']=after;(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2));print('R23 after duplicate/concealed face cleanup',after['triangles'],changes,flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'))
