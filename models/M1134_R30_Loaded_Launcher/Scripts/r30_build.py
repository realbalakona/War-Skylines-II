"""Reference-based loaded-round exterior variant. Never edits the R29 source."""
import bpy,sys,math,json,hashlib,shutil,re
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;OLD=R/'M1134_R29_Accuracy_Restoration';O=R/'M1134_R30_Loaded_Launcher'
L.O=O;L.out=O/'Renders'
for d in ['PBR_Source','CS2_Import','Work','Renders','Verification','Scripts']:(O/d).mkdir(exist_ok=True)
src=OLD/'M1134_R29_EDITABLE.blend';sha=hashlib.sha256(src.read_bytes()).hexdigest()
assert sha=='3f3e89841331c02af0d7a4c855a4952d3b7966db54aa1ab4ad56bceaa842b4c6'
(O/'SOURCE_PRESERVATION.json').write_text(json.dumps({'path':str(src),'sha256_before':sha},indent=2))
for folder in ['PBR_Source','CS2_Import']:
 for f in (OLD/folder).glob('*.png'):shutil.copy2(f,O/folder/f.name.replace('R29','R30'))
bpy.ops.wm.open_mainfile(filepath=str(src));baseline={}
for o in L.runtime():
 baseline[o.name]={'triangles':L.tri(o),'geometry_hash':hashlib.sha256(repr(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],list(o.matrix_world))).encode()).hexdigest()}
(O/'Work/BASELINE_COMPONENTS.json').write_text(json.dumps(baseline,indent=2))
L.studio();L.s.cycles.samples=24;L.s.render.resolution_x=1800;L.s.render.resolution_y=1100
views=[('Front',(-.17,-.36,3.02),(-3,8,1.4),1.7),('Rear',(-.17,-2.2,3.02),(2,-7,1.4),1.7)]
for name,t,off,z in views:L.render('Before_'+name,t,off,z)
# Every old part remains nonempty in an explicitly excluded empty-launcher collection.
superseded=['TOW tube mouth','TOW tube mouth.001','TOW dark inner sleeve','TOW dark inner sleeve.001','Rear tube collar','Rear tube collar.001']
coll=bpy.data.collections.new('REFERENCE ONLY - R29 empty launcher');bpy.context.scene.collection.children.link(coll)
removed=[]
for name in superseded:
 o=bpy.data.objects[name];removed.append({'name':name,'triangles':L.tri(o),'replacement':'two sealed loaded-round external end assemblies','mesh_retained':True})
 for c in list(o.users_collection):c.objects.unlink(o)
 coll.objects.link(o);o['LOD']=-1;o['R29_EXPORT']=False;o['R30_EXPORT']=False;o['R30_superseded']=True;o.hide_render=True;o.hide_set(True)
