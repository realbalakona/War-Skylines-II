"""Semantic preservation checks, independent of the overall triangle counter."""
import bpy,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import r29_lib as L
O=L.O

def checkpoint(stage,render=False):
 reg=json.loads((O/'PRESERVATION_REGISTRY.json').read_text());rows={}
 for name,req in reg.items():
  ob=bpy.data.objects.get(name);assert ob is not None and ob.type=='MESH',name;n=L.tri(ob);area=sum(f.area for f in ob.data.polygons);assert n>=req['minimum_triangles']and area>=req['world_surface_area']*.6,(stage,name,n,area);rows[name]={'triangles':n,'surface_area':area,'nonempty_area_check':True}
 baseline=O/'ALL_RUNTIME_PRESERVATION.json'
 if baseline.exists():
  for name,old in json.loads(baseline.read_text()).items():
   ob=bpy.data.objects.get(name);assert ob is not None and L.tri(ob)>0,(stage,'emptied baseline component',name)
 # These are actual occupied exterior locations, not checks of object names.
 tests={}
 for name,direction in [('Winch drum exterior silhouette',Vector((-1,0,0))),('Recessed external vision prism 1',None),('Recessed external vision prism 4',None)]:
  ob=bpy.data.objects[name];ps=[ob.matrix_world@v.co for v in ob.data.vertices];center=sum(ps,Vector())/len(ps)
  if direction is None:direction=Vector((center.x-.58,center.y-.28,0)).normalized()
  if 'Winch'in name:center=Vector((-1.29,.655,1.97))
  bt=BVHTree.FromPolygons(ps,[p.vertices[:]for p in ob.data.polygons]);hit=bt.ray_cast(center+direction*.5,-direction,1)[0];assert hit is not None,(stage,'missing occupied surface',name);tests[name]=list(hit)
 record={'stage':stage,'LOD0_triangles':sum(L.tri(o)for o in L.runtime()),'required_assemblies':rows,'occupied_surface_rays':tests,'whole_components_deleted':[]}
 file=O/'PRESERVATION_CHECKPOINTS.json';history=json.loads(file.read_text())if file.exists()else[];history.append(record);file.write_text(json.dumps(history,indent=2))
 if render:
  for ob in bpy.context.scene.objects:
   if ob.type=='MESH':ob.hide_render=bool(ob.get('high_detail_source'))or ob.get('LOD',0)!=0
  L.studio();L.s.cycles.samples=8;L.s.render.resolution_x=1100;L.s.render.resolution_y=800
  for name,t,off,z in [('Winch',(-1.35,.66,1.97),(-7,.7,1.3),1.25),('Cupola',(.58,.28,2.32),(-5,-4,2),1.6),('Mast',(0,-1.25,2.72),(-4,-3,-1.0),1.25)]:L.render(stage+'_'+name,t,off,z)
 return record
