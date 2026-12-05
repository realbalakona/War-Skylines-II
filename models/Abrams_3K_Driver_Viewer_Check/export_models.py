from pathlib import Path
import bpy,json,sys,hashlib,struct,shutil
O=Path(__file__).resolve().parent
variant=sys.argv[-1];without=variant=='NoAPS'
# Project converter has a shared LOD assignment implementation; use the version bundled beside this script.
s=(O/'runtime_converter.py').read_text().split('args=sys.argv')[0]
s=s.replace("if o.type=='MESH' and o.parent and o.get('assembly')", "if o.type=='MESH' and o.parent and (not WITHOUT or not o.get('optional_aps')) and o.get('assembly')")
s=s.replace("bpy.data.objects[prefix+'_LOD'+str(lod)]","bpy.data.objects[prefix+('_NoAPS' if WITHOUT else '')+'_LOD'+str(lod)]")
s=s.replace("c=(lo+hi)/2","c=Vector(o['wheel_center']) if 'wheel_center' in o else (lo+hi)/2").replace("'radius':max(hi.y-lo.y,hi.z-lo.z)/2","'radius':float(o.get('wheel_radius',max(hi.y-lo.y,hi.z-lo.z)/2))")
ns={'__file__':__file__,'WITHOUT':without};exec(s,ns)
M=O/'Models';ns.update(MODELS=M,OUT=O/'Runtime'/variant)
report=ns['export']('M1A2Abrams')
dest=O/'FBX'/variant;dest.mkdir(exist_ok=True,parents=True)
obs=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.parent and o.get('assembly') and (not without or not o.get('optional_aps'))]
# FBX exchanges direct texture channels more reliably than Blender's packed-mask node graph.
# These links exist only in the export session. The editable file keeps its native mask graph.
channels={}
for channel in ('Metallic','Roughness'):
 img=bpy.data.images.load(str(M/'M1A2Abrams'/'PBR'/('M1A2Abrams_'+channel+'.png')),check_existing=False)
 img.colorspace_settings.name='Non-Color';img.pack();channels[channel]=img
for mat in bpy.data.materials:
 if not mat.node_tree or 'Abrams' not in mat.name:continue
 shader=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
 if shader:
  for channel,img in channels.items():
   tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=img;mat.node_tree.links.new(tex.outputs['Color'],shader.inputs[channel])
def selected_export(meshes,p):
 bpy.ops.object.select_all(action='DESELECT')
 for o in meshes:
  for c in o.users_collection:c.hide_viewport=False
  o.hide_viewport=False;o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.update()
 bpy.ops.export_scene.fbx(filepath=str(p),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,axis_forward='Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='COPY',embed_textures=True)
for lod in range(3):
 meshes=obs if lod==0 else [] if lod==1 else [bpy.data.objects['M1A2Abrams'+('_NoAPS' if without else '')+'_LOD'+str(lod)]]
 if lod==1:meshes=[o for o in bpy.data.objects if o.get("source_role_object") and (not without or not o.get("optional_aps"))]
 if lod==2:meshes.extend(o for o in bpy.data.objects if o.get("far_role"))
 selected_export(meshes,dest/('M1A2Abrams_'+variant+'_LOD'+str(lod)+'.fbx'))


