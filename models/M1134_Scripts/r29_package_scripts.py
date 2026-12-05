from pathlib import Path
import shutil,ast
R=Path(__file__).resolve().parents[1];S=R/'Scripts';O=R/'M1134_R29_Accuracy_Restoration';D=O/'Scripts';D.mkdir(exist_ok=True)
for p in S.glob('r29_*.py'):
 if p.name=='r29_package_scripts.py':continue
 text=p.read_text()
 if p.name=='r29_pack_maps.py':text=text.replace("O=R/'M1134_R29_Accuracy_Restoration'", "O=R if(R/'M1134_R29_EDITABLE.blend').exists()else R/'M1134_R29_Accuracy_Restoration'")
 if p.name=='r29_portable.py':text=text.replace("O=Path(__file__).resolve().parents[1]/'M1134_R29_Accuracy_Restoration'", "R=Path(__file__).resolve().parents[1];O=R if(R/'M1134_R29_EDITABLE.blend').exists()else R/'M1134_R29_Accuracy_Restoration'")
 if p.name=='r29_validate.py':text=text.replace("'R28_ATTACHMENT_AND_SAMPLED_NORMAL_CHECKS_PASSED'", "'R29_ATTACHMENT_AND_SAMPLED_NORMAL_CHECKS_PASSED'")
 if p.name=='r29_source_portability_audit.py':text=text.replace("(O/'Work/SOURCE_PAIRS.json').read_text()", "(O/'DELIVERED_SOURCE_PAIRS.json').read_text()")
 ast.parse(text);(D/p.name).write_text(text)
for name in ['r8_render_verify.py','r22_finalize.py','r20_export.py','r24_checks.py','r27_validate.py']:
 shutil.copy2(S/name,D/name)
shutil.copy2(R/'M1134_R26_Defect_Repair/Audit_Clearance/audit.py',D/'r26_clearance_helpers.py')
(O/'REPRODUCE.txt').write_text('''R29 LOCAL REPRODUCTION / SOURCE INSPECTION

Use Blender5.3 or compatible Python API. No generation service is needed.
The packed editable retains separated runtime meshes and local high-detail bake sources. DELIVERED_SOURCE_PAIRS.json maps targets to their source object names. Both handed representative wheels bake once; repeats use identical UVs. Historical source geometry for the other six wheels is not the authoritative repeated-wheel template.

Self-contained final-source entry points (run Blender in background with --python):
Scripts/r29_rebake_delivered.py -- --audit-only
  Confirms all final LOD0 targets/source objects are available. This audit was run.
Scripts/r29_rebake_delivered.py -- --group Wheels
  Bakes final handed wheel sources using existing UVs to a NEW Rebuilt folder; original files stay intact. Omit --group for all3LOD0atlases. This packaged convenience route was source-audited; the delivered maps were made by the recorded full bake scripts, not a second full convenience-route run.
Scripts/r29_pack_maps.py
  Recreates native-named packed maps from PBR_Source (external Python with Pillow/NumPy).
Scripts/r29_export.py
  Rebinds final runtime images, exports3LODs, freshly reimports/checks all3. It writes delivery files; keep a copy before rerunning.
Scripts/r29_validate.py
  Runs restored-part, aperture, attachment, mirror normal and repeated-wheel checks on fresh import checkpoints.
Scripts/r29_render.py -- --r29-only
  Renders final FBX checks plus measured-distanceLOD comparisons. Requires current final import checkpoints. Default before/after mode additionally needs original workspace R28 source; packaged before images already exist.
Scripts/r29_source_portability_audit.py
  Verifies final packed image paths and source-object graph.

Historical local modeling sequence is preserved in r29_restore/budget/samples_build/sample_finish/wheel_reallocate/samples_rebake/propagate_details/bake/lods scripts. Those stage scripts use the original sibling R28 references/checkpoints and R29 Work states, which remain intact in the original workspace but are deliberately excluded from the compact reviewZIP. Do not run chronological stages against a final source out of order. They document the actual changes, including local source geometry, and are not another paid-generation dependency.

Old-number helper scripts are reused by parsing selected function definitions only. They are not final standalone entry points. No script constitutes a tested CS2 vehicle importer or native shader setup.
''',encoding='utf-8')
print('R29_REPRODUCTION_SCRIPTS_PACKAGED',len(list(D.glob('*.py'))))
