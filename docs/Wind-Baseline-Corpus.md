# Frozen query-driven wind comparison corpus

Use Git tag `r2.4-wind-baseline` for the completed R2 implementation. The frozen predecessor is R2.3 `ef4810071ec9d3568740bce1215ec5ba53072560`. R2.4 leaves an independently usable baseline for a future AHFF campaign. [R2.4 report](R2.4.md) · [Independent implementation guide](Wind-Integration.md) · [AHFF proposal](ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md)

The curated CSV indexes canonical cases by scenario, profile, population and proof checksum. The raw worker archive records exact executable source hashes, SDK, runtime, processor, command manifest, cold and warm windows, processing counters, allocated bytes and peak process working set. Follow the fixture selectors in the table to reproduce a comparison set. [Corpus index](evidence/r2.4/ahff-corpus-index.csv) · [Integrated manifest](../benchmarks/r2.4-integrated.json) · [Raw workers](evidence/r2.4/r2.4-integrated-workers.json.gz)

| Comparison purpose | Fixture and evidence |
|---|---|
| Source cost | `open` and `fixed` cover continuous and discrete, ordinary and prepared wind. R2.0–R2.1 source workers cover constant, procedural and texture cases with fixed backing and quantization controls. [R2.0](R2.0.md) · [R2.1](R2.1.md) |
| Local geometry | `building`, `opening`, and `fixed` cover binary and closest attenuation, horizontal and vertical correction, and sheltered and clear observations. R2.2–R2.3 add explicit unavailable regions, proof limits and the authored doorway and roof cases. [R2.2](R2.2.md) · [R2.3](R2.3.md) |
| Reuse and routing | `coherent4`, `interleaved8`, `smooth-discrete` and `smooth-continuous` distinguish position and direction compatibility. `mixed` exercises height coverage. `broad` combines a localized covered cluster with demand outside the cache |
| Producer changes | `door`, `distant`, `rotate-fast`, and R2.3's `frequent` publication fixture distinguish relevant and irrelevant edits, changing direction and explicit held inputs. [Temporal worker data](evidence/r2.4/temporal-fidelity.csv) |
| Consumer demand and ownership | The main matrix spans 64 to 1,000,000 tracers. `concurrent` gives multiple observers with different depths, time selection and retained publications. [Work, allocation and coverage](evidence/r2.4/work-and-memory.csv) |
| Lifetime resources | `geometry-partitions.json` captures the effect of coarse and fine evidence partitions. The historical heap probe isolates immutable snapshots retained by consumer contexts separately from active mutable buffers. [Partition workers](evidence/r2.4/geometry-partitions.json) · [Historical heap probe](evidence/r2.4/historical-geometry.json) |

Use bit-exact proofs when a candidate implements the same source lookup, logical partition, ray evidence, attenuation or bounded directional rule. A different physical approximation needs a declared reference and error metrics. Compare scope and fidelity at the same observation positions and times. Record unresolved geometry independently of direction and velocity error. Use identical publication histories, retained view counts and required producer update cadence.

Include source construction, capacity and preparation when comparing lifetime cost. Record producer maintenance, mutation-to-observation latency and exact consumer demand separately before comparing complete workload elapsed time. Report CPU and elapsed time separately where readers overlap publication. Retain held-time and current-time measurements as separate comparisons.
