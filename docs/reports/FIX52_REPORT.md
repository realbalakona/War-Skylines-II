# Fix52: one source project for the whole mod (rewrite plan item 14)

Fix52 is an offline-built candidate, copied from Fix51_BattleIndex. It was built and tested in the cloud. Fix51 and earlier folders are unchanged, and the installed build is still Fix46. The game and the Unity editor were not launched. Nothing was installed, published or deleted.

**Gameplay is meant to be exactly Fix51.** This fix changes how the DLL is made, not what it does. Saves are the same format as Fix51, so saves move freely between Fix51 and Fix52.

- **Candidate DLL SHA256:** `6B51056938C9E3D67D7D4A73065777C05D5359D4B95FBF9A83EB3AD2D009B1E5` (51,467,264 bytes). The build is deterministic: two cloud builds, in different folders, gave the same bytes. On the PC, `Investigation/FIX52_CHECKS.json` records the hash after `Run_Fix52_Checks.py`.
- **Build:** `BUILD_FIX52.ps1` (new chain, below).
- **Checks run in the cloud:**
  - 561 project checks, all passing: the same 19 suites as Fix51, now run against the source-built DLL;
  - the arrival simulation (3/3);
  - the integrity audit in its new source-build mode: all 88 patch hooks found, and no saved component changed its layout;
  - the equivalence audit against the Fix51 DLL (below): 8,471 members compared, 0 unexplained differences;
  - 6 new registry guard checks;
  - the player integration decompile check.
- **Checks that only run on the PC:** the inherited legacy regressions, the UI tests, the installer tests and RepairRegression. `APPLY_FIX52.ps1` also rebuilds the Fix51 DLL with the old chain, so the PC compares against its own Fix51 build.

## What changed

| | Up to Fix51 | Fix52 |
|---|---|---|
| Where the code lives | The v0.1.1.50 release DLL (no source), plus 52 fix files in `Source/` | One C# project, `WarSkylinesII/`, holding the whole mod: 514 `.cs` files |
| How a fix is made | Compile the fix files into a donor DLL, then Mono.Cecil merges it into the frozen release DLL. Each change to release code needs a hand-written IL hook in `Patcher/Program.cs` (88 so far). | Edit the C#. Release code and fix code are ordinary source in the same project. A hook is now a normal method call. |
| Build | ReferenceMaker → Donor.csproj → Patcher → UI | `dotnet build WarSkylinesII` → RegistryInjector → UI |
| Private access | A nest map and IL rewriting let fix code reach private release members | Fix types sit inside `partial` copies of their host classes, so normal C# access rules apply |

**How the project was made:** the Fix51 DLL was decompiled with ILSpy 11.2 as C# 9, then every fix type was swapped back for its original source file from `Source/`. Each fix keeps its exact full name, so saved data and UI bindings still match. A few narrow, checked edits made the decompiled code compile. `Tools/SourceConversion/` holds the tools, and re-running them gave an identical tree.

**The one part that is not source:** Unity writes an ECS type registry into the DLL with its own code generator. This project cannot run that generator, so `Tools/RegistryInjector` copies the release registry into each build. It refuses to write a DLL when the build adds an ECS component or system, or changes a component's fields, because the copied registry would then be wrong. Up to Fix51 the same limit held without a check. Everything else can be changed freely. `WarSkylinesII/README.md` explains the layout, the build and this limit.

**Working from now on:**
- Edit `WarSkylinesII/` (fix code in `WarSkylinesII/GroundFixes/`), then run `BUILD_FIX52.ps1` and the checks.
- `Source/`, `Patcher/` and `ReferenceMaker/` are the old chain. They stay only to rebuild Fix51 for the equivalence check. Do not edit them.
- The release code reads like decompiled code (names like `num`, `flag`). Tidy it as you touch it.
- After Fix52 is accepted in game, drop the equivalence step from the checks. Its only purpose is to prove the conversion.

## Proof that it is the same mod

`Tools/Equivalence` decompiles every member of both DLLs and compares the text. It also compares the assembly attributes, the references, the 87 embedded resources, every type's fields and layout, and the ECS registry, instruction by instruction.

