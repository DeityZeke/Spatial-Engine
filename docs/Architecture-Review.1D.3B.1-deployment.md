# Distribution and reproducibility · 1D.3B.1

[Guide](SPATIAL_FOUNDATION.md) · [Register](SPATIAL_COMPATIBILITY.md) · [Results](Architecture-Review.1D.3B.1.md)

## What changed

At 8b67212 the source edge was Next → Core/CellRayStepper.cs and Core included the file by convention. [The incomplete export](evidence/architecture.1d.3b.1/baseline.txt) failed CS2001. At 4c84de3 both explicitly link Shared/CellRayStepper.cs. Same Git blob, private struct, assembly-local types, conditional symbol, constructors, layout, arithmetic, stationary correction and directed semantics. The only other runtime source edit at 13ebe21 corrected a comment. No DLL references added. No generator, private package, public math component or second source copy needed. The [bundle script](../eng/Export-Spatial.ps1) ships the shared input at its normal relative path. Flattening this graph would require rewriting compile items without reducing the required source count.

Before and after binary graph, excluding the .NET framework

```text
Spatial.Core.Next       (independent)
Spatial.Core            (independent)
Spatial.Objects         (independent)
Spatial.Volumes      -> Objects
Spatial.Observations -> Volumes and Objects in the binary closure
Wind, Flow, Thermal, Smoke -> Core
Carrier                 (independent)
Windward             -> Next + Volumes + Observations + Objects + Dynamics + Godot
```

Flow retains a second source-only link to Wind/HorizontalShelter.cs. The previous [inventory](Architecture-Review.1D.3A-inventory.md) and tracked path scan covered explicit references and indirect inputs. Existing runtime and full solutions resolve the project references. PrivateMath resolves the stepper by type. Benchmark and generated clients using those types still build. Historical Architecture.1B Inventory compares a removed duplicate suffix and belongs at its historical revision. The 3A probes export ddd5f93. Archive manifests, sources, generated inputs and historical evidence retain their own paths. Historical reports describe their recorded layout. No compatibility copy at the old location.

**Windward exception.** The game-owned MeasureWorld.ps1 candidate packaging list names the old Core path. Use it at its historical revision only. It cannot export the new revision without a future game-owner path update. Current game builds and independent deployment replay use the normal project and complete pinned source tree. No change to gameplay, saves, configuration, tests, game scripts or numerical code. No live game or save test.

## Standalone closure

[Actual inputs](evidence/architecture.1d.3b.1/inputs.jsonl) · [Bundle counts](evidence/architecture.1d.3b.1/selection.csv) · [PE dependencies](evidence/architecture.1d.3b.1/references.txt) · [External clients](evidence/architecture.1d.3b.1/clients.txt)

| Selection | Projects | Unique C# | Lines | All inputs | Logical B | ZIP B | DLL B |
|---|---:|---:|---:|---:|---:|---:|---:|
| Occupancy | 1 | 6 | 863 | 9 | 37,323 | 13,892 | 44,032 |
| Core | 1 | 57 | 11,670 | 60 | 512,218 | 141,089 | 372,224 |
| Objects | 1 | 1 | 69 | 4 | 2,532 | 2,038 | 8,192 |
| Volumes | 2 | 6 | 864 | 10 | 35,962 | 12,795 | 56,320 |
| Observations | 3 | 8 | 1,015 | 13 | 43,377 | 16,263 | 70,656 |
| Foundation | 4 | 14 | 1,878 | 21 | 80,693 | 29,901 | 114,688 |
| Compatibility | 10 | 138 | 23,363 | 151 | 1,021,276 | 316,042 | 944,640 |

Measured at a4f12b2. All include global.json and Directory.Build.props. Multi-selection solutions include their slnx file. Count shared C# once, no SDK binaries, debug symbols or build output in source. Pre-move four-project C# subtotal was already 79,460 B and 1,878 lines. Both DLL totals and distinct source-line counts are unchanged for like selections. Choosing fewer capabilities saves packaging, with no implied gain in runtime latency, memory or Git size.

Fresh Git archives outside the checkout, no bin/obj, no historical tree, SDK-generated compiler inputs only. [Distribution checks](../scripts/Architecture1D3B1/Distribution.ps1) compare evaluated Compile to exported sources, require contained paths, local props, project selection, net11.0, no package or undeclared assembly inputs and only selected or System references. Independent client directories include only client code and selected binary inputs in their compile roots. Both project and binary-only outputs agreed with baseline and swapped candidate DLLs. Client source uses public contracts only. A difference in assembly hashes is expected from compilation paths and symbols. [Surface capture](../scripts/Architecture1D3B1/Surface/Program.cs) compared assembly identities and sizes, dependencies, grants, exported names, declared public/protected signatures, constants, field order, attributes and layout. No additions, removals or changes detected. Serializer code and declarations are untouched. This does not test every external serializer.

## Reproduction on Windows

Use Git, Windows PowerShell with script execution allowed, SDK 11.0.101, and Godot .NET 4.7.2 build packages for game/viewer verification. From the checkout root use fresh destinations. Historical helper scripts that use Git must launch from a checkout. One attempted 2A baseline invocation inside an exported subfolder failed to resolve paths. Running that historical export from the checkout fixed the invocation. The earlier ef0e627 tree predates PrivateMath. Use its runtime with the later 27fb83c test host, as in the original 1D.2 differential. No extra Git worktree needed.

```powershell
$s = 'scripts/Architecture1D3B1'
$r = 'artifacts/reproduce-b1'
powershell -NoProfile -File "$s/Snapshot.ps1" -Output "$r/before"
powershell -NoProfile -File "$s/Snapshot.ps1" -Full -Revision 13ebe21 -Output "$r/after"
powershell -NoProfile -File "$s/Distribution.ps1" -Output "$r/dist" -Baseline "$r/before/dll"
powershell -NoProfile -File "$s/Differential.ps1" -Root $r
powershell -NoProfile -File experiments/Architecture.1D.2A/Baseline.ps1 -Output "$r/old"
powershell -NoProfile -File experiments/Environmental.Dynamics/Verify.ps1 -CleanExport -Output "$r/ed"
$base = (Resolve-Path $r).Path
Push-Location "$base/after/tree"
powershell -NoProfile -File experiments/Architecture.1D.2A/Verify.ps1 -Control "$base/old" -Output "$base/check"
dotnet build games/Spatial.PlayableWorld -c Debug
dotnet run -c Release --project tests/Windward.Replay -- games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug
powershell -NoProfile -File archive/Environmental.3A/Recover.ps1 -Destination "$base/history"
Pop-Location
$env:DOTNET_GCHeapHardLimit='80000000'
dotnet run -c Release --project "$s/Structure" "-p:Library=$base/before/dll" -- "$base/shape"
$bin="$s/Structure/bin/Release/net11.0"
Copy-Item "$base/after/dll/Spatial.Core.Next.dll" $bin -Force
dotnet "$bin/Structure.dll" "$base/moved"
```

[Timing source](../scripts/Architecture1D3B1/Measure.ps1) uses a fresh output. For future replication of the final protocol use `-Root $r -Name replica -Prepare` then the same command without `-Prepare` and run Summary.ps1 with `-InputPath "$r/replica"`. The historical corrected campaign reused the exact first campaign DLLs. Scripts at e8efa09 and 6ad063b preserve the original harness and diagnostic. No further timing runs authorized here. Inspector.ps1 rebuilds the offline view from committed evidence.
