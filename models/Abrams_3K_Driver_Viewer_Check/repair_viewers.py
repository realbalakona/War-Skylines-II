from pathlib import Path
import bpy,json,csv
from mathutils import Vector
D=Path(__file__).resolve().parent;B=D.parent/'Abrams_3K_Roof_and_LOD';M=D/'Models/M1A2Abrams'
bpy.ops.wm.open_mainfile(filepath=str(B/'Models/M1A2Abrams/M1A2Abrams.blend'))
source=json.loads((D/'viewer_source.json').read_text());chart=json.loads((D/'charts.json').read_text())[0];x,y,w,h=chart['rect']
for ob in [o for o in bpy.context.scene.objects if o.get('assembly') and o.name.startswith('Driver_periscope_glass')]:
 old=ob.data;mat=old.materials[0];ps=[ob.matrix_world@v.co for v in old.vertices];cx=(min(p.x for p in ps)+max(p.x for p in ps))/2
 vs=[Vector((cx+sx,yy,z)) for sx,yy,z in [(-.09,2.849,1.605),(.09,2.849,1.605),(.09,2.849,1.795),(-.09,2.849,1.795),(-.09,2.70,1.605),(.09,2.70,1.605)]]
 faces=[(0,3,2,1),(4,5,2,3),(4,3,0),(5,1,2)]
 m=bpy.data.meshes.new(ob.name+'_supported');m.from_pydata([ob.matrix_world.inverted()@v for v in vs],[],faces);m.materials.append(mat);m.update();uv=m.uv_layers.new()
 for f in m.polygons:
  for j,li in enumerate(f.loop_indices):
   p=vs[m.loops[li].vertex_index]
   if f.index==0:uv.data[li].uv=((x+w*(cx-p.x+.09)/.18)/4096,1-(y+h*(1.795-p.z)/.19)/4096)
   else:
    u=source['sides'][['top','top','left','right'][f.index]][0];center=Vector(u[0])*.6+Vector(u[1])*.2+Vector(u[2])*.2
    # A small rectangle inside a painted reference face, with nonzero UV area.
    a,b=Vector(u[1])-Vector(u[0]),Vector(u[2])-Vector(u[0]);u2,v2=([(0,0),(1,0),(1,1),(0,1)] if f.index==1 else [(0,0),(1,0),(0,1)])[j];uv.data[li].uv=center+.12*(u2*a+v2*b)
 ob.data=m
for image in list(bpy.data.images):
 p=M/image.name
 if image.packed_file and p.is_file():
  new=bpy.data.images.load(str(p),check_existing=False);new.colorspace_settings.name=image.colorspace_settings.name;image.user_remap(new);bpy.data.images.remove(image);new.name=p.name;new.pack()
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(M/'M1A2Abrams.blend'),compress=True)
rows=list(csv.DictReader((B/'budget.csv').read_text().splitlines()))
for row in rows:
 if row['component'].startswith('Driver_periscope_glass'):row['LOD0']='6'
with (D/'budget.csv').open('w',newline='') as f:
 out=csv.DictWriter(f,rows[0].keys());out.writeheader();out.writerows(rows)

