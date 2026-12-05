import bpy,bmesh,math,json,ast
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));s=bpy.context.scene
rot=Matrix.Rotation(math.radians(10),4,'X');origin=Vector((.93,.39,2.58));inv=rot.inverted();new=[]
def material(name,c,rough,metal):
 m=bpy.data.materials.new(name);m.use_nodes=True;b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=rough;b.inputs['Metallic'].default_value=metal;return m
steel=material('R19 final phosphate exterior',(.09,.10,.09),.52,.55);polymer=material('R19 final stock polymer',(.025,.028,.024),.77,0)
def replace(name,vs,fs,mat,smooth=False):
 o=bpy.data.objects.get(name)
 if o is None:o=bpy.data.objects.new(name,bpy.data.meshes.new(name));s.collection.objects.link(o);o['group']='R19 M240B';new.append(name)
 me=bpy.data.meshes.new(name+' final exterior');me.from_pydata([tuple(rot@Vector(p)+origin)for p in vs],[],fs);me.update();me.materials.append(mat);uv=me.uv_layers.new(name='UV0_CS2')
 for l in uv.data:l.uv=(.25,.25)
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 for p in me.polygons:p.use_smooth=smooth
 o.data=me;o.location=(0,0,0);return o
def tube(name,points,r,n):
 points=[Vector(p)for p in points];vs=[]
 for j,p in enumerate(points):
  axis=(points[min(j+1,len(points)-1)]-points[max(j-1,0)]).normalized();u=Vector((0,0,1)).cross(axis).normalized()
  if u.length<.01:u=Vector((1,0,0))
  v=axis.cross(u).normalized();vs.extend(tuple(p+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v))for i in range(n))
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(len(points)-1)for i in range(n)];return replace(name,vs,fs,steel,True)
tube('M240B barrel',[(0,.49,.022),(0,.765,.022)],.0105,5)
tube('M240B flash suppressor',[(0,.765,.022),(0,.80,.022)],.015,4)
tube('M240B lower gas cylinder',[(0,.20,-.028),(0,.59,-.028)],.010,3)
tube('M240B carrying handle',[(-.028,.20,.065),(-.045,.245,.111),(-.045,.33,.111)],.009,3)
profile=[(-.16,.018),(-.34,-.025),(-.432,-.012),(-.432,-.132),(-.34,-.076),(-.16,-.018)];vs=[(x,y,z)for x in [-.0245,.0245]for y,z in profile];n=len(profile);fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)];replace('M240B shaped fixed stock',vs,fs,polymer)
replace('M240B front sight tower',[(0,.686,.028),(0,.702,.028),(0,.700,.075),(0,.691,.075),(-.006,.695,.028),(.006,.695,.028),(.006,.695,.075),(-.006,.695,.075)],[(0,1,2,3),(4,5,6,7)],steel)
# A separate, tapered feed-cover form and a curved exterior trigger guard are visible in photo 009.
replace('M240B distinct top feed cover',[(-.032,-.135,.061),(.032,-.135,.061),(.032,.16,.061),(-.032,.16,.061),(-.029,-.135,.079),(.029,-.135,.079),(.026,.16,.073),(-.026,.16,.073)],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],steel)
tube('M240B exterior trigger guard',[(0,.006,-.030),(0,.020,-.077),(0,.078,-.074),(0,.094,-.030)],.0035,3)
# Lift the phosphate response while preserving locally baked cover boundaries and normal relief.
mat=bpy.data.materials['M1134_R19_Details'];images={n.label:n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'and n.label};size=images['BaseColor'].size[0];im=images['BaseColor'];arr=np.array(im.pixels[:],np.float32).reshape(size,size,4)
t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'raster_helper','exec'))
for name in ['M240B receiver stepped exterior','M240B rounded heat shield']:
 o=bpy.data.objects[name]
 def brighten(y,x,p):arr[y,x,:3]=np.clip(arr[y,x,:3]*1.23,0,1)
 footprint(o,brighten)
im.pixels.foreach_set(arr.ravel());im.update();im.filepath_raw=str(O/'PBR_Source/M1134_R19_Details_BaseColor.png');im.file_format='PNG';im.save();encoded=Path(im.filepath_raw).read_bytes();im.pack(data=encoded,data_len=len(encoded))
audit=json.loads((O/'BUILD_AUDIT.json').read_text());audit['new_low_objects']+=new;(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2))
total=0
for o in s.objects:
 if o.type=='MESH'and not o.get('high_detail_source'):o.data.calc_loop_triangles();total+=len(o.data.loop_triangles)
assert total<5000,total
(O/'GUN_FINAL_FORMS.json').write_text(json.dumps({'triangles':total,'new_visible_forms':new,'reference':'Primeportal M1134_009','reallocation':'30 triangles recovered from gun stock, narrow rods and sight; 28 used for top cover and guard','mechanisms':'Exterior visual forms only'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));print('Final gun forms total',total,flush=True)
