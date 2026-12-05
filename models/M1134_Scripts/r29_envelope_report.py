import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
L.funcs('r24_checks.py',['bounds']);O=L.O
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));parts=L.runtime()
groups={
 'bare_welded_hull':[o for o in parts if o.name=='Continuous angular welded hull'],
 'hull_and_primary_hatch_panels':[o for o in parts if o.get('group')in ['Hull','Driver']],
 'mirrors_and_brackets':[o for o in parts if o.name.startswith('Mirror')],
 'antennas':[o for o in parts if o.name.startswith('Antenna')],
 'raised_launcher_smoke_and_support':[o for o in parts if o.get('group')in ['Launcher','R27 launcher','R27 smoke']],
 'complete':[o for o in parts]}
axles=sorted(set(round(o.location.y,6)for o in parts if o.name.startswith('Wheel_')and o.name.endswith('_Tire')),reverse=True)
report={'axes':'X width; Y length/front positive; Z up, meters','mesh_bounds':{name:L.bounds(obs)for name,obs in groups.items()},'axle_centers_Y_m':axles,'adjacent_axle_spacing_m':[a-b for a,b in zip(axles,axles[1:])],'front_to_rear_axle_span_m':axles[0]-axles[-1],'scope':'Measured authored geometry after FBX reimport; component groups describe included meshes, not calibrated manufacturer dimensions; exact selected-configuration scale remains unverified'}
(O/'SEPARATE_ENVELOPES.json').write_text(json.dumps(report,indent=2));print('R29_SEPARATE_ENVELOPES_MEASURED',flush=True)
