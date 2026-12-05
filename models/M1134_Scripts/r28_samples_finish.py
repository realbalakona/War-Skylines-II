import bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_READY_FOR_BAKE.blend'));pairs=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R28 maintained tan paint'];rubber=bpy.data.materials['R28 tire rubber']
# True perforated sheet, retaining the approved outer perimeter and existing backing side plate.
board=bpy.data.objects['R27 port pioneer tool carrier'];old=board.data;outer=[(v.co.y,v.co.z)for v in old.vertices[:8]];holes=[(-1.36,1.49,.46,.09),(-2.10,1.49,.52,.09),(-2.76,1.49,.25,.09),(-1.85,1.32,.52,.09),(-2.43,1.35,.27,.07),(-2.82,1.35,.22,.07)];bm=bmesh.new();rings=[]
for points in[outer]+[[(y-w/2,z-h/2),(y+w/2,z-h/2),(y+w/2,z+h/2),(y-w/2,z+h/2)]for y,z,w,h in holes]:
 ring=[bm.verts.new((-1.357,y,z))for y,z in points];rings.append(ring)
edges=[bm.edges.new((ring[i],ring[(i+1)%len(ring)]))for ring in rings for i in range(len(ring))];bmesh.ops.triangle_fill(bm,edges=edges,normal=Vector((-1,0,0)),use_beauty=True);front=bpy.data.meshes.new('R28 six true tool carrier openings');bm.to_mesh(front);bm.free();front.update()
for f in front.polygons:
 if f.normal.x>0:f.flip()
# Keep the physical outer return edges, but no front face covering the openings.
vs=[v.co.copy()for v in front.vertices];fs=[p.vertices[:]for p in front.polygons]
for f in old.polygons:
 if abs(f.normal.x)<.5:
  off=len(vs);vs.extend(old.vertices[i].co.copy()for i in f.vertices);fs.append(tuple(range(off,len(vs))))
me=bpy.data.meshes.new('R28 perforated pioneer carrier LOD0');me.from_pydata(vs,[],fs);me.materials.append(paint);me.update();board.data=me;board['double_sided_required']=True;hp=L.copyhigh(board);hp.data.materials.clear();hp.data.materials.append(paint);pairs[board.name]=[hp.name]
# Low openings expose the existing body backing. High backing is no longer painted into solid front faces.
# Increase source optical relief to reference-scaled molded flutes, keeping runtime normal strength1.
optic=bpy.data.materials['R28 fluted opaque optical assembly'];bs=optic.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.10;bs.inputs['Coat Weight'].default_value=.65
for n in optic.node_tree.nodes:
 if n.type=='BUMP':n.inputs['Distance'].default_value=.0007;n.inputs['Strength'].default_value=.8
# Remove fan normals in both amber fronts; use a smooth closed D-shaped high dome.
for ob in L.runtime():
 if 'D profile amber optic'not in ob.name:continue
 ps=[ob.matrix_world@v.co for v in ob.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;y=max(p.y for p in ps);bottom=min(p.z for p in ps);top=max(p.z for p in ps);r=(max(p.x for p in ps)-min(p.x for p in ps))/2;cz=top-r
 for v in ob.data.vertices:
  p=ob.matrix_world@v.co;p.y=y;v.co=ob.matrix_world.inverted()@p
 ob.data.update();ob.data.normals_split_custom_set([(0,1,0)]*len(ob.data.loops));vs=[]
 for fraction,d in[(1,0),(.7,.002),(.08,.003)]:
  for j in range(128):
   a=j*math.tau/128;vs.append((cx+r*fraction*math.cos(a),y+d,max(bottom,cz-r*fraction*math.sin(a))))
 fs=[(k*128+j,k*128+(j+1)%128,(k+1)*128+(j+1)%128,(k+1)*128+j)for k in range(2)for j in range(128)]+[tuple(range(256,384))];h=L.mesh('HP R28 smooth D amber dome',vs,fs,bpy.data.materials['R28 molded amber lens'],hp=True)
 for p in h.data.polygons:p.use_smooth=True
 pairs[ob.name]=[h.name]
# Align high rim structural transitions with the final low mesh before adding supported hardware.
lowprof=[(.178,.29,24),(.178,.275,24),(.15,.255,12),(.055,.145,8),(.125,.085,8)]
for side in['L','R']:
 name=f'Wheel_{side}1_Rim';low=bpy.data.objects[name];c=low.location.copy();axis=Vector((-1,0,0))if side=='L'else Vector((1,0,0));oldbase=next(bpy.data.objects[n]for n in pairs[name]if n.startswith('HP R28 round '));new=L.lathe('HP R28 matched rim profile',c,axis,[(d,r,128)for d,r,n in lowprof],paint,True,True);bt=BVHTree.FromPolygons([v.co for v in new.data.vertices],[p.vertices[:]for p in new.data.polygons]);kept=[]
 for n in pairs[name]:
  h=bpy.data.objects[n]
  if h==oldbase:continue
  ps=[h.matrix_world@v.co for v in h.data.vertices];center=sum(ps,Vector())/len(ps);hit=bt.ray_cast(center+axis*2,-axis,4)[0]
  if hit:
   base=min((p-c).dot(axis)for p in ps);wanted=(hit-c).dot(axis)+(.002 if'hex fastener'in n else .0002);h.location+=axis*(wanted-base)
  kept.append(n)
 pairs[name]=[new.name]+kept
# Geometry-derived smooth rim normals with explicit hard course transitions.
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 if o.name.startswith('HP R28 tread block'):o['R28_winding_fixed']=True
 if not(o.name.startswith('HP R28 matched rim profile')):continue
 c=Vector(((-1 if'Wheel_L'in pairs.get('unused','')else 1)*1.2,2.05,.55)) # replaced below by actual nearest axle/side
 ps=[v.co for v in o.data.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2;axis=Vector((-1,0,0))if cx<0 else Vector((1,0,0));c=Vector((axis.x*1.2,2.05,.55));normals=[]
 for f in o.data.polygons:
  course=min(i//128 for i in f.vertices)
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;rad=(p-c)-axis*(p-c).dot(axis);rad.normalize()
   if course==4:n=axis
   else:dd=lowprof[course+1][0]-lowprof[course][0];dr=lowprof[course+1][1]-lowprof[course][1];n=(axis*(-dr)+rad*dd).normalized()
   normals.append(n)
 o.data.normals_split_custom_set(normals)
for o in L.runtime():
 L.select([o]);mod=o.modifiers.new('R28 topology frozen','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps(pairs,indent=2));(O/'TOOL_BOARD_APERTURES.json').write_text(json.dumps({'holes':holes,'front_triangles':len(front.polygons),'total_board_triangles':L.tri(board),'backing':'existing Wheel clearance side plate, not fake painted holes'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_OPEN_BOARD.blend'));print('OPEN_BOARD_COUNT',sum(L.tri(o)for o in L.runtime()),flush=True)

