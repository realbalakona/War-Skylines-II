"""Recheck preserved pre/post-budget checkpoints with the final semantic gate."""
import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L;import r29_checks as C
for label,filename in [('Restored_PreBudget','R29_P0_RESTORED.blend'),('Restored_PostBudget','R29_P0_BUDGETED.blend'),('Sample_PrePropagation','R29_SAMPLE_GEOMETRY.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(L.O/'Work'/filename));C.checkpoint('R29_SavedStage_'+label,render=True)
print('R29_SAVED_PRE_POST_BUDGET_GEOMETRY_VERIFIED',flush=True)
