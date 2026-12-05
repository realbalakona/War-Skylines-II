# M1134 R30 — loaded launcher variant

Status: locally modeled, baked, FBX-exported and independently reimported. Game import unverified.

The two ready rounds are represented in their encased, sealed external state. The visible ends have recessed diaphragms, a rolled/molded rim profile and baked small retaining tabs. No exposed pointed noses or invented internal mechanisms were added. This is a visual asset change, not firing/ammunition programming.

## References and evidence limits

- Army Infantry School ST 3-22.6: explicitly describes two rounds in the launcher and ten stowed: https://rdl.train.army.mil/catalog-ws/view/100.ATSC/7CCC1E21-A843-4C0C-BE73-C65A2498A0F8-1300778269471/3-22.6/ST3_22x6.pdf
- Army / Victor Ayala, 17 June 2009, encased round exterior: https://www.dvidshub.net/image/181217/tow-missile-range-joint-readiness-training-center
- Same photo series showing the loaded vehicle: https://www.dvidshub.net/image/181219/tow-missile-range-joint-readiness-training-center
- Saved museum PP_039 and PP_081 support the existing empty ETS enclosure. Later 2024 photography was used as an empty-state comparison, not to transfer later vehicle equipment.
- Major sealed-case appearance and attachment relationship are photograph supported. Exact seal/rim depth, individual retaining-tab count, fit within the already authored ports, front-versus-rear fine construction and serial stencils are not engineering-verified. Eight small tabs are an economical visual estimate. Unreadable serial markings were omitted. The concealed length of the case and missile internals are omitted from runtime geometry; only externally visible loaded ends are modeled. The two ends of each round share a separate root in the editable scene.

## Preservation and budget

R29 remains unchanged: SHA256 3f3e89841331c02af0d7a4c855a4952d3b7966db54aa1ab4ad56bceaa842b4c6.
All R29 runtime mesh coordinates, topology and transforms were checked unchanged. Six empty tube/rim meshes (144 triangles total) remain intact in the excluded `REFERENCE ONLY - R29 empty launcher` collection. They have explicit loaded equivalents (144 triangles total), rather than emptied mesh datablocks. Winch, restored vision sections, annular flange, mirrors, wheels, gun, cupola, racks and hull are untouched.

| LOD | R29 baseline | R30 fresh FBX triangles | Runtime materials |
| --- | ---: | ---: | ---: |
| 0 | 6,998 | 6,998 | 3 |
| 1 | 4,138 | 4,162 | 1 |
| 2 | 1,073 | 1,089 | 1 |

LOD0 added loaded exteriors: front 46 + rear 26 triangles per round, 144 total. No global decimation or whole-component visibility culling. LOD1 adds four 8-sided disks (24 triangles); LOD2 four 6-sided disks (16 triangles). Other distance-LOD geometry is retained. Their optional detail is intentionally filtered away at distance.

## Textures

Three LOD0 atlases retained: Body4096, Fittings2048, Wheels2048. Selected-to-active local source bakes are supplied at512 for each end; delivered body atlas allocation is272pixels for a front tile and164pixels for a rear tile, shared between the identical rounds. Lower LODs retain their single atlases. Existing occupied UVs were raster checked; new pixels use unused padded squares. All pixels outside the recorded squares remain byte-identical to R29. No wheel maps or mirror-normal regions were rebaked.

BaseColor sRGB; tangent-space +Y Normal and other data maps Non-Color. Opaque, non-emissive daylight finish. Separate AO, Roughness, Metallic and Coat maps supplied. Prepared MaskMap channels remain R=Metallic,G=Coat,B=0,A=1-Roughness; ControlMask is zero; Emissive black. This preserves the prior documented opaque import profile, not a certified native vehicle shader contract. Native vehicle shader/mask interpretation still requires editor testing.

## Actual checks

All three FBXs were imported into fresh factory scenes. Counts, dimensions, material totals, image paths, UVs, finite normal/tangent bases, duplicate/degenerate faces, retained component presence and origins were checked. Twenty center/off-center loaded-end ray probes pass per LOD. All new end pieces occupy their expected front/rear locations. Existing gun/hatch and wheel geometry/transforms are unchanged, preserving the prior authored clearance and stance. Fresh-import close-up and full-vehicle renders were inspected; the rear inserts were reseated after an initial edge-clearance problem. Matching R29/R30 views use the same framing and lighting.

LOD0 FBX measured X/Y/Z bounds: 3.240000 × 7.231000 × 3.374000m. Source-to-FBX dimensions and origin errors are below0.1mm. Authored orientation remains +Y vehicle-forward, Z-up in Blender; FBX export uses -Z-forward/Y-up and reimports to the same Blender coordinates. These are mesh measurements and roundtrip checks. Exact selected-configuration real-world scale remains unverified; the asset was not rescaled.

CS2 editor/game import, actual vehicle shader/masks, animation, launch/reload state switching, native thin-sheet sidedness, LOD switching and performance were not tested. No game or mod was installed or changed. No paid calls:0credits.

## Files

Packed editable Blend, GLB preview, three FBXs with adjacent native-named prepared maps, separate PBR/source bakes, comparison/full-vehicle renders, scripts and JSON verification are included. Rebuilding from the correction scripts requires the sibling original R29 folder and the original helper scripts in the asset workspace. The editable Blend itself contains the final model and packed dependencies.
