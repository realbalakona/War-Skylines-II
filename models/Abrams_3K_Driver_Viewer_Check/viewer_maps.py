from pathlib import Path
import json
D=Path(__file__).resolve().parent;old=D.parent/'Abrams_3K_Roof_and_LOD'
source=(old/'bake_maps.py').read_text(encoding='utf-8-sig').replace("old=D.parent/'Abrams_Optimized_3K'","old=D.parent/'Abrams_3K_Roof_and_LOD'").replace("json.loads((D/'transfer_source.json').read_text())","json.loads((D/'viewer_source.json').read_text())['chart']")
# Fill the below-frame part of the front patch using the existing frame paint.
source=source.replace("chart['rect']=", "chart['rect']=")
exec(source)

