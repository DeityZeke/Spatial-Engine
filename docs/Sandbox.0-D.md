# Sandbox.0-D — Bounded runtime diagnostics

## Predeclared plan

Starting revision `ee47d8e982a3a906f245097a0bb93e1011b2a1e4`. The diagnostic fixtures preserve the accepted `full-current-60` and `full-held-60` console inputs and the Sandbox.0 ordinary and stress replays. The consumer-driven methodology and scale policy were recorded separately in docs-only commit `58f20cf`. [Plan settings](../benchmarks/sandbox.0-d.json) · [Design Reference](../SPATIALLAB_DESIGN_REFERENCE.md) · [AHFF.3A-E](AHFF.3A-E.md) · [Sandbox.0](Sandbox.0.md) · [WSVT.0](WSVT.0.md)

| Order | Configuration and fixed work | Planned count | Maximum authorized |
|---|---|---:|---:|
| A | Existing AHFF 1,024-source fixture, 0 or 8 predecessors, no reader in these original cases. Default `Sleep`/spin and scoped 1 ms `timeBeginPeriod` at 60 Hz. Unpaced executes the same 3,600 updates. Preserve 300 warm-up steps. | Two per paced cell, one unpaced per ownership | Same |
| B | Godot stress replay at 60 Hz, 1,024 evolving sources, 320 wind particles and 192 flow particles, 0 or 8 predecessors. Collect synchronous writer phase allocations, process allocation, runtime allocation ticks and GC reasons. | One per ownership | Two per ownership |
| C | Dedicated AHFF workers, the same writer instance across two equivalent activate/retire cycles. Warm-up precedes 60 measured seconds, then 12 seconds of natural recovery followed by blocking diagnostic collection. One initialized and warmed-retired collection baseline precedes the two cycles. | Two cycles per ownership | Three cycles per ownership |
| D | Three 45-second ordinary Godot replays. Default runtime, scoped timer if A materially reduces wake delay (otherwise replicate default), then tiered compilation disabled. Use the same mesher and fixtures. | Three total | Three total |

Each paced run has five seconds of warm-up. Rotate the order of the paced timer conditions between repetitions. One replacement is permitted for an invalid measurement. No replacement for an unfavorable result. Measure wall-clock service separately from wake delay and thread CPU time. Record OS-reported thread cycles alongside CPU time and use GC pause intersection duration for each writer interval. Use 2 ms to group slow writer intervals and 1 ms to group unusually long face extraction intervals, with complete raw samples retained. Treat a reduction of at least 1 ms in wake p99 across the paired A settings as material for selecting the D timer condition.

Attribute B allocations using exclusive phase deltas, with published-node construction separated from directory replacement. The runtime allocation tick's object type and size describe the sampled allocation. Its allocation amount covers a broader interval. Heap generation snapshots and GC reasons give independent evidence for or against sustained LOH pressure. Use a bounded runtime EventListener first, with sampled types, size, heap category and thread where available. Call-stack attribution depends on available tracing tools. Compare C post-collection live memory against the same warmed-retired baseline and report collection capacities, fragmentation, LOH and committed memory separately. In D, align GC and method compilation events with face extraction spans and compare operation counts and thread activity. Temporal overlap is supporting evidence. Preserve unresolved causes within the execution caps.

## Environment and measurement boundaries

