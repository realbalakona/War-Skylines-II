"""Adapt the proven local export/inspection tools without changing older revisions."""
from pathlib import Path
import shutil
S=Path(__file__).parent;R=S.parent;O=R/'M1134_R29_Accuracy_Restoration'
for name in ['pack_maps','export','validate','render','portable','path_verification']:
    text=(S/f'r28_{name}.py').read_text()
    text=text.replace('r28_lib','r29_lib').replace('M1134_R28_Visual_Correction','M1134_R29_Accuracy_Restoration').replace('M1134_R28','M1134_R29').replace('R28_final_runtime','R29_final_runtime').replace('R28_EXPORT','R29_EXPORT')
    if name=='export':
        text=text.replace('O=L.O;D=', 'import r29_checks as C\nO=L.O;D=')
        text=text.replace("results={}","results={};cleanup=[]")
        text=text.replace("if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')", "if bad:\n   cleanup.append({'LOD':lod,'object':o.name,'deleted_degenerate_or_duplicate_faces':len(bad),'before_triangles':L.tri(o)})\n   bmesh.ops.delete(bm,geom=bad,context='FACES')")
        text=text.replace("st=stats(obs);assert", "if lod==0:C.checkpoint('R29_PreExport_Cleaned',render=True)\n st=stats(obs);assert",1)
        text=text.replace("bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'))", "(O/'EXPORT_CLEANUP_LEDGER.json').write_text(json.dumps(cleanup,indent=2))\nledger=json.loads((O/'CUMULATIVE_GEOMETRY_LEDGER.json').read_text());ledger.append({'stage':'Final FBX cleanup','changes':cleanup});(O/'CUMULATIVE_GEOMETRY_LEDGER.json').write_text(json.dumps(ledger,indent=2))\nbpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R29_EDITABLE.blend'))")
        text=text.replace("if lod==0:\n  (O/", "if lod==0:\n  C.checkpoint('R29_Final_FBX_Reimport',render=True)\n  (O/")
        text=text.replace("results[str(lod)].update(reimport=st", "assert not duplicate,duplicate\n results[str(lod)].update(reimport=st")
    elif name=='validate':
        text=text.replace("import r29_lib as L", "import r29_lib as L\nimport r29_checks as C")
        text=text.replace("parts={o.name:o", "C.checkpoint('R29_Attachment_Validation',render=False);parts={o.name:o")
        # Tool holes are retained exactly, not fabricated from a new rectangle.
        shutil.copy2(R/'M1134_R28_Visual_Correction/TOOL_BOARD_APERTURES.json',O/'TOOL_BOARD_APERTURES.json')
        text=text.replace("rUV=[tuple(l.uv)for l in rep.data.uv_layers.active.data]", "rUV=[tuple(l.uv)for l in rep.data.uv_layers.active.data]")
    elif name=='render':
        text=text.replace("[('R27',L.R/'M1134_R27_Photo_Correction/M1134_R27_EDITABLE.blend'),('R28',O/'Verification/LOD0_FBX_Reimport.blend')]", "[('R28',L.R/'M1134_R28_Visual_Correction/M1134_R28_EDITABLE.blend'),('R29',O/'Verification/LOD0_FBX_Reimport.blend')]")
        text=text.replace("'--r28-only'", "'--r29-only'").replace("label!='R28'", "label!='R29'").replace("label=='R28'", "label=='R29'")
        text=text.replace("'R28_NormalOff_'", "'R29_NormalOff_'").replace("'R28_Gray_'", "'R29_Gray_'").replace("'R28_Wireframe'", "'R29_Wireframe'").replace("'R28_Main_HighRes'", "'R29_Main_HighRes'")
        text=text.replace("8.2)]", "8.2)]")
        # Diagnostic cameras exactly match the restoration/bake gates.
        text=text.replace("for label,file in", "views.extend([('Winch',(-1.35,.66,1.97),(-7,.7,1.3),1.25),('Cupola',(.58,.28,2.32),(-5,-4,2),1.6),('Mast',(0,-1.25,2.72),(-4,-3,-1),1.25),('WheelFace',(-1.3,2.05,.55),(-7,.25,.3),1.27)])\nfor label,file in")
    (S/f'r29_{name}.py').write_text(text)
print('R29 delivery scripts prepared')
