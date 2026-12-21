# Windward · Cost of the first Dynamics integration

**Frame pacing held up. The first autosave got slower.** In three matched minutes, median frame time barely moved. Candidate p99 ranged from 19.66 to 20.04 ms. Every run still had a noticeable first save. There is no evidence here for a general speedup.

[Preregistered plan](PWED.0A-plan.md) · [All 80 rows including separate caps and phases](evidence/pwed.0a/frames.csv) · [Before with event log](evidence/pwed.0a/before.txt) · [After with event log](evidence/pwed.0a/after.txt) · [Startup and exchange](evidence/pwed.0a/cost.txt)

## Matched minute routes

Fresh exports of 6593d58 then 0947824. Same 357 pieces, Vulkan Forward+, 1920 × 1080, VSync off and 60 fps limiter. Godot 4.7.2 .NET Debug on Windows, SDK 11.0.101, Ryzen 7 7800X3D and RTX 4070 Ti SUPER. Default deployed tiering and PGO settings, no JIT overrides or capture. Each repeated route walks 72.3–72.7 m, cycles doors, panel removal and undo 40 times, uses 16 probes at 100 ms and four pins, material, cell, region, collision and air overlays and ten synchronous autosaves. Movement uses elapsed time. Counts can vary by frame phase.

| Run | Frames | Median / p95 / p99 ms | Max ms | >25 / >50 | B/frame | Heap B | Reads / probe samples | Save µs/frame |
|---|---:|---|---:|---:|---:|---:|---:|---:|
| Before 1 | 3598 | 16.650 / 18.708 / 19.793 | 92.16 | 10 / 1 | 32874 | 72416608 | 10240 / 9600 | 78.55 |
| Before 2 | 3598 | 16.676 / 18.656 / 19.752 | 91.54 | 11 / 2 | 33153 | 32209488 | 10240 / 9600 | 73.81 |
| Before 3 | 3598 | 16.651 / 18.664 / 19.634 | 89.57 | 11 / 1 | 33365 | 31833208 | 10240 / 9600 | 74.12 |
| After 1 | 3597 | 16.652 / 18.676 / 19.659 | 101.40 | 10 / 1 | 33727 | 75952064 | 10260 / 9600 | 69.51 |
| After 2 | 3597 | 16.651 / 18.779 / 20.040 | 102.06 | 10 / 1 | 33557 | 75521408 | 10244 / 9584 | 66.98 |
| After 3 | 3597 | 16.640 / 18.750 / 19.710 | 100.21 | 11 / 1 | 34000 | 35051992 | 10250 / 9584 | 68.26 |

All runs recorded 600 numerical steps, 40 support rebuilds, registry revision delta 200 and GC 3/3/2. Publication rose from 320 to 340 because edit publications now leave the regular 300 deadlines intact. The candidate adds 3597 vane samples. Additional allocation was 404–853 B/frame by run. Heap is an unforced sample including garbage, sensitive to collection timing. Neither that sample nor per-thread allocation B/frame measures native residency. Each marker retains at most 24 spatial and 240 thermal readings. The live observer replaces its binding, with one optional held air observation. No long-term retention claim.

Save cost averaged over the whole route fell in all three pairs while worst frames grew 9.24–10.64 ms. First frames with saves included roughly 20.5–20.8 ms of historical air work versus 28.1–28.3 ms for the new journal excluding construction. Inspection still cost 45–47 ms on the first candidate save. The first use includes serialization and storage overhead. The measurements cannot isolate JIT from storage latency. Old run 2 also crossed 50 ms at 49.126 s. No new recurring >50 ms class appeared. A player can still feel the hitch.

The new journal's capture of the value record rounded to 0.000 µs/frame, binary and manifest serialization including hashing took 7.54–7.60 µs/frame, writes including flush and rename 29.32–31.51 µs/frame. Inspection is separate. These are subdivisions of inclusive save time. Never sum them with saveUs. AirSaveUs is the residual journal path excluding construction encoding and construction I/O. Old instrumentation grouped staging, construction and inspection differently. The pinned old build has no finer phase split. Historical >50 counts use logged events for minutes and max plus >25 for short rows.

