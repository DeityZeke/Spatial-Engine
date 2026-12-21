# Environmental Dynamics

20 December 2026 · Independent research for persistent, spatially evolving, causally realistic game environments. Identify what the model imposes, what emerges and what breaks under changed support. Environmental processes continue while unobserved. Observations, visualization, saves and prepared data must preserve physical support, source time and ownership. Windward and the future voxel/destructible application remain independent consumers. They may use different geometry, storage, construction and presentation.

## Current handoff

[ED.1B.1](../docs/ED.1B.1.md) ready for independent review from environmental-dynamics-1a 4c537e6. [Plan](../docs/ED.1B.1-plan.md) · [Standalone reproduction](../experiments/Environmental.VerticalMomentum/README.md) · [Offline replay](../docs/evidence/ed.1b.1/atmosphere.html) · [Costs](../docs/ED.1B.1-performance.md). ED.0 and ED.1A accepted with their limitations.

* Across 33 matched dry pairs the strongest neutral pulse slowed from 5.29 to 1.58 m/s and peaked later with independent vertical momentum. Stable air limited reach well below two lids. The default horizontal refinement sweep kept cores two cells wide in both formulations. Default projected advancement cost 51% more per simulated hour, rising to 85% more on joint refinement.
* Reversing historical pressure ordering and the gauge nearly reflected the 3D coast pattern. Perturbations advanced symmetry loss. Physical wavelength remains unresolved. Preserve the warning for [future world generation](FUTURE_RESEARCH.md#environmental-history-during-world-generation).
* Stop for review. The narrowest proposed follow-up compares physical mixing against existing donor transport in neutral and stable fixed-power sections. Hold the lid fixed, vary each spacing independently and compare width, timing, impulse, dissipation and heat transport. Revisit boundaries before investing in 3D.

## Earlier checkpoints

[ED.0](../docs/ED.0.md) accepted with fidelity qualifications. Reproducible circulation and phase changes from rest establish feasibility. A shallow closed domain, simplified radiation, diagnosed vertical motion, liquid-only moisture and no drainage limit conclusions. Preserve the original [executable](../experiments/Environmental.Island/) and [replay](../docs/evidence/ed.0/island.html).

[ED.1A](../docs/ED.1A.md) implemented for review from c5a0135. [Plan](../docs/ED.1A-plan.md) · [experiment](../experiments/Environmental.IslandFidelity/README.md) · [replay](../docs/evidence/ed.1a/island.html) · [work attribution](../docs/ED.1A-performance.md).

* Fixed terrain, same lower mesh. Raising the lid 1.8 km moved suspended cloud up 1.78 km. The upper 300 m retained 92–97% over three days. Refinement changed circulation and effective surface coupling. Compare physical depths and separate formation, transport, suspension, recycling and deposition.
* Through 30 continuous days A still warmed and accumulated vapour. West-shore offshore nights emerged on days 16–30. The alternative loss law reduced energy drift without passing the joint screen. Moisture adjustment explains the main wet slowdown. Local storage without drainage and grid-scale vertical peaks preclude quantitative hazard use.
* The 6 km stress run stopped above 50 m/s after 12 h. Keep the failure, the two corrected diagnostics and the separately corrected column table. No grid was selected for weather. No architecture migration or game integration. Stop for independent review.

## Provisional sequence

The owner may consolidate, reorder or reject any proposed stage on evidence. Implementation stops at ED.1B.1.

| Stage | Question |
|---|---|
| ED.0 | Independently evolving island from calm, accepted with qualifications |
| ED.1A | Atmospheric depth, vertical resolution, boundary dependence and long-term balance, accepted with qualifications |
| ED.1B.1 | Independent movement reference, dry coast and ridge, vertical transport and symmetry, in review |
| ED.1B.2 | Stability, mixing, entrainment and boundaries |
| ED.1B.3 | Three-dimensional island movement comparison |
| ED.1C.1 | Sustainable thermal and moisture balance |
| ED.1C.2 | Clouds, precipitation and atmospheric feedback |
| ED.1C.3 | Surface hydrology, drainage and groundwater |
| ED.1D | Regional scalability, pressure alternatives, numerical cost and optimization |
| ED.2 | Local wind, obstructions, wakes, eddies and terrain response |
| ED.3 | Local air, heat, fire, oxygen and smoke interactions |
| ED.4 | Regional and local atmospheres, independent domains and conservative boundary exchange |
| ED.5 | Adaptive detail, persistent activity, long-term scaling and gameplay suitability |

## The Storm and the Hearth

An eventual demonstration follows one weather system. A player sees weather approaching from a distance as regional wind transports cloud and moisture. Terrain changes local conditions. The player feels wind and rain outdoors, enters a shelter and lights a stove. Indoor air warms and smoke follows the airflow out of the chimney. Rain accumulates on terrain, runs into bodies of water and changes streams downstream. Later the player discovers persistent water accumulation and flooded underground caves caused by distant rainfall, including changes during their absence.

Buildings can shelter different channels differently. Player construction can redirect flows. Torches, furnaces, forges and fireplaces supply localized heat. Keep the causal connections inspectable even where a gameplay approximation is appropriate. This is an aspiration, with no authorization for these features in ED.1A. See the [roadmap](FUTURE_RESEARCH.md#environmental-dynamics), [weather](../docs/ENVIRONMENTAL_WEATHER_RESEARCH.md) and [fluid proposals](../docs/ENVIRONMENTAL_FLUID_METHODS.md).
