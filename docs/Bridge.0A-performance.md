# Windward · Workshop heating cost

[Bridge.0A](Bridge.0A.md) · [Original counters including the full minute](evidence/bridge.0a/timing.txt) · [Three focused follow-ups](evidence/bridge.0a/focus.txt) · [Timing harness](../games/Spatial.PlayableWorld/HeatMetrics.cs)

The two-layer heating arithmetic cost less than a microsecond per displayed frame on average. **Coverage preparation during edits and synchronous saving** produced the largest stalls. The first was corrected and remeasured. The second remains visible.

## Method

Godot 4.7.2 .NET, ordinary local Debug build, Vulkan Forward+, RTX 4070 Ti SUPER, Ryzen 7 7800X3D, 1920×1080. The script disables VSync for both the 60 fps limiter and unlimited (0) diagnostics. This differs from the normal Play launcher. No recording or frame readbacks during timings. Baseline uses this build with the air owner and installation disabled, Survey closed. It is an in-process feature control in a separate launch, without a rebuild of the previous release. Same fixed workshop view. Each diagnostic case has a warm transition then two seconds of elapsed demand. Movement and edits use the existing longer gameplay route pattern. One replay per condition. Do not attribute small differences between individual cases to the simulation.

Pins use independent 100 ms deadlines and a maximum of four pinned readouts. The body row shows the physical character's four positions with a stationary camera. Movement is represented separately in the sustained cases. Combined adds stock, collision, published cells, registrations, air and 16 probes. Survey off, stove off and active rows have no consumers. The held row retains a snapshot. The save row requests F9-equivalent full writes eight times. All rows use ordinary 1× thermal time. The gameplay movie is a separate accelerated run.

## Corrected overlay and bounded follow-ups · 9871dc1

| Run | Scenario | Frames | Median / p95 / p99 ms | Max ms | >25 ms | B/frame | GC 0/1/2 | Steps / pubs | Reads | Support / meshes |
|---|---|---:|---|---:|---:|---:|---|---|---:|---|
| edit0 | active | 1639 | 1.151/1.539/1.583 | 1.76 | 0 | 1 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| edit0 | overlay | 1499 | 1.264/1.648/1.744 | 1.82 | 0 | 39 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| edit0 | slice | 1574 | 1.200/1.583/1.650 | 1.77 | 0 | 36 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| edit0 | edits | 1445 | 1.266/1.651/1.787 | 19.16 | 0 | 2069 | 0/0/0 | 20 / 16 | 112 | 8 / 8 |
| edit0 | hinges | 1478 | 1.266/1.649/1.802 | 6.18 | 0 | 1632 | 0/0/0 | 20 / 16 | 108 | 8 / 8 |
| edit60 | active | 121 | 16.663/16.714/16.730 | 16.75 | 0 | 18 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| edit60 | overlay | 121 | 16.675/16.802/16.901 | 16.94 | 0 | 490 | 0/0/0 | 20 / 10 | 22 | 0 / 0 |
| edit60 | slice | 121 | 16.671/16.755/16.769 | 16.81 | 0 | 469 | 0/0/0 | 21 / 10 | 20 | 0 / 0 |
| edit60 | edits | 121 | 16.666/17.970/18.626 | 18.87 | 0 | 24713 | 0/0/0 | 20 / 16 | 112 | 8 / 8 |
| edit60 | hinges | 121 | 16.651/17.997/18.150 | 18.21 | 0 | 19946 | 0/0/0 | 20 / 16 | 112 | 8 / 8 |
| short | sustained | 898 | 16.610/18.249/19.728 | 91.04 | 3 | 33170 | 0/0/0 | 150 / 80 | 2528 | 10 / 10 |

First activation of the 3D volume fell from 70.40 ms to 2.81 ms at 60 Hz. A panel removal or undo formerly repeated a full solids search at every patch centre. Project each solid onto the plane once, then check local coordinates for covered patch centres only. Mask verification compares each patch with the unaccelerated public read on all three views. No persistent geometry index. Numerical publication alone updates two material colours using the same mesh.

At 60 Hz panel edit p99 changed from 78.62 to 18.63 ms and door/window p99 from 78.30 to 18.15 ms. With eight panel edits the corrected median edit through compatible access was 11.86 ms. This includes construction. Triggered Survey observation through frame submission p99 was 8.37 ms. The phases overlap with frame timings and should not be added to them. In unlimited mode the **maximum** panel frame changed from 78.32 to 19.16 ms. The eight edit frames occupied less than 1% of the unlimited run, so p99 alone missed the original problem.