The machine ran Windows 10 build 19045, AMD Ryzen 7 7800X3D, 31.15 GiB visible RAM, .NET SDK 11.0.101 and runtime 11.0.1. Godot was 4.7.2 Mono with optimized managed assemblies and OpenGL Compatibility on an RTX 4070 Ti SUPER at 1440 × 930. The Windows power plan was Balanced. The console workers used Normal priority and the accepted workstation, concurrent GC, tiering, PGO and ReadyToRun settings. Each timer worker includes background process CPU deltas. The Godot workers used host defaults except for the declared tiering control. The diagnostic timer request is process-scoped on this Windows version and released at the end of the run. The raw timer information is a system observation. The per-worker wake delay measures the effective pacing result. [Windows timer API](https://learn.microsoft.com/en-us/windows/win32/api/timeapi/nf-timeapi-timebeginperiod)

The writer service stamp includes Advance, Publish, acquisition and predecessor retention. The probe captures Windows user plus kernel thread time and also records thread cycles. The observed CPU time accounting is quantized to 15.625 ms. Use it cautiously for individual short intervals and use cycles as supporting evidence about on-thread work. Cycle counts depend on processor frequency and are reported in cycles. The pause intersection is the sum of actual traced GC time inside each service interval. [Windows thread time API](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getthreadtimes)

## A — Timer, scheduling and service tails

| Pacing and ownership | Wake p99, ms | Service p50, ms | Service p99, ms | Deadlines missed | Process CPU, s |
|---|---:|---:|---:|---:|---:|
| Default, current only | 14.156–14.309 | 0.791–0.812 | 1.873–2.137 | 0 / 0 | 1.05–1.72 |
| Scoped 1 ms, current only | 0.003–0.004 | 0.642–0.649 | 1.744–1.745 | 0 / 0 | 3.89–4.11 |
| Default, eight predecessors | 14.173–14.210 | 0.803–0.808 | 16.228–16.460 | 53 / 45 | 1.48–1.73 |
| Scoped 1 ms, eight predecessors | 0.003–0.004 | 0.663–0.690 | 3.402–3.491 | 0 / 0 | 5.00–5.66 |
| Unpaced, current only | — | 0.582 | 11.735 | — | 2.88 |
| Unpaced, eight predecessors | — | 0.620 | 12.345 | — | 2.89 |

Every worker completed 3,600 measured steps with 3,686,400 source evolutions and the same number of published cell edits. The two unpaced workers completed the same work in 4.01 and 6.06 s elapsed, reaching about 1,461 and 967 MiB/s of process allocation. Paced allocation stayed at 97.65–97.67 MiB/s. The paired thread-probe median was about 0.7 µs. The system timer query returned approximately 0.998 ms throughout the measured configurations, including after release. The measured per-process wake response clearly differed between conditions. This comparison preserved the original sleep/spin loop, so higher-resolution waking could leave more time spent spinning. The higher reported process CPU is part of the measured cost. [Ten timer workers](evidence/sandbox.0-d/timer.json.gz)

The scoped request reproducibly reduced the retained writer service tail as well as wake delay. Counted from entry to the writer, that service interval excludes the initial wait. The result therefore shows a response inside the measured service span under the timer treatment. It leaves the mechanism of that response open. The unpaced result reproduces sizeable tails in a different allocation and scheduling regime without a paced wake deadline. Sandbox.0's 3.25–3.47 ms and AHFF.3A-E's approximately 16 ms remain observations from their original workloads. Their proximity to the new results does not make them another controlled timer comparison.

For default retained service intervals at least 2 ms long, GC intersected 143 of 143 and 134 of 136 intervals. The actual intersection totaled 188.93 of 1,212.32 ms and 171.33 of 1,027.09 ms, about 16–17% of the slow service time. The scoped runs had 197.63 of 451.40 ms and 166.90 of 445.70 ms of overlap, about 38–44%. Maximum traced pauses were 3.29–3.99 ms under default retained pacing and 3.25–3.28 ms under scoped pacing. Median thread cycles in the slow default retained intervals were around 9 million, versus roughly 3.3 million across all steps. CPU work contributed to slow intervals. The pause lengths and cycle evidence leave most of the longest elapsed intervals unattributed. The probes lack scheduler or synchronization stacks, so they cannot distinguish off-CPU wait sources. Background activity included the editor, Windows shell, audio and browser processes. The worker traces retain their process CPU deltas.

## B — Allocation and LOH pressure in the Godot host

Each worker completed 3,600 active steps and publications. Process allocation was 98.22 MiB/s and synchronous writer allocation was 97.59 MiB/s in both. The remaining 0.63 MiB/s is process-wide allocation outside the writer brackets, including host activity and the profiler. The original graphical stress result was about 97.7 MiB/s process-wide. Phase stamps and allocation events carry diagnostic overhead. Use these workers for attribution. [Current-only allocation trace](evidence/sandbox.0-d/B-current-1.json.gz) · [Retained allocation trace](evidence/sandbox.0-d/B-held-1.json.gz)

| Exclusive writer phase | Current only, KiB/update | Eight predecessors, KiB/update |
|---|---:|---:|
| Contributor staging and aggregation | 816.11 | 816.02 |
| Pending authority and undo bookkeeping | 0.06 | 0.13 |
| Other advance, including changed-source staging | 411.90 | 411.90 |
| Publication preparation | 74.06 | 74.07 |
| Hierarchy reconstruction | 360.00 | 360.00 |
| Directory replacement | 2.14 | 2.14 |
| Other reconstruction | 1.64 | 1.64 |
| Validation, composition and visibility | 0.05 | 0.05 |
| Remaining publish bracket | 0.00 | 0.02 |
| **Writer total** | **1,665.97** | **1,665.98** |

Contributor staging contains the copied member dictionaries and cell states. It includes work retained privately through a publication and work that becomes garbage. Hierarchy reconstruction also includes intermediate objects. The structural walk measured 26,384 B of current payload and 237,456 B including eight predecessors. It counts unique structural payload and excludes managed headers. Retention increased the amount still reachable while leaving allocation per update essentially flat.

The runtime emitted 52,061 and 52,180 allocation ticks with object sizes. In each worker, 10,800 writer ticks were classified as LOH. Their interval-byte totals were about 1.65 GB, or 26–27% of all tick interval bytes. Two types accounted for the sampled LOH objects. Entry arrays for `Dictionary<long, FlowDisturbance?>` accounted for 7,200 ticks and about 1.15 GB, with a largest sampled object of 216,328 B. Entry arrays for the touched-cell contributor map accounted for 3,600 ticks and about 0.50 GB, with a largest object of 139,088 B. The established writer source has both of these staging maps. The persistent undo collections also use the source-entry type, so the phase deltas and steady per-step pattern support the staging attribution beyond the type name alone. This listener supplies sampled types and sizes without allocation call stacks. It recorded zero aggregation drops. [Runtime GC event fields](https://learn.microsoft.com/en-us/dotnet/fundamentals/diagnostics/runtime-garbage-collection-events)

LOH allocation pressure is confirmed as a collection trigger. The runtime named LOH allocation as the trigger for 416 of 455 observed gen2 starts in the current-only run and 437 of 455 with eight predecessors. Those were background gen2 starts. The majority of sampled interval volume was on the small object heap. This combination explains why allocation volume and collection triggers convey different information. The evidence establishes a contributor to GC activity and leaves the longest service pauses partly unattributed. [GC reason codes](https://learn.microsoft.com/en-us/dotnet/fundamentals/diagnostics/runtime-garbage-collection-events) · [LOH behavior](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/large-object-heap)

## C — Post-retirement recovery

Each worker used the same writer across a five-second warm-only activation and retirement to establish its baseline, then two 60-second measured activations with equivalent inputs. The measured cycles used natural GC, followed by 12 seconds with sources and observations retired. The full blocking, non-compacting collections ran after that window. All four retirements reached zero sources, active work, represented cells, dynamic owners and held observations. The current structural payload fell from 26,887 B to 527 B of authored backing. In the retained cases, the active window measured 237,767 B across current and held observations.

Managed memory figures are in MiB. The live estimate comes from `GC.GetTotalMemory(false)`. Heap, committed, fragmentation and LOH figures describe the most recently observed collection and can lag the live estimate during the natural window.

| Ownership and cycle | Warmed-retired live | At 12 s live | After collection live | Fragmented at 12 s → collected | Committed after collection | Working set after collection |
|---|---:|---:|---:|---:|---:|---:|
| Current, first | 1.42 | 11.01 | 1.54 | 7.05 → 0.75 | 43.38 | 75.43 |
| Current, second | 1.42 | 11.01 | 1.54 | 7.09 → 0.75 | 43.18 | 73.92 |
| Eight predecessors, first | 1.43 | 11.11 | 1.54 | 0.76 → 0.75 | 17.03 | 47.56 |
| Eight predecessors, second | 1.43 | 6.28 | 1.54 | 2.75 → 0.75 | 24.62 | 55.30 |

No additional collections started between the first and final natural-window samples. The current-only worker observed one more collection across each retirement boundary. After the diagnostic collections, the managed heap was 2.28 MiB, of which 1.61 MiB was LOH and 0.74 MiB was LOH fragmentation. These are close to the warmed baselines of 2.15–2.16 MiB total and 1.61 MiB LOH, with 0.74 MiB LOH fragmentation. The pre-warm live estimate was 0.69–0.70 MiB. Each of the five tracked writer collections grew from zero to a capacity of 1,931 after warming and stayed there across both cycles. Stable retained capacity and reclaimable garbage account for the observed recovery pattern. Committed and process memory reflect different accounting and varied between workers and cycles. The two repeated cycles per worker found no accumulating post-collection live growth within the tested workload and duration. [Current-only recovery](evidence/sandbox.0-d/C-0.json.gz) · [Retained recovery](evidence/sandbox.0-d/C-8.json.gz)

## D — Ordinary replay extraction stalls

All three workers completed the 45-second ordinary replay with 60 edit samples and 90 measured nonempty-region face extractions each. The face counts and neighbor-test counts matched across configurations. Every worker recorded zero GC pauses, zero collections during the steady window and zero trace aggregation drops. Stage A selected the scoped 1 ms pacing control.

| Configuration | Median face loop, ms | Maximum face loop, ms | Face loops ≥1 ms | Maximum summed extraction per edit, ms | Edit-to-draw maximum, ms |
|---|---:|---:|---:|---:|---:|
| Default | 0.0053 | 4.441 | 2 | 4.449 | 5.381 |
| Scoped 1 ms | 0.0053 | 4.455 | 2 | 4.463 | 5.364 |
| Tiered compilation disabled | 0.0015 | 0.0034 | 0 | 0.006 | 5.229 |

The slow seam and doorway loops visited 512 cells each, tested 396 and 684 neighbors, and emitted 71 and 163 faces, respectively. Default and scoped timing reproduced both stalls at the same replay events. Each slow span aligned with a JIT start and method load for `SandboxSurface.Extract` on the extraction thread. The four event pairs were 4.22–4.42 ms apart. The method-load flags encode optimized tier-1 on-stack replacement. The relative event timestamps and stopwatch spans use different clock sources, so the alignment supports attribution without a sub-millisecond breakdown. The four slow spans consumed about 17.9–18.7 million thread cycles. The corresponding regions with tiering disabled used 6,426 and 10,332 cycles. These observations identify foreground JIT work as the main measured contributor to the reproduced stalls. [TraceEvent method-flag decoding](https://github.com/microsoft/perfview/blob/main/src/TraceEvent/Parsers/ClrTraceEventParser.cs) · [.NET on-stack replacement](https://github.com/dotnet/runtime/blob/main/docs/design/features/OsrDetailsAndDebugging.md)

The scoped timer left the mesh stalls effectively unchanged. GC and additional neighbor or face work are ruled out for the four reproduced samples. The bounded trace has no scheduler context switches or CPU stacks, so it does not apportion any remaining descheduling, listener or host costs. The original 14.70 ms Sandbox.0 outlier did not recur, and its cause remains unresolved. The tiering control is a diagnostic result for one worker and one host. [Default mesh trace](evidence/sandbox.0-d/D-default.json.gz) · [Scoped timer mesh trace](evidence/sandbox.0-d/D-pacing-control.json.gz) · [Tiering-disabled mesh trace](evidence/sandbox.0-d/D-tiering-off.json.gz)

## Disposition and verification

The smallest supported optimization experiment is to measure reusing the writer-private `changed` source staging map in `ActiveLocalFlow.Advance`, if separately authorized. Its entry-array allocation pattern is consistent with about 18.3 MiB/s of potentially avoidable LOH allocation at 60 Hz. Treat that as an upper bound from the sampled object sizes because the undo map has the same array type. A control should measure retained high-water capacity, cleanup on normal and exceptional paths, correctly ordered edits and rollback, and isolation from published and undo-owned data. Keep the comparison matched for writer and host tails, allocation and recovery. The replay findings support keeping timer and tiering overrides diagnostic and retaining the current mesher. [Source staging](../src/Spatial.Flow/ActiveLocalFlow.cs#L92) · [Research dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md)

| Diagnostic | Executed | Authorized maximum |
|---|---:|---:|
| A paced | 2 per timer setting and ownership, 8 total | 2 per setting and ownership |
| A unpaced | 1 per ownership, 2 total | 1 per ownership |
| B allocation | 1 per ownership, 2 total | 2 per ownership |
| C recovery | 2 measured cycles and 1 warm-only baseline per ownership | 3 cycles per ownership |
| D ordinary mesh replay | 3 total | 3 total |

No diagnostic result required a replacement. Release solution and Godot builds passed, including optimized Debug for Godot. All 142 Release test groups and the independent occupancy, wind and flow integrations passed. Godot passed 24 headless Sandbox checks, 26 rendered Sandbox checks, the laboratory and the AHFF active-flow verification. The verification ran through the regular runtime entry points with diagnostics disabled. [Release tests](evidence/sandbox.0-d/release-tests.txt) · [Occupancy consumer](evidence/sandbox.0-d/independent-integration.json) · [Wind consumer](evidence/sandbox.0-d/independent-integrated.json) · [Flow consumer](evidence/sandbox.0-d/independent-flow.json) · [Headless Sandbox](evidence/sandbox.0-d/default-sandbox.json) · [Rendered Sandbox](evidence/sandbox.0-d/default-rendered.json) · [Laboratory](evidence/sandbox.0-d/viewer-lab.log) · [AHFF viewer](evidence/sandbox.0-d/viewer-ahff.log)

## Reproduction

Run from the repository root with .NET SDK 11.0.101 and the recorded Godot installation. Use a fresh output directory for a new trial. Run the stages sequentially to keep the host loads separate. Stage D reads stage A to select its pacing control. The runner uses one process per timing condition, Godot replay or ownership recovery worker.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true
foreach ($stage in 'A','B','C','D') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox0D.ps1 -Stage $stage -Output artifacts/sandbox.0-d
}
dotnet run --project tests/Spatial.Tests -c Release --no-build
```
