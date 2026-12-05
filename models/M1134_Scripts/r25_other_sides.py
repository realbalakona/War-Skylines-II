from pathlib import Path
exec((Path(__file__).parent/'r25_close_vehicle_render.py').read_text().split('target = Vector')[0])
s.cycles.samples = 40
for name,offset in [('Opposite',(-8,11,5.8)),('Rear',(8,-11,5.8)),('Left',(-12,0,1.8)),('Right',(12,0,1.8))]:
    target=Vector((0,0,1.65))
    cam.location=target+Vector(offset)
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    bpy.context.view_layer.update()
    inverse=cam.matrix_world.inverted()
    points=[inverse@(o.matrix_world@v.co)for o in s.objects if o.type=='MESH'and not o.hide_render for v in o.data.vertices]
    lo=Vector((min(v.x for v in points),min(v.y for v in points),0))
    hi=Vector((max(v.x for v in points),max(v.y for v in points),0))
    cam.location+=cam.rotation_euler.to_matrix()@((lo+hi)*.5)
    cam.data.ortho_scale=max(hi.x-lo.x,(hi.y-lo.y)*s.render.resolution_x/s.render.resolution_y)*1.08
    lighting(target)
    s.render.filepath=str(out/f'M1134_R25_Close_{name}.png')
    bpy.ops.render.render(write_still=True)
    print('RENDERED',name,flush=True)
