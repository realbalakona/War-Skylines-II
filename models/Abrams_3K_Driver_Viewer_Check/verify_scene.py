from pathlib import Path
import bpy,json,hashlib,struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=Path(__file__).resolve().parent;B=D.parent/'Abrams_R4_2_LOD1_Candidate';M=D/'Models/M1A2Abrams'
report={'evaluatedSource':{},'FBX':{}}
def digest(x):return hashlib.sha256(x).hexdigest()
def mats():
 return {i.name:{'file':i.filepath,'packed':bool(i.packed_file),'sha256':digest(i.packed_file.data) if i.packed_file else None,'colorSpace':i.colorspace_settings.name} for i in bpy.data.images if i.type=='IMAGE'}
def tris(o):
 ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();m.calc_loop_triangles();n=len(m.loop_triangles);ev.to_mesh_clear();return n
bpy.ops.wm.open_mainfile(filepath=str(M/'M1A2Abrams.blend'))
report['sourceImages']=mats();report['materials']={}
for m in bpy.data.materials:
 if not m.node_tree:continue
 report['materials'][m.name]=[(x.from_node.name,x.from_socket.name,x.to_node.name,x.to_socket.name) for x in m.node_tree.links]
for coll in bpy.data.collections:coll.hide_viewport=False
bpy.context.view_layer.update()
for var in ('APS','NoAPS'):
 counts=[]
 for lev in range(3):
  base='M1A2Abrams'+('_NoAPS' if var=='NoAPS' else '')+'_LOD2'
  obs=[o for o in bpy.context.scene.objects if o.type=='MESH' and (var=='APS' or not o.get('optional_aps')) and (o.get('assembly') and o.parent if lev==0 else o.get('source_role_object') if lev==1 else o.get('far_role') or o.name==base)]
  counts.append(sum(tris(o) for o in obs))
 report['evaluatedSource'][var]=counts
for var in ('APS','NoAPS'):
 for lev in range(3):
  p=D/'FBX'/var/f'M1A2Abrams_{var}_LOD{lev}.fbx'
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False)
  dg=bpy.context.evaluated_depsgraph_get();trees={};neg=0;total=0;world=set();dups=0;zeroUV=0
  for ob in bpy.context.scene.objects:
   if ob.type!='MESH':continue
   m=ob.data;m.calc_loop_triangles();verts=[ob.matrix_world@v.co for v in m.vertices];faces=[tuple(t.vertices) for t in m.loop_triangles];total+=len(faces)
   if ob.name.startswith(('CITV_lens_frame','CITV_glass')):trees[ob.name.split('__')[0]]=BVHTree.FromPolygons(verts,faces,all_triangles=True)
   for t in m.loop_triangles:
    corners=[verts[i] for i in t.vertices];key=tuple(sorted(tuple(round(a,6) for a in p) for p in corners));dups+=int(key in world);world.add(key)
    gn=t.normal;sh=sum((m.corner_normals[i].vector for i in t.loops),Vector());neg+=int(gn.dot(sh)<-1e-5)
    uv=[m.uv_layers.active.data[i].uv for i in t.loops];a,b=uv[1]-uv[0],uv[2]-uv[0];zeroUV+=int(abs(a.x*b.y-a.y*b.x)<1e-12)
  def hit(p,d):
   h=bpy.context.scene.ray_cast(dg,p,d);return h[4].name if h[0] else ''
  front=[hit(Vector((x,3,z)),Vector((0,-1,0))) for x in [-.875,-.83,-.78,-.73,-.685] for z in [2.59,2.63,2.67,2.71,2.74]]
  off=Vector((.6,2,.3));angle=[hit(Vector((x,1.0685,z))+off,-off.normalized()) for x in [-.83,-.78,-.73] for z in [2.63,2.67,2.71]]
  rpt=dict(triangles=total,frontalGlass=sum(n.startswith('CITV_glass') for n in front),obliqueGlass=sum(n.startswith('CITV_glass') for n in angle),surfaceIntersections=len(trees['CITV_glass'].overlap(trees['CITV_lens_frame'])),opposedNormals=neg,duplicateWorldTris=dups,zeroUVArea=zeroUV,images=mats())
  report['FBX'][p.stem]=rpt
  print(p.stem,{k:v for k,v in rpt.items() if k!='images'})
(D/'SCENE_VERIFICATION.json').write_text(json.dumps(report,indent=2))

