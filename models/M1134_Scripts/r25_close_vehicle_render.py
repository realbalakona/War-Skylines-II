"""Close full-vehicle render of the actual R25 FBX reimport; no asset edits."""
import ast
from pathlib import Path
import bpy
from mathutils import Vector

R = Path(__file__).resolve().parents[1]
O = R / 'M1134_R25_Final'
out = O / 'Renders'
bpy.ops.wm.open_mainfile(filepath=str(O / 'Verification/LOD0_FBX_Reimport.blend'))
for filename, names in [('r8_render_verify.py', ['studio']), ('r22_finalize.py', ['lighting'])]:
    tree = ast.parse((R / 'Scripts' / filename).read_text())
    functions = [n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name in names]
    exec(compile(ast.Module(body=functions, type_ignores=[]), filename, 'exec'), globals())

studio()
s.render.resolution_x = 2400
s.render.resolution_y = 1800
s.cycles.samples = 64
s.cycles.adaptive_threshold = .025
s.render.image_settings.color_mode = 'RGB'
target = Vector((0, 0, 1.65))
cam.location = target + Vector((8, 11, 5.8))
cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
bpy.context.view_layer.update()
inverse = cam.matrix_world.inverted()
points = [inverse @ (o.matrix_world @ v.co) for o in s.objects
          if o.type == 'MESH' and not o.hide_render for v in o.data.vertices]
lo = Vector((min(v.x for v in points), min(v.y for v in points), 0))
hi = Vector((max(v.x for v in points), max(v.y for v in points), 0))
cam.location += cam.rotation_euler.to_matrix() @ ((lo + hi) * .5)
aspect = s.render.resolution_x / s.render.resolution_y
cam.data.ortho_scale = max(hi.x - lo.x, (hi.y - lo.y) * aspect) * 1.08
lighting(target)
s.render.filepath = str(out / 'M1134_R25_Close_Full.png')
bpy.ops.render.render(write_still=True)
print('CLOSE_RENDER_COMPLETE', s.render.filepath, flush=True)
