import bpy,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));s=bpy.context.scene;base=L.runtime();a=bpy.data.objects['ETS pitched twin enclosure'];b=bpy.data.objects['ETS pitched twin enclosure_LOD1'];b.data=a.data.copy();parts=[o for o in s.objects if o.type=='MESH'and o.get('R28_EXPORT')and o.get('LOD')==1 and not o.get('high_detail_source')and len(o.data.polygons)];hs=[L.copyhigh(o)for o in base];sources={o.name:[]for o in parts};sources[parts[0].name]=hs;ims=L.baked_pair('LOD1',parts,sources,2048,cage=.035,explode=False);m=L.material_maps('LOD1',ims);m.name='M1134_R28_LOD1'
for o in parts:o.data.materials.clear();o.data.materials.append(m);o.hide_render=True;o.hide_set(True)
for o in hs:bpy.data.objects.remove(o,do_unlink=True)
for o in base:o.hide_render=False;o.hide_set(False)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R28_EDITABLE.blend'));print('LOD1_MAJOR_ENCLOSURE_PRESERVED',sum(L.tri(o)for o in parts),flush=True)
