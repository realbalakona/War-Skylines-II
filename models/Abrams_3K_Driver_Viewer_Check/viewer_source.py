from pathlib import Path
import bpy,json
D=Path(__file__).resolve().parent;P=D.parent
bpy.ops.wm.open_mainfile(filepath=str(P/'Abrams_R4_2_LOD1_Candidate/Models/M1A2Abrams/M1A2Abrams.blend'))
o=bpy.data.objects['Driver_periscope_frame'];points=[o.matrix_world@v.co for v in o.data.vertices];cx=sum(v.x for v in points)/len(points)
source=[];sides={}
for name in ['Driver_periscope_frame','Driver_periscope_glass']:
 ob=bpy.data.objects[name];m=ob.data;m.calc_loop_triangles();uv=m.uv_layers.active.data
 for t in m.loop_triangles:
  vs=[ob.matrix_world@m.vertices[k].co for k in t.vertices];u=[list(uv[i].uv) for i in t.loops]
  if t.normal.y>.9:source.append(([[-p.x+cx,p.z,p.y] for p in vs],u,name))
  if name.endswith('frame'):
   for k,n in [('top',(0,0,1)),('left',(-1,0,0)),('right',(1,0,0))]:
    if t.normal.dot(__import__('mathutils').Vector(n))>.99:sides.setdefault(k,[]).append(u)
(D/'viewer_source.json').write_text(json.dumps({'sides':sides,'chart':[dict(host='front',source=source,lo=[-.09,1.605],hi=[.09,1.795])]}))

