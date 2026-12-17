# Independent performance comparisons

Future research only. [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md) · [Method](../SpatialLab-Experiment-Method.md) · [Internal layout controls](Consolidation.1C-L.md).

Two questions require different evidence. Can a competing library answer the same questions for less time or memory? What fraction of an observed game workload would a comparable spatial task consume? Only the first supports a direct algorithm ranking.

## Controlled libraries

Freeze deterministic manifests of geometry, seeds, signed coordinate bounds, transformations, operations, query order, edit batches, publications, retained views, expected answers and unsupported cases. Include dense arrays and conventional chunk dictionaries as simple controls. Evaluate OpenVDB and NanoVDB separately, established octrees for occupancy, and dynamic bounding-volume hierarchies for moving bounds and broadphase queries. Record versions, licenses, build flags, precision, host, hardware and thread settings.

Match active topology, background values, unknown coverage, bounds, fidelity, ordered output, early exits, closest-hit proof, mutability and snapshot guarantees before pairing. Keep immutable traversal separate from writable end-to-end comparisons. Charge topology construction, conversion, synchronization, updates, batch publication and retained memory where required. Mark unavailable operations explicitly. Verify independent truth and hashes before timing. Measure native execution, language interoperation and complete calls separately, sweeping batch size. Include cold and warm wall time, CPU, throughput, tails, allocations, live and peak ownership, release, and variation across balanced independent processes with identical duplicate controls.

## Whole games

Use legitimately installed Minecraft Java and Bedrock editions, Teardown, Space Engineers, Valheim and other relevant simulations where permitted. Use supported profiling interfaces, official tools and external OS telemetry. Consider PresentMon, Windows Performance Recorder and Analyzer, performance counters and game-specific profilers. Record observable limits and overhead by repeating a baseline with tracing disabled. Mark unavailable metrics as unknown.

| Matched replay where supported | Contrast |
|---|---|
| Empty world, sparse and dense terrain, village and forest | Fixed camera, route, view distance, visible output and loading state |
| Static voxel structures and progressive destruction | Same initial save, location and edit rate, including settling time |
| Independent grids | Stationary versus translating and rotating at declared population |
| Lighting changes and environmental emitters | Inactive versus active simulation, increasing affected volume |

Pin game version, settings, resolution, cap, mods, save, seed, weather, actor count and host conditions. Separate capped and uncapped FPS and frame-time distributions. Record process CPU time, main-thread and worker utilization, tick rate, simulation speed, private commit, resident working set, GPU activity and VRAM, observable allocations and collections, edit-to-visible delay, moving-grid cost and environmental scaling. Track warm-up, cache, world streaming and stalls separately.

Report raw observations alongside paired increments from repeated matched idle or lower-load runs. Alternate order and preserve scatter and negative deltas. Subtraction estimates marginal cost only under comparable conditions. Caps can conceal work and changes in rendering, physics, gameplay, scheduling, fidelity or simulation speed can move the bottleneck. Never infer a proprietary query time or a library speedup from game FPS. Stop a comparison if the workloads cannot be matched well enough to answer its question.