In the separate 15 s movement check the character covered 18.2 m with ten edits. Three slow frames coincided with saves at 1.066, 7.079 and 13.079 seconds. The 91.04 ms frame included 9.22 ms construction writing, 42.56 ms inspection work excluding air staging and 19.96 ms air staging. Later saves coincided with 39.33 and 40.88 ms frames. No collections occurred during that run. First-use serialization, filesystem and replacement overhead are plausible contributors. Attribution does not establish the cause of the older PW.0C.1 outlier. No extra stall campaigns or background writers.

## Original matrix · 44e9b52

These rows preserve the expensive original mask. The full 60 seconds were measured **before** its correction. The shorter check cannot establish final minute-long tail behavior.

| Run | Scenario | Frames | Median / p95 / p99 ms | Max ms | >25 ms | B/frame | GC 0/1/2 | Steps / pubs | Reads | Support / meshes |
|---|---|---:|---|---:|---:|---:|---|---|---:|---|
| base0 | baseline | 1686 | 1.124/1.495/1.635 | 1.73 | 0 | 0 | 0/0/0 | 0 / 0 | 0 | 0 / 0 |
| base60 | baseline | 121 | 16.667/16.688/16.726 | 16.79 | 0 | 0 | 0/0/0 | 0 / 0 | 0 | 0 / 0 |
| metrics0 | off | 1674 | 1.129/1.508/1.555 | 1.73 | 0 | 1 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics0 | active | 1643 | 1.150/1.536/1.563 | 1.71 | 0 | 1 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics0 | overlay | 1494 | 1.268/1.649/1.693 | 1.92 | 0 | 39 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| metrics0 | slice | 1575 | 1.201/1.582/1.620 | 1.80 | 0 | 36 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| metrics0 | body | 1595 | 1.185/1.568/1.602 | 1.87 | 0 | 79 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics0 | pins4 | 1492 | 1.268/1.654/1.766 | 2.27 | 0 | 482 | 0/0/0 | 20 / 10 | 104 | 0 / 0 |
| metrics0 | pins16 | 1491 | 1.270/1.655/1.713 | 2.02 | 0 | 93 | 0/0/0 | 20 / 10 | 340 | 0 / 0 |
| metrics0 | pins64 | 1476 | 1.280/1.667/1.734 | 2.34 | 0 | 97 | 0/0/0 | 20 / 10 | 1300 | 0 / 0 |
| metrics0 | pins256 | 1421 | 1.316/1.708/2.462 | 2.94 | 0 | 115 | 0/0/0 | 20 / 10 | 5140 | 0 / 0 |
| metrics0 | history | 1472 | 1.278/1.670/1.827 | 2.38 | 0 | 202 | 0/0/0 | 19 / 9 | 230 | 0 / 0 |
| metrics0 | combined | 1128 | 1.685/2.078/2.214 | 2.46 | 0 | 240 | 0/0/0 | 20 / 10 | 340 | 0 / 0 |
| metrics0 | edits | 1092 | 1.265/1.650/1.816 | 78.32 | 8 | 2205 | 0/0/0 | 20 / 16 | 104 | 8 / 8 |
| metrics0 | hinges | 1120 | 1.265/1.647/1.837 | 66.26 | 8 | 2154 | 0/0/0 | 20 / 16 | 112 | 8 / 8 |
| metrics0 | outside | 1496 | 1.265/1.649/1.686 | 1.86 | 0 | 80 | 0/0/0 | 20 / 10 | 100 | 0 / 0 |
| metrics0 | held | 1483 | 1.272/1.662/1.826 | 2.38 | 0 | 158 | 0/0/0 | 20 / 10 | 167 | 0 / 0 |
| metrics0 | save | 1359 | 1.267/1.648/1.694 | 72.54 | 1 | 1964 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| metrics60 | off | 121 | 16.663/16.708/16.725 | 16.80 | 0 | 18 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics60 | active | 121 | 16.662/16.721/16.735 | 16.74 | 0 | 18 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics60 | overlay | 121 | 16.667/16.771/16.880 | 16.92 | 0 | 458 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| metrics60 | slice | 121 | 16.676/16.806/16.944 | 16.96 | 0 | 469 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| metrics60 | body | 121 | 16.671/16.825/16.858 | 16.93 | 0 | 1044 | 0/0/0 | 20 / 10 | 0 | 0 / 0 |
| metrics60 | pins4 | 121 | 16.660/16.843/16.948 | 16.98 | 0 | 1038 | 0/0/0 | 20 / 10 | 100 | 0 / 0 |
| metrics60 | pins16 | 121 | 16.672/16.944/17.060 | 17.10 | 0 | 1155 | 0/0/0 | 20 / 10 | 358 | 0 / 0 |
| metrics60 | pins64 | 121 | 16.661/17.094/17.207 | 17.21 | 0 | 1188 | 0/0/0 | 20 / 10 | 1366 | 0 / 0 |
| metrics60 | pins256 | 121 | 16.677/17.867/18.023 | 18.07 | 0 | 1356 | 0/0/0 | 20 / 10 | 5398 | 0 / 0 |
| metrics60 | history | 121 | 16.669/17.264/17.352 | 17.36 | 0 | 2457 | 0/0/0 | 21 / 10 | 230 | 0 / 0 |
| metrics60 | combined | 121 | 16.672/16.915/17.054 | 17.06 | 0 | 2241 | 0/0/0 | 20 / 10 | 356 | 0 / 0 |
| metrics60 | edits | 106 | 16.646/77.910/78.621 | 79.98 | 8 | 22834 | 0/0/0 | 20 / 16 | 108 | 8 / 8 |
| metrics60 | hinges | 107 | 16.647/77.906/78.300 | 78.31 | 8 | 22557 | 0/0/0 | 20 / 16 | 108 | 8 / 8 |
| metrics60 | outside | 121 | 16.669/16.807/16.828 | 16.85 | 0 | 998 | 0/0/0 | 20 / 10 | 104 | 0 / 0 |
| metrics60 | held | 121 | 16.659/17.223/17.464 | 17.57 | 0 | 1941 | 0/0/0 | 20 / 10 | 167 | 0 / 0 |
| metrics60 | save | 118 | 16.651/16.800/23.702 | 74.66 | 1 | 22505 | 0/0/0 | 20 / 10 | 20 | 0 / 0 |
| sustained | sustained | 3502 | 16.597/18.345/79.162 | 90.53 | 50 | 33974 | 3/3/2 | 600 / 320 | 10192 | 40 / 40 |