## Uncapped workshop

Single two-second windows after warm transitions. Use these to see small differences obscured by the frame limiter. No replication or randomized launch order here. The game now samples wind and renders a courtyard vane. Active thermal only separates that addition. The old game had no corresponding ED wind.

| Scenario | Before median / p99 ms | After median / p99 ms |
|---|---|---|
| Spatial only | 1.142 / 2.268 | 1.145 / 2.218 |
| Wind only | — | 1.142 / 2.274 |
| Heating alone | 1.163 / 2.229 | 1.163 / 2.263 |
| Active game | 1.163 / 2.229 | 1.171 / 2.247 |
| Overlay | 1.282 / 2.487 | 1.289 / 2.401 |
| 256 probes | 1.340 / 2.643 | 1.349 / 2.817 |
| All overlays | 1.788 / 2.864 | 1.812 / 2.819 |
| Panel edits | 1.284 / 2.509 | 1.283 / 2.442 |
| Eight full saves | 1.279 / 2.367 | 1.284 / 2.416 |

At 256 probes both made 5120 samples. Max rose from 3.80 to 10.08 ms. The 60 cap p99 was 18.054 vs 18.152 ms. Full-save maxima rose from 67.73 to 76.81 ms uncapped and 75.49 to 85.70 ms capped. Per-frame advance time increased (active uncapped 0.072 to 0.437 µs). This includes client clock and state management with different timer boundaries. The CSV also records publication, support, verification, probes, UI, mesh, submission and draw delays. These timers overlap. A draw delay includes scheduling. Old blank columns and omitted owners indicate unavailable counters. Spatial-only and wind-only launches omit heat. Heat-only records zero vane, observation and probe requests.

Fresh-process startup through the first DISPLAY log after import took 1291 vs 1305 ms. One launch each, 10 ms polling and redirection overhead, no cold disk reset. This measures arrival at the route, before measuring frame windows.

## Isolated midpoint cost

[CompareExchange](../tests/Windward.Replay/CompareExchange.ps1) builds just the historical and current source in an isolated Release executable. Each batch constructs 32 owners and performs 36,000 × 100 ms updates per owner under the matched hour. This includes the old internal clock and new per-step validation. It excludes scene management and publication. Whole final balance records matched. Allocations per batch fell from 7680 to 1792 bytes (240 to 56 per history).

Default historical batches took 114.75, 15.76 and 15.73 ns per interval, compared with 17.27, 17.02 and 16.63 ns. The first historical batch was an outlier despite warmup. One targeted rerun of the same binary with `$env:DOTNET_TieredCompilation='0'` and `dotnet artifacts/pwed0a/exchange/bin/Release/net11.0/Compare.dll` gave 20.78–21.66 vs 22.82–23.48 ns. This supports a small recurring cost increase. It does not establish the cause of the first result. Retain the new operation for independent forcing, bounded inputs and ownership.

The six files remaining after each minute, including backups and inspection metadata, totalled 148786–148787 bytes before and 148513–148515 after. The inspection pair dominates both sets. See [sizes by run](evidence/pwed.0a/cost.txt).

## Historical limits

[PW.0C.1](PW.0C.1.md#sustained-gameplay) covered 72.8 m and 40 edits in 60 s with 1920 half-second samples and three pins. Its median / p95 / p99 was 16.671 / 18.766 / 19.441 ms, max 95.57 ms, 10 / 1 slow frames and 112.36 MiB allocated. Same general cadence, lighter demand and different observation work. [Bridge.0A](Bridge.0A-performance.md) before mask optimization recorded 3502 frames, p99 79.162 ms and 50 frames above 25 ms. Its corrected **15 seconds** had p99 19.728 ms, max 91.04 ms, ten edits and no collections. Neither is a matched estimate of the effect of this migration. The three new before minutes use the corrected historical code. No extrapolation from regional dynamics, transport or pressure workloads.
