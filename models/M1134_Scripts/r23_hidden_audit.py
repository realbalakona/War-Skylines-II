import bpy,ast
from pathlib import Path
R=Path(__file__).resolve().parents[1]
code=(R/'Scripts/r22_hidden_audit.py').read_text().replace("O=R/'M1134_R22_Exterior_Audit'","O=R/'M1134_R23_Focused_Exterior'").replace("O/'Backup/R21_LOD0_ONLY.blend'","O/'Work/R22_LOD0_ONLY.blend'").replace("if o.get('group')=='Wheels'or","if o.get('group')in ['Wheels','Hull','R20 Lights','R20 Lens','R20 Gun']or")
exec(compile(code,str(R/'Scripts/r22_hidden_audit.py'),'exec'))