In the original minute the character travelled 72.6 m, 40 structural edits triggered 40 support changes, and 600 steps generated 320 publications including edit-triggered and coincident publications. The 50 frames above 25 ms reflect recurring edits and saves. The peak was 90.53 ms. Stable heating alone required zero structural publications. The active closed case measured 0.213 µs advancement and 0.369 µs publication per displayed frame at 60 Hz. Clock and rendering costs outside those sections are included in frame intervals.

## Reading the detailed logs

Each FRAME record includes frame time distribution in milliseconds, allocation traffic on the game thread per frame, process GC counts and managed heap at the end of the case. Heap is a snapshot including unrelated game state. Timing fields ending in Us are wall microseconds per displayed frame except firstMeshUs, the initial synchronous preparation plus submission. Counters are differences over the measurement window. The trigger harness makes one changed registry publication per successful edit and also records the registry revision delta. Revision deltas can be larger than publication counts. Repeated validation uses known membership. Resolution counts represent reacquisition after a changed reference. The direct geometry predicate is included in readUs. Probe timing includes ordinary occupancy, registrations and thermal reads. UI timing includes typography, aim and player observations. Submit timing covers CPU mesh or material assignments. drawnMs is Survey sample start to FramePostDraw, a submission proxy without presentation scanout. Edit latency extends to the first compatible acquisition immediately after the edit. The save timer includes air staging. These are nested diagnostics.

The [locality check](evidence/bridge.0a/checks.txt) keeps one applicable room and adds unrelated registrations then a 1,000× wider enclosing box. The linear scan grew from roughly 0.3 to 9.5 µs. Known validation remained below 0.3 µs and retained reads around 2 µs. No support rebuilds occurred. Existing Survey regression checks also repeat local construction sampling with 38 and 1,000 pieces at two offsets. They are separate from the thermal registration test. No claim of end-to-end independence from unrelated construction or broad contributor maintenance.
