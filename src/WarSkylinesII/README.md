# WarSkylinesII source project (from Fix52)

From Fix52 on, the whole mod DLL is compiled from this one C# project. A fix is an ordinary source edit.
The old chain (ReferenceMaker, `Source/Donor.csproj`, `Patcher/`) merged compiled fix code into the frozen
v0.1.1.50 release DLL. It is kept in this folder for the record only. Do not edit it: nothing builds from it any more.

## Layout

| Folder | What it holds |
|---|---|
| `WarSkylinesII/` | The release code (Core, Combat, Defense, Economy, UI, GroundIntegration, ...), with every patch hook from Fix26 to Fix51 written in as normal calls. |
| `GroundInvasion/` | The ground battle simulation (vehicles, weapons, waves, saves). |
| `GroundFixes/` | The fix code from Fix26 to Fix51 (navigation, spawn search, artillery, player armor, wave saves, hit index...). It is the original fix source, not a decompile. Types that the patcher nested into a release class sit inside a `partial` copy of that class, so they keep the exact names saved games and the UI expect. |
| `Properties/AssemblyInfo.cs` | Version and assembly attributes, unchanged from the release (`0.0.31.0`, file version `0.1.1.50`). |
| `Resources/` | The 87 embedded sounds and textures (48 MB). They are not shipped in the overlay: `BUILD_FIX52.ps1` writes them out of `Baseline\WarSkylinesII.dll` the first time. |

The release code was recovered by decompiling (ILSpy 11.2, C# 9). It reads like decompiled code: names such as
`num`, `flag` or `val` and some long methods. Rename and tidy as you touch it. The fix code keeps its original names and comments.

## Build

```
powershell -ExecutionPolicy Bypass -File BUILD_FIX52.ps1          # from the Fix52 folder
```

1. `dotnet build WarSkylinesII`: net48, C# 9, against the game's `Cities2_Data\Managed` folder (found through Steam, or pass `-GameManagedPath`). The build is deterministic: the same source and SDK give the same bytes.
2. `Tools/RegistryInjector` copies the Unity ECS type registry from the pinned release DLL into the build and writes `Candidate\WarSkylinesII.dll`.
3. `Build_Fix42_UI.py` writes the UI module `Candidate\WarSkylinesII.mjs`.

`Run_Fix52_Checks.py` then runs every offline check against `Candidate\WarSkylinesII.dll`. The test projects reference that DLL, so they always test what was just built.

## The one limit: the ECS registry

Unity's code generator writes a type registry (`AssemblyTypeRegistry`) into every DOTS assembly. That registry is not C#,
and this project cannot regenerate it without Unity. RegistryInjector reuses the release one, and it refuses to write a DLL when
the build no longer matches it. That happens when you:

- add a new ECS component (`IComponentData`, `IBufferElementData`, `ISharedComponentData`, or a cleanup variant),
- add a new ECS system (`SystemBase`, `GameSystemBase` or any other `ComponentSystemBase`, or `ISystem`),
- or change the fields of an existing component.

Everything else is free: new classes, new methods, changes to any method body, new fields on ordinary classes, new UI bindings.
Before Fix52 the same rule held without a guard. New state goes in managed classes (as the wave save does) or in an existing
component's spare fields. If a future feature truly needs a new component, it needs a Unity code-generation step first.
That is a separate job.

`RegistryGuardTests` proves the guard: an unchanged build passes, and a new component, a new system or a changed component layout each stop the build.

## Proof that this project builds the same mod as Fix51

`APPLY_FIX52.ps1` builds the Fix51 DLL once more with the old chain, into `Fix51Reference\`. `Run_Fix52_Checks.py` then compares it with the source-built DLL:

- `Tools/Equivalence` decompiles all 8,471 members of each and compares them, plus attributes, references, resources and type layouts.
  Every remaining difference must be listed, with its hash, in `FIX52_EQUIVALENCE_REVIEWED.json`.
  The 90 member differences are all compiler presentation (for example a flipped `if`/`else`, a temporary copy, or `private` now `internal`). The full list is in `FIX52_REPORT.md`.
- `IntegrityAudit --source-build` checks all 88 patch hooks are still in place, and that no saved component changed its layout.

Once you start changing the code, the equivalence list will grow. It exists only to prove the conversion. Drop the
`EquivalenceWithFix51` step from the checks once Fix52 is accepted in game.

## Regenerating the project

You should not need to. `Tools/SourceConversion/make_source_project.py` (with `Normalize`, `SourceMerge` and `nest-map.json`)
recreates this folder from the Fix51 DLL and the Fix51 `Source/` folder. Re-running it in the cloud gave an identical tree.