| Result | |
|---|---|
| Members compared | 8,471 |
| Types | 756 in both |
| Embedded resources | identical |
| ECS registry | identical (6,663 instructions) |
| Member differences | 90, each read and listed with its hash in `FIX52_EQUIVALENCE_REVIEWED.json`. The check fails on any difference that is not listed. |
| Metadata differences | 10, listed in the same file |

What the 100 listed differences are:

| Count | Kind |
|---|---|
| 40 | The compiler flipped an `if`/`else` or a `?:`. Same branches. |
| 17 | The compiler kept a temporary copy of a local or argument. Same values, same order. |
| 14 | A private nested type is now internal. A fix helper takes it as a parameter: IL allowed that, C# does not. There is no runtime effect. |
| 7 | Locals renamed only |
| 6 | A plain `bool` tested without short-circuit. Neither side has side effects. |
| 5 | Independent constant initializers or switch cases in another order |
| 5 | A string switch compiled to another lookup. Same cases. |
| 2 | The dead private `RoadNetwork.Nearest` is gone. It has had no caller since Fix46 replaced its route search. |
| 1 | An optional-parameter default was dropped from a private method. Every caller passes the value. |
| 1 | An unused local was removed by the compiler. |
| 1 | `[AlwaysLinkAssembly]` is stated once. The release had it twice. It is only a marker. |
| 1 | The `netstandard` facade is no longer referenced. The same types are referenced in `mscorlib` and `System`, where the facade forwarded them anyway. |

## Files

- New:
  - `WarSkylinesII/` (the source project) and its `README.md`
  - `Tools/RegistryInjector/` (registry copy and guard, and the resource extractor)
  - `Tools/Equivalence/` and `Tools/ICSharpCode.Decompiler.dll` (ILSpy's engine, MIT licence)
  - `Tools/SourceConversion/` (the one-time conversion: Normalize, SourceMerge, `make_source_project.py`, `nest-map.json`)
  - `RegistryGuardTests/` (6 checks)
  - `FIX52_EQUIVALENCE_REVIEWED.json`
  - `BUILD_FIX52.ps1`, `Run_Fix52_Checks.py`, `Prepare_Fix52_Package.py`, `APPLY_FIX52.ps1`
  - `Source/OLD_PIPELINE_README.txt`
- Changed:
  - `IntegrityAudit/Program.cs` (new `--source-build` mode for a DLL compiled from source)
  - `SchedulerTests/Tests.csproj` now compiles `WarSkylinesII/GroundFixes/PlanningScheduler.cs` (the same file as before, in its new home)
- Not in the overlay: the 48 MB of sounds and textures. `BUILD_FIX52.ps1` writes them out of `Baseline\WarSkylinesII.dll` the first time it runs.
- The overlay also carries every Fix50 and Fix51 change, so `APPLY_FIX52.ps1` works on top of the Fix51, Fix50 or Fix49 folder.

## Risks

- **The whole mod was recompiled.** Up to Fix51, code outside the ground battle was the release's own compiled code. Now every line comes from a decompile. The equivalence audit shows the same logic, but only an in-game session proves it. The acceptance list asks for a short session of the whole mod: air raid with Patriot and Gepard, sirens, the placement tool, economy and diplomacy, save and load, and sounds and textures.
- **Build hash on the PC.** The cloud build used .NET SDK 10.0.115. A different SDK version can give a different hash and, rarely, new presentation differences in the equivalence check. The checks still decide. If that check lists new differences, they need reading before the list is updated.
- **New ECS components or systems are blocked** until Unity's code generator is part of the build. See `WarSkylinesII/README.md`.
- **One type name lost a stray namespace.** The old patcher named one nested type `GroundInvasionSystem/WarSkylinesII.GroundIntegration.GroundTargetNativeDriver`. It is now `GroundInvasionSystem/GroundTargetNativeDriver`. Nothing looks it up by name, and it is not saved.
- **Private to internal:** 7 private nested types are now internal. Internal types are still hidden from other mods and from the game, because they stay inside this DLL.
- **Removed code:** `RoadNetwork.Nearest` had no caller.
