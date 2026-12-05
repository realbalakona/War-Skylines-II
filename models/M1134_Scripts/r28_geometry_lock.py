import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_BUDGET_READY.blend'));pairs=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R28 maintained tan paint']
for o in list(L.runtime()):
 if not o.name.startswith('R27 rack foot washer'):continue
 ps=[o.matrix_world@v.co for v in o.data.vertices];c=sum(ps,Vector())/len(ps);axis=Vector((-1,0,0))if c.x<0 else Vector((1,0,0));new=L.lathe('R28 round washer',c,axis,[(0,.058,16)],paint,True);me=new.data;me.transform(o.matrix_world.inverted());o.data=me;bpy.data.objects.remove(new,do_unlink=True);hp=L.lathe('HP R28 round rack foot',c,axis,[(0,.058,64)],paint,True,True);bolt=L.lathe('HP R28 rack foot hex bolt',c+axis*.001,axis,[(0,.013,6),(.006,.013,6)],paint,True,True)
 for p in bolt.data.polygons:p.use_smooth=False
 pairs[o.name]=[hp.name,bolt.name]
clip=L.mesh('R28 tether seated end clip',[(-1.357,-2.66,1.263),(-1.357,-2.64,1.263),(-1.371,-2.64,1.273),(-1.371,-2.66,1.273)],[ (0,1,2,3)],paint,group='R28 tool board');clip['double_sided_required']=True;hp=L.copyhigh(clip);pairs[clip.name]=[hp.name]
# Every cohort must be triangulated before UVs/baking.
for o in L.runtime():
 L.select([o]);mod=o.modifiers.new('R28 locked triangles','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps(pairs,indent=2));n=sum(L.tri(o)for o in L.runtime());assert n<=7000,n;(O/'FINAL_GEOMETRY_COUNT.json').write_text(json.dumps({'triangles':n,'by_object':{o.name:L.tri(o)for o in L.runtime()}},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_READY_FOR_BAKE.blend'));print('GEOMETRY_LOCKED',n,flush=True)
