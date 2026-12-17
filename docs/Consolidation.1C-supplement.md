# Consolidation.1C | Additional controls within the original limits

The [plan](Consolidation.1C-plan.md) stays frozen. The primary mixed fixture in 6ac541e put a resident chunk at Y 16 every 16 m. It kept the ray inside the bounds but populated **every** intersected coarse region. There was no T2 vs T0 amortization through 4,096 rays per edit. Keep all primary timings and conclusions. They cannot measure the crossover for an actual internal gap.

Before the extra timing runs, freeze this one additional layout. Retain x=0,y=16 and the target at 4096. Move only the other 254 distractors to y=2048 with the same x and z. Use the same edit sites, camera, lookup paths, ratios, models, checks and 1B decision gates, three remaining traversal workers (9/9). One edge edit still extends X. Label the new family sparseMix and report separately. No selection across repeats. Stop even if no crossover appears. Use the same two-sample absolute floors on paired batches as the original protocol, including the 1 µs complete workload threshold.

Two supplementary managed workers in 1d78786 already checked array-size ties over 128 chunks and post-growth capacity over 128 rounds. These are auxiliary observations. No principal thresholds changed. Hysteresis timings were registered eagerly in the original batch and remain diagnostic only because the planned activation condition failed.
