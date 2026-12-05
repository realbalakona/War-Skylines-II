# Final Abrams asset check

The roof-prioritized Abrams remains the selected design. The 600-pixel rear-quarter view exposed three driver’s periscope windows with daylight beneath them and behind them. All three were isolated four-triangle glass objects; their frame objects had been omitted during the previous reduction. Fresh geometry checks confirmed that none touched the hatch. This copy gives each window a six-triangle painted housing with a glass face baked from the higher-detail asset. All three now physically meet the hatch. Their wedge-shaped backs are a game-distance approximation of the separate R4.2 housings.

| Variant | Reviewed LOD0 | Corrected LOD0 | LOD1 | LOD2 |
| --- | ---: | ---: | ---: | ---: |
| Trophy | 2,990 | 2,996 | 1,845 | 593 |
| NoAPS | 2,798 | 2,804 | 1,773 | 561 |

## Scope and appearance

Comparing original and corrected FBXs by world-space triangle, corner normal and UV identified exactly the three driver viewer objects in each LOD0. Every other object and both lower levels matched at six decimal places. All six levels have one material apiece. Source textures are 4,096 square (BaseColor, Normal, MaskMap, ControlMask, Emissive and separate metallic, roughness and AO). The runtime payload uses three 2,048-square textures. The single new padded atlas patch is shared by the three front faces. The painted stands reuse existing surface artwork. Hatches, crew viewing blocks, the main gun and mantlet, both roof stations, and the Trophy silhouette received no further geometry changes.

Both configurations were rendered from the decoded runtime meshes at 155, 300 and 600 pixels across, from the front quarter, rear quarter and overhead. The main barrel transitions, two distinct roof stations and sights read best at 300–600 pixels. At 155 pixels, the roof guns are small silhouettes. Coarse hatch edges, baked hubs, economical track pads, missing fine rack mesh and simplified distant roof fittings remain deliberate. No additional upper-area defect was demonstrated at those sizes.

## Checks performed

- Reopened the original package’s editable Blend and imported its six FBXs, checked its two runtime bundles and four variant ZIPs, and compared all 163 full-archive files with the supplied folder. The protected previous 3K, higher-detail baseline and installed model matched all 135 recorded hashes.
- Reopened the repaired packed Blend, imported the six replacement FBXs into fresh scenes and decoded the two replacement runtime bundles. The triangle counts in the table agree across all three representations. No expected LOD0 component was missing from the per-object ledger. Required runtime roles, pivot and wheel metadata and the muzzle offset match the baseline. The barrel end-center axis and forward direction were preserved.
- Both LOD0s have continuous receiver-to-roof contact paths and both barrels contact their receivers. The commander’s ammunition carrier contacts its mount and box. The loader’s box contacts the mount. The station optic bracket contacts both the optic and receiver. Hatch vision blocks meet their supports. All six FBX reimports passed 25 frontal and nine oblique rays to the CITV glass, with zero frame/glass surface intersections.
- Checked empty meshes, invalid indices, degenerate and duplicate faces, normal directions, UV area, texture resolution, embedded FBX images and their source hashes. The verified import packages include explicit shared texture references for both lower LODs. Recorded forward, reverse, turn and track-wrap checks were repeated offline. LOD1 retains all 18 wheels with sidewalls.
- No CS2 editor or game session was launched. Native materials and filtering, LOD switches during movement, animation and frame time remain untested. This review made no installation, publication or runtime-code change.

## Deliverables

Preferred editable: Models/M1A2Abrams/M1A2Abrams.blend. Full delivery: Abrams_3K_Driver_Viewer_Delivery.zip. The two import and two runtime ZIPs are also available separately. Comparisons contains both inspection sheets and the two matched diagnostic crops. geometry_delta.json records the object-by-object scope and contact result. SCENE_VERIFICATION.json, FBX_REIMPORT.json, RUNTIME_CHECKS.json and MOTION_AND_MOUNTS.json contain the detailed checks.

To reproduce in the source project, keep the original roof-prioritized candidate and R4.2 sibling folders. Copy the original Models tree into a separate candidate, run viewer_source.py in Blender, viewer_maps.py in Python with NumPy/Pillow, then repair_viewers.py in Blender. Run export_models.py under Blender once per variant with -- APS and -- NoAPS. Verification scripts and the original restoration data accompany the exports.

