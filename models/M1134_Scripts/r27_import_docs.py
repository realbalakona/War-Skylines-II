from pathlib import Path
O=Path('Asset_Work/M1134/M1134_R27_Photo_Correction')
(O/'CS2_IMPORT_README.md').write_text('''# Prepared CS2 import — unverified in editor/game

No installed game/mod was changed. Blender5.3.0 FBX export/reimport is verified; a running CS2 editor, current native vehicle shader and LOD switching were not available/tested. This is an exported package, not a tested prefab.

## Files and material binding

Front is +Y/up+Z in Blender, meter units1. FBXs exported with −Z forward/Y up conversion; reimport restores the same world positions and component origins. Use LOD0/1/2 files as one asset's LOD chain, not three vehicles. All three have matching origin/placement. Removed subpixel fittings and coarser curves can slightly change lower-LOD bounds; values are in FBX_VALIDATION.json.

Three materials use matching case-sensitive texture prefixes:

- M1134_R27_Body —4096 square.
- M1134_R27_Fittings —2048 square.
- M1134_R27_Wheels —2048 square, side-specific shared UVs on all eight wheels.

Native-named textures are in CS2_Import. Separate source BaseColor/Normal/Roughness/Metallic/Coat/AO are in PBR_Source. Extra roughness/metallic files alongside the FBX support portable Blender material verification; the native importer should use packed MaskMap, not load them into unrelated native channels.

## Assumed channel profile (not a certified current vehicle shader)

| Texture | Channels | Color interpretation |
|---|---|---|
| _BaseColor | RGB color; A255 opaque | sRGB RGB |
| _Normal | OpenGL tangent XYZ, +green; A255 | linear / normal |
| _MaskMap | Rmetallic; Gcoat; B0; A255−roughness | linear data |
| _ControlMask | RGB0 recolor masks; A0 snow-removal mask | linear data |
| _Emissive | RGB0; A255 | sRGB emission; daylight disabled |

Maps were checked as matching square RGBA8 PNGs; mask bytes were decoded and compared to source. AO is a real local-source bake, separate. It is not secretly placed in MaskMap or darkened into BaseColor. No recolor masks or night headlight behavior were fabricated.

The profile was freshly checked against the exporter author's README: https://github.com/Macwelshman/MW-CS2-PBR-Material#exporting-a-cs2-texture-set . It is an independent community tool; its specification links to a Building texture contract, which is not evidence that a particular live CS2 vehicle shader is identical. The official https://cs2.paradoxwikis.com/Asset_Creation_Guide returned401 in this environment. Verify the live vehicle material before accepting this mapping.

## Remaining integration checks

1. Import LOD0 through the current native/custom vehicle-asset route supported by your CS2 installation. Confirm meter bounds and +Y front handling; do not apply an arbitrary scale to match transport dimensions.
2. Select the intended opaque vehicle shader and inspect its actual channel definitions. Bind all three material sets manually if automatic naming does not select them. Compare roughness/gloss, metallic, normal orientation and coat with Blender inspection renders.
3. Enable/verify two-sided shading for thin rack sheets, bent straps, smoke shells and sheet wire cutters. The final7k budget assumes this. If the native shader cannot render them correctly, integration requires a revised geometry budget/inner-wall solution; do not silently seal rack or missile apertures.
4. Confirm both ends of the empty TOW apertures remain open; all16 smoke muzzles show depth. Check alpha, texture compression, mip padding and normal channel interpretation. Opaque lens/mirror/prism fallback should not be changed to untested transparent glass automatically.
5. Assign LOD1/2 to the same root with unchanged origins, scale and alignment. Compare at sensible projected screen sizes. Thresholds are intentionally not asserted without native testing. Inspect rack holes, muzzle lips, roof/gun silhouette and material consistency during transition.
6. Test daylight/rain/night, distant mips, camera close-ups and performance in a disposable editor scene/save. Vehicle physics, wheel rotation, launcher traverse/elevation and actual firing effects are separate integration tasks. Rigid origins exist; functional animation was not created or tested.

Blender FBX reimport note: the importer may create a second BaseColor image for Alpha and mark it Non-Color. Verification explicitly restores BaseColor sRGB and opaque Alpha1. Native CS2 RGB decoding must be verified independently.

Reference photos are inspection evidence only and are not licensed as vehicle textures. No third-party model or paid generation was used.
''',encoding='utf-8')
(O/'REPRODUCE.md').write_text('''# Local reproduction and verification

Use Blender5.3.0 and Python with numpy/Pillow/pypdf. ZIP keeps the original project-relative layout: Asset_Work/M1134/Scripts and Asset_Work/M1134/M1134_R27_Photo_Correction. Run scripts from the former, not from a renamed arbitrary folder. The authoritative source is the supplied packed M1134_R27_EDITABLE.blend; R26 remains separate and unchanged.

For quick independent checks, run Blender in background with --python followed by r27_final_roundtrip.py, then r27_validate.py. These regenerate final FBX verification scenes/reports without editing R26. r27_render.py renders matched source/revision views; --lods-only limits it to LOD comparisons. r27_pack_maps.py repacks native maps using existing PBR files. Do not run export scripts against a running game/install; none performs installation.

Full construction sequence (local files; no paid services):
1. r27_source_audit.py, r27_primary.py, r27_retopology.py, r27_optimize.py, r27_fitting_efficiency.py, r27_occlusion_audit.py, r27_finish_geometry.py, r27_high_details.py.
2. r27_smoke_seating.py, then r27_bake.py. Baking explodes target/source pairs and joins evaluated high sources for a single source pass. Final triangulation is frozen before baking; one representative tire/rim per physical side is reused.
3. r27_board_seating.py corrects the tool carrier against the actual side plate. r27_bake.py -- --body-only rebakes affected body atlas.
4. r27_wheel_cap_source.py, r27_bake.py -- --wheels-only. This retains existing wheel UVs and closes the local high-detail cap for reliable projection.
5. External Python r27_pack_maps.py; Blender r27_export.py; r27_refresh_editable.py; r27_tangent_finish.py; r27_final_roundtrip.py; r27_validate.py. The tangent finish removes the same7.5-micrometer carrier sliver per LOD and repairs four tiny hard-face UV/normal cases. Counts6996/3582/2276 are measured after that finish.
6. r27_render.py, r27_extra_views.py; external Python r27_comparisons.py and r27_reports.py. Reports reference sources and distinguish assumptions.

Helpers r20_export.py, r23_build.py, r8_render_verify.py and r22_finalize.py are reused by extracting named functions with Python AST. They should not be run as unrelated full historical builds. r24_checks.py and the R26 clearance helper supply numeric routines. Existing photos live under M1134_R22_Exterior_Audit/References; added originals are in R27/References. Original paid-model services are not used.

Construction overwrites R27 intermediate files. Back up the final R27 folder before full reconstruction. Original R26 hash is checked by validation. Stage JSON ledgers in Work record the actual selective changes; failed experimental logs and old Blend1 files are not part of the deliverable archive.
''',encoding='utf-8')
p=O/'VALIDATION_REPORT.md';t=p.read_text().replace('smoke296','smoke295').replace('Six other tiny hard-face UV/normal cases were corrected','Four other tiny hard-face UV/normal cases across the LODs were corrected');p.write_text(t,encoding='utf-8')
