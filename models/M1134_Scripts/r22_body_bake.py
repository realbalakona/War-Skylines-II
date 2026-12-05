import bpy,ast,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];body=[o for o in parts if o.get('group')!='Wheels'and not o.get('R22_atlas')and any(m and m.name.startswith(('M1134_R20_Surface_01','M1134_R20_Surface_09'))for m in o.data.materials)];paint=bpy.data.materials['R22 tan paint'];temp=[]
t=ast.parse((R/'Scripts/r22_bake.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['hpmesh','hpbox','hptube','stud']],type_ignores=[]),'helpers','exec'))
vs=[];fs=[]
for o in body:
 off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
tree=BVHTree.FromPolygons(vs,fs)
def side(sign,y,z):
 hit=tree.ray_cast(Vector((sign*3,y,z)),Vector((-sign,0,0)))[0]
 return hit.x if hit else None
extras=[]
for sign,y,z,w,h in [(-1,-.10,1.39,.86,.27),(-1,-1.85,1.40,1.42,.25),(1,-2.05,1.40,1.50,.29),(1,-.72,1.42,.38,.20)]:
 outline=[(y+dy,z+dz)for dy,dz in [(-w/2+.025,-h/2),(w/2-.025,-h/2),(w/2,-h/2+.025),(w/2,h/2-.025),(w/2-.025,h/2),(-w/2+.025,h/2),(-w/2,h/2-.025),(-w/2,-h/2+.025)]];pts=[]
 if any(side(sign,yy,zz)is None for yy,zz in outline):continue
 for d in [0,.004]:pts.extend((side(sign,yy,zz)+sign*d,yy,zz)for yy,zz in outline)
 n=8;panel=hpmesh('HP reference side access/tool panel',pts,[tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)])
 for face in panel.data.polygons:face.use_smooth=False
 bevel=panel.modifiers.new('Pressed boundary relief','BEVEL');bevel.width=.0015;bevel.segments=2;bevel.harden_normals=True;extras.append(panel)
 for dy,dz in [(-w*.40,-h*.29),(w*.40,-h*.29),(-w*.40,h*.29),(w*.40,h*.29)]:
  yy=y+dy;zz=z+dz;extras.append(stud('HP side cover photographed corner fastening',(side(sign,yy,zz)+sign*.004,yy,zz),(sign,0,0),.008,.003))
 yy=y+w*.28;zz=z+.035;x=side(sign,yy,zz);extras.append(hpbox('HP side access latch',(x+sign*.005,yy,zz),(.008,.07,.022)))
# Front washers from the visible attachment groups; not a full-vehicle regular dot pattern.
for x,y in [(-1.03,2.98),(1.03,2.98),(-.41,2.98),(.41,2.98),(-1.00,2.27),(1.00,2.27),(-.27,2.15),(.28,2.15)]:
 hit=tree.ray_cast(Vector((x,y,5)),Vector((0,0,-1)))[0]
 if hit:extras.append(stud('HP front plate attachment washer',hit+Vector((0,0,.0004)),(0,0,1),.012,.004))
for x,y in [(-.40,-1.25),(.40,-1.25),(0,-.82),(0,-1.68)]:
 hit=tree.ray_cast(Vector((x,y,5)),Vector((0,0,-1)))[0]
 if hit:extras.append(stud('HP visible ETS foot fastener',hit+Vector((0,0,.0003)),(0,0,1),.012,.004))
# The base uses the same neutral flat material so the delta does not double the existing normal map.
flat=bpy.data.materials.new('R22 flat delta source');flat.use_nodes=True;high=[];lows=[]
for o in s.objects:
 if o.type=='MESH':o.hide_render=True
for part in body:
 hi=part.copy();hi.data=part.data.copy();s.collection.objects.link(hi);hi.data.materials.clear();hi.data.materials.append(flat);hi.hide_set(False);hi.hide_render=False;high.append(hi);temp.append(hi)
 lo=part.copy();lo.data=part.data.copy();s.collection.objects.link(lo);lo.hide_set(False);lo.hide_render=False;lows.append(lo)
for ob in extras:ob.hide_render=False;ob.hide_set(False);high.append(ob);temp.append(ob)
bpy.ops.object.select_all(action='DESELECT')
for ob in lows:ob.select_set(True)
bpy.context.view_layer.objects.active=lows[0];bpy.ops.object.join();target=bpy.context.object;temp.append(target);target.data.materials.clear();tm=bpy.data.materials.new('R22 body delta target');tm.use_nodes=True;target.data.materials.append(tm)
w,h=2048,4096;im=bpy.data.images.new('R22_BODY_DELTA',width=w,height=h,alpha=True);im.colorspace_settings.name='Non-Color';a=np.ones((h,w,4),np.float32);a[:,:,:3]=(.5,.5,1);im.pixels.foreach_set(a.ravel());node=tm.node_tree.nodes.new('ShaderNodeTexImage');node.image=im;tm.node_tree.nodes.active=node
s.render.engine='CYCLES';s.cycles.samples=12;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.cage_extrusion=.017;s.render.bake.max_ray_distance=.045;bpy.ops.object.select_all(action='DESELECT')
for ob in high:ob.select_set(True)
target.select_set(True);bpy.context.view_layer.objects.active=target;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');im.filepath_raw=str(O/'Work/BODY_DETAIL_DELTA.png');im.file_format='PNG';im.save()
mapping={}
for ob in body:
 for material in ob.data.materials:
  if not material or material.name in mapping:continue
  bs=material.node_tree.nodes.get('Principled BSDF');nm=bs.inputs['Normal'].links[0].from_node
  if nm.type=='NORMAL_MAP':source=nm.inputs['Color'].links[0].from_node.image;mapping[material.name]={'source_normal':Path(bpy.path.abspath(source.filepath)).name,'new_normal':'M1134_R22_Body_'+material.name.split('_')[-1]+'_Normal.png'}
(O/'BODY_BAKE_MAPPING.json').write_text(json.dumps({'materials':mapping,'target_parts':[o.name for o in body],'high_detail_additions':len(extras),'method':'local modeled relief delta, composed with original tangent normals; wheels excluded'},indent=2));print('Body relief delta baked',len(body),len(extras),flush=True)