assert sum(r['triangles']for r in removed)==144
green=L.mat('R30 olive launch-container finish',(.075,.085,.047),.64)
seal=L.mat('R30 sealed diaphragm',(.043,.049,.034),.73)
lip=L.mat('R30 molded end-ring finish',(.035,.047,.031),.49)
clip=L.mat('R30 small retaining tabs',(.17,.185,.145),.48,.35)
ends=[];sources={};samples={}
for i,x in enumerate([.06,-.40]):
 root=bpy.data.objects.new(f'TOW_LoadedRound_{i+1:02}',None);bpy.context.scene.collection.objects.link(root);root.location=(x,-1.275,3.015);root['role']='encased TOW round visual; no firing logic';root['state']='loaded, sealed';bpy.context.view_layer.update()
 for side,y,axis,counts in [('Front',-.329,(0,1,0),(16,16)),('Rear',-2.1805,(0,-1,0),(10,9))]:
  n0,n1=counts;outer=.155 if side=='Front'else .17;inner=.129
  o=L.lathe(f'TOW loaded round {i+1} {side.lower()} exterior',(x,y,3.015),axis,[(0,outer,n0),(-.020,inner,n1)],green,True)
  # Keep a hard boundary between the shallow end ring and its sealed face.
  for f in o.data.polygons:f.use_smooth=False
  uv=o.data.uv_layers.new(name='UV0_CS2')
  for f in o.data.polygons:
   for li in f.loop_indices:
    p=o.data.vertices[o.data.loops[li].vertex_index].co
    uv.data[li].uv=(.5+(p.x-x)/(.38),.5+(p.z-3.015)/(.38))
  o.parent=root;o.matrix_parent_inverse=root.matrix_world.inverted();o['group']='R30 loaded rounds';o['R30_EXPORT']=True;o['loaded_round']=i+1;o['end']=side
  ends.append(o)
  if i:continue
  # Locally modeled high detail: two lip courses, recessed diaphragm, narrow seal,
  # and small retaining tabs observed in the Army encased-round photographs.
  hp=[]
  profile=[(-.035,.146,96),(-.005,.153,96),(0,.155,96),(.003,.152,96),(.002,.143,96),(-.007,.140,96),(-.010,.134,96),(-.019,.130,96),(-.020,.123,96),(-.021,.030,64)]
  if side=='Rear':profile=[(d,r if r<=.129 else .129+(r-.129)*(.17-.129)/(.155-.129),n)for d,r,n in profile]
  h=L.lathe('HP R30 '+side+' seal and rolled rim',(x,y,3.015),axis,profile,green,True,True)
  h.data.materials.append(lip);h.data.materials.append(seal)
  for f in h.data.polygons:
   z=sum((h.data.vertices[j].co-Vector((x,y,3.015))).dot(Vector(axis))for j in f.vertices)/len(f.vertices)
   r=sum(math.hypot(h.data.vertices[j].co.x-x,h.data.vertices[j].co.z-3.015)for j in f.vertices)/len(f.vertices)
   f.material_index=2 if r<.129 else 1 if r>.14 else 0;f.use_smooth=True
  hp.append(h)
  for j in range(8):
   a=(j+.5)*math.tau/8;u=Vector((math.cos(a),0,math.sin(a)));v=Vector((-math.sin(a),0,math.cos(a)));c=Vector((x,y,3.015))+u*(outer-.010)+Vector(axis)*.003
   vs=[c+u*r+v*t+Vector(axis)*z for z,r,t in [(0,-.008,-.0014),(0,.008,-.0014),(0,.008,.0014),(0,-.008,.0014),(.0018,-.008,-.0014),(.0018,.008,-.0014),(.0018,.008,.0014),(.0018,-.008,.0014)]]
   hp.append(L.mesh(f'HP R30 {side} retaining tab {j}',vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],clip,hp=True))
  sources[o.name]=hp;samples[side]=o
assert sum(L.tri(o)for o in ends)==144
for side,o in samples.items():
 L.baked_pair('Loaded'+side,[o],sources,512,unwrap=False,cage=.045,explode=False)
# Persist the original runtime materials until the small baked tiles are merged into
# unused atlas space. No existing UVs, wheel geometry or image pixels are rebaked.
for o in L.runtime():
 o.hide_render=False;o.hide_set(False);o['R30_EXPORT']=True
for o in bpy.context.scene.objects:
 if o.type=='MESH'and o.get('LOD')in[1,2]and not o.get('high_detail_source'):o['R30_EXPORT']=True;o.hide_render=True;o.hide_set(True)
ledger={'removed_from_loaded_runtime':removed,'added':[{'name':o.name,'triangles':L.tri(o)}for o in ends],'unchanged_runtime_triangles':sum(L.tri(o)for o in L.runtime()),'whole_meshes_emptied':[],'rule':'only empty bore/rim surfaces replaced by explicit loaded equivalents; no visibility culling'}
assert ledger['unchanged_runtime_triangles']==6998
(O/'COMPONENT_REPLACEMENT_LEDGER.json').write_text(json.dumps(ledger,indent=2))
for f in [src]:assert hashlib.sha256(f.read_bytes()).hexdigest()==sha
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R30_BAKED_ENDS.blend'))
print('R30_BAKED_ENDS',ledger,flush=True)
