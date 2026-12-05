import bpy,math,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
def mat(name,c,rough,metal=0,trans=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Transmission Weight'].default_value=trans;p.inputs['IOR'].default_value=1.5;return m
reflector=mat('Local optical source aluminium',(.72,.74,.75),.10,1);lens=mat('Local optical source clear glass',(.97,.98,.98),.075,0,1);black=mat('Local optical source seal',(.012,.015,.013),.8)
def radial(name,material,depth,flutes=False):
 n=96;k=32;vs=[(0,depth,0)];fs=[]
 for j in range(1,k+1):
  r=.092*j/k
  for i in range(n):
   a=i*math.tau/n;x=r*math.cos(a);z=r*math.sin(a)
   y=depth*(1-(r/.092)**2)
   if flutes:y+=.000028*math.sin(x*1600)*(1-(r/.092)**8)
   vs.append((x,y,z))
 fs=[(0,1+(i+1)%n,1+i)for i in range(n)]
 for j in range(k-1):
  a=1+j*n;b=a+n;fs.extend([(a+i,a+(i+1)%n,b+(i+1)%n,b+i)for i in range(n)])
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.materials.append(material);o=bpy.data.objects.new(name,me);s.collection.objects.link(o)
 for p in me.polygons:p.use_smooth=True
 return o
# True transparent source lens over a shallow parabolic reflector, used only for the opaque texture fallback.
r=radial('Local optical source reflector',reflector,-.045)
g=radial('Local optical source glass',lens,.006,False);g.location.y=.008
n=lens.node_tree.nodes;l=lens.node_tree.links;geo=n.new('ShaderNodeNewGeometry');sep=n.new('ShaderNodeSeparateXYZ');mul=n.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=1600;wave=n.new('ShaderNodeMath');wave.operation='SINE';bump=n.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.000025;bump.inputs['Strength'].default_value=1;l.new(geo.outputs['Position'],sep.inputs[0]);l.new(sep.outputs['X'],mul.inputs[0]);l.new(mul.outputs[0],wave.inputs[0]);l.new(wave.outputs[0],bump.inputs['Height']);l.new(bump.outputs['Normal'],n['Principled BSDF'].inputs['Normal'])
bpy.ops.mesh.primitive_torus_add(major_segments=96,minor_segments=12,location=(0,.008,0),rotation=(math.pi/2,0,0),major_radius=.0915,minor_radius=.0015);bpy.context.object.data.materials.append(black)
s.render.engine='CYCLES';s.cycles.samples=96;s.cycles.max_bounces=12;s.cycles.transmission_bounces=8;s.cycles.use_denoising=True
s.world=bpy.data.worlds.new('Optical neutral studio');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.12,.14,.16,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.5
for name,pos,size,power in [('Broad sky',(-.12,.32,.22),.22,4),('Vertical fill',(.18,.27,.02),.16,2),('Low reflected strip',(0,.25,-.14),.18,1.8)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='RECTANGLE';d.size=size;d.size_y=.025 if 'strip'in name else size;o=bpy.data.objects.new(name,d);s.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
cd=bpy.data.cameras.new('Optical orthographic camera');cam=bpy.data.objects.new('Optical orthographic camera',cd);s.collection.objects.link(cam);cam.location=(0,.7,0);cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler();cd.type='ORTHO';cd.ortho_scale=.19;s.camera=cam
s.render.resolution_x=512;s.render.resolution_y=512;s.render.resolution_percentage=100;s.render.film_transparent=False;s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast';s.render.image_settings.file_format='PNG';s.render.filepath=str(O/'PBR_Source/Local_Optical_Reflector_Source.png')
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/Local_Optical_Source.blend'));bpy.ops.render.render(write_still=True)
