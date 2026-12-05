import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));s=bpy.context.scene
for o in s.objects:
 if o.type=='MESH':o.hide_render=o.get('group')!='Launcher'or bool(o.get('high_detail_source'))
target=Vector((0,-1.15,3.05));rot=(-Vector((5,8,4))).to_track_quat('-Z','Y').to_matrix();pos=target+Vector((5,8,4));direction=rot@Vector((0,0,-1));deps=bpy.context.evaluated_depsgraph_get()
for x,y in [(650,594),(650,580),(840,590),(823,590)]:
 origin=pos+rot@Vector(((x/1200-.5)*2.4,(.5-y/900)*1.8,0));hit,p,n,idx,obj,mat=s.ray_cast(deps,origin,direction);print('PIX',x,y,hit,obj.name if obj else None,idx,list(p))
for name in ['TOW tube mouth','Tube interior shaded cap']:
 o=bpy.data.objects[name];print(name,'center',list(sum((o.matrix_world@v.co for v in o.data.vertices),Vector())/len(o.data.vertices)),'normal',list(o.data.polygons[0].normal),'mat',[m.name for m in o.data.materials])
