import bpy,json,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
R=L.R;O=L.O;A=R/'M1134_R27_Photo_Correction'
for label,path in [('R27',A/'M1134_R27_EDITABLE.blend'),('R28_P0',O/'Work/R28_START.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(path))
 if label=='R28_P0':
  mirrors=[bpy.data.objects[n]for n in ['Mirror housing','Mirror housing.001']];pairs=json.loads((O/'Work/SOURCE_PAIRS.json').read_text())['sources'];sources={o.name:[bpy.data.objects[n]for n in pairs[o.name]]for o in mirrors};old=next(n.image for n in mirrors[0].data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE'and n.image and'_Normal'in n.image.name);ims=L.baked_pair('P0_Mirrors',mirrors,sources,2048,True,old,False)
  m=mirrors[0].data.materials[0].copy();m.name='R28 P0 fittings normal correction'
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image and'_Normal'in n.image.name:n.image=ims['Normal']
  for o in mirrors:o.data.materials.clear();o.data.materials.append(m)
  plate=[o for o in L.runtime()if o.name.startswith(('Upper shoulder armor','Wheel opening folded lip'))];paint=L.mat('R28 clean plate source',(.37,.285,.155));sources={}
  for o in plate:
   h=L.copyhigh(o);h.data.materials.clear();h.data.materials.append(paint);sources[o.name]=[h]
  old=next(n.image for n in plate[0].data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE'and n.image and'_Normal'in n.image.name);patch=L.baked_pair('P0_PlateEdges',plate,sources,4096,True,old,False);m=plate[0].data.materials[0].copy();m.name='R28 P0 clean plate normals'
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image and'_Normal'in n.image.name:n.image=patch['Normal']
  for o in plate:o.data.materials.clear();o.data.materials.append(m)
  samples={}
  for o in mirrors:
   uv=o.data.uv_layers.active.data;im=ims['Normal'];w,h=im.size;pix=im.pixels[:];samples[o.name]=[]
   for index in[10,13]:
    p=o.data.polygons[index];co=sum((uv[i].uv for i in p.loop_indices),uv[0].uv*0)/len(p.loop_indices);x=int(co.x*w)%w;y=int(co.y*h)%h;rgb=pix[(y*w+x)*4:(y*w+x)*4+3];samples[o.name].append(list(rgb));assert rgb[2]>.95,rgb
  (O/'P0_SAMPLED_NORMAL_PROOF.json').write_text(json.dumps(samples,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_P0_VERIFIED.blend'))
 L.studio();L.s.cycles.samples=12;L.s.render.resolution_x=1400;L.s.render.resolution_y=1100
 for name,t,off,scale in [('MirrorLeft',(-1.54,1.52,2.18),(0,-6,.3),.65),('MirrorRight',(1.54,1.52,2.18),(0,-6,.3),.65),('HeadlampEdge',(-1.1,2.7,1.8),(-3,7,2),1.4)]:L.render(label+'_'+name,t,off,scale)
print('P0_CONTROLLED_PROOF_COMPLETE',flush=True)
