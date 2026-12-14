# Experiment dispositions

Updated 2026-12-14 for Sandbox.1B-M review after Sandbox.1B acceptance. This note records selected mechanisms that matter to current work. Each disposition applies to the named use or implementation. Checkpoint reports preserve the measurements, configurations and broader experiments. [Development sequence](HANDOFF.md#next-development-sequence)

| Disposition | Meaning |
|---|---|
| Supported | Current provisional consumer path with a documented contract and verification. |
| Experimental | Retained for evaluation, including accepted research foundations with an experimental API. |
| Reference | Kept as a comparison or correctness control. |
| Deferred | Revisit when the stated workload or evidence calls for it. |
| Archived | Frozen revision, report or evidence retained for reproduction and regression checks. |
| Rejected / not selected | The named use was passed over for the measured workload. The underlying idea can still inform another design. |

## Occupancy, publication and wind

| Mechanism | Disposition | Evidence, purpose and trigger |
|---|---|---|
| **Compact** occupancy | Supported | Default provisional profile for sparse heterogeneous authority, localized immutable updates and bounded retained regional queries. Its current backing uses Wide64 compact pages and Hash256. [R1.8](../docs/R1.8.md) |
| Sandbox sparse chunk dictionaries | Reference | Binary terrain controls with immediate or staged copy-on-write mutation. Reuse for terrain-only comparisons. Published reads and edits were generally faster than Compact, with substantially more sparse backing. Reconsider selection only under a defined consumer contract including history, coverage and actual memory limits. [Accepted Sandbox.1B](../docs/Sandbox.1B.md) · [Legacy and corrected hashing](../docs/Sandbox.1B-M.md) |
| Frozen adaptive dictionary | Reference | Known binary storage only. It wins on managed reader bytes in the remote mix and synthetic terrain. Compact wins some clustered densities. Compare a writable variant only if a concrete consumer motivates it. Keep the fixed plane for matched publication and gap proofs. [Sandbox.1B-M](../docs/Sandbox.1B-M.md) |
| **Lean** occupancy | Supported | Sparse brick grid for small or local directed reads and classification. Consult the profile capabilities before requesting retained regional count, copy or presence. [R1.8](../docs/R1.8.md) |
| **Uniform** occupancy | Supported | Grouped overlay authority with packed terminals, exact summaries and Hash256. Supports inherited authority, aligned mixed-depth edits and retained regional queries. [R1.8](../docs/R1.8.md) |
| Flat, Hash64 and rebuilt retained directories | Reference | Preserve flat and smaller partition counts for small, read-heavy, distributed-edit or whole-replacement workloads. Hash256 earned its place for localized publication and retained streams in the selected profiles. Revisit directory choice if sandbox churn, query selectivity, collisions or retention cost changes that trade-off. [R1.7H4](../docs/R1.7H4.md) · [R1.7H5](../docs/R1.7H5.md) |
| Compact upper-path variants, parent-local columns and packed/grouped page experiments | Experimental | Preserve compact read and backing alternatives for workloads where density or dependent reads dominate. Revisit when meshing, enumeration or another measured consumer exposes that pressure, with localized writes and held views included. [R1.7B3](../docs/R1.7B3.md) · [R1.7G2B](../docs/R1.7G2B.md) · [R1.7H5](../docs/R1.7H5.md) |
| Conventional dense, pruned or loose trees, hashes and copy-on-write occupancy controls | Reference | Project-authored comparisons with distinct current-state and retained-view cases. Reuse for parity and ownership-matched comparisons. An independently developed baseline belongs to its own fixed workload comparison. [R1.7H](../docs/R1.7H.md) · [R1.7H5](../docs/R1.7H5.md) |
| Query-driven R2 wind | Supported | Independent source sampling, optional shelter and steering, and bounded prepared observations. Select direct or prepared execution using measured demand and validity. [R2.4](../docs/R2.4.md) · [Wind integration](../docs/Wind-Integration.md) |

## AHFF.2A–3A

| Mechanism | Disposition | Evidence, purpose and trigger |
|---|---|---|
| Explicit and exact compressed local hierarchies | Supported | Explicit remains the default for authored operations. Opt-in compression preserves the same semantics through depth 30 and reduces long sparse routing. Use both as retained-authority controls for active flow. [AHFF.2A](../docs/AHFF.2A.md) · [AHFF.3A](../docs/AHFF.3A.md) |
| Inline singleton and contiguous scan | Experimental | Direct backing reduced live memory, while wider immutable directory entries increased scattered replacement cost. Contiguous iteration helped within busy owners. Revisit for a memory-bound or iteration-heavy consumer with comparable update and history demands. [AHFF.2B](../docs/AHFF.2B.md) |
| Depth-masked lookup as the default point path | Rejected / not selected | The mask reduced probes relative to a scan, while the hierarchies led the tested static tracer replay. Keep the internal implementation as a control. Revisit for a workload where populated-depth skipping and compact backing improve the complete workload. [AHFF.2B](../docs/AHFF.2B.md) |
| Bounded compact encoding | Experimental | The exact 16 B range record saved backing within a four-refinement window. The encoding result has value apart from depth-indexed lookup. Revisit when measured payload or retention justifies an equivalent consumer-specific format. [AHFF.2B](../docs/AHFF.2B.md) |
| Selective active flow with grouped publication | Experimental | Accepted foundation with explicit time, rollback and immutable held observations. Ordinary sandbox activity stayed within the paced service budget. Full 60 Hz activity with eight held views exceeded the writer p99 and blocking pause screens in the host. [AHFF.3A](../docs/AHFF.3A.md) · [Sandbox.0 runtime](../docs/Sandbox.0.md#complete-workload-results) |
| Analytical list, owner-bucketed analytical list and full-source scan | Reference | Bounded known-finite fixtures and complete discovery controls complement validated materialization. The owner bucket cut irrelevant read work and led the measured fully active distributed case. Rebuilding unrelated buckets and retaining their snapshots remained costly. Reconsider an analytical index when consumer query demand, influence relevance and retention costs support it. [AHFF.3A-E crossover](../docs/AHFF.3A-E.md#analytical-and-materialized-crossover) |
| Reduced publication cadence | Experimental | Caller-selected fidelity trade-off. Fourth-step publication introduced trajectory differences in both active-flow screens, with timing benefits dependent on the workload. Apply only where consumer freshness limits and measured complete costs justify it. [AHFF.3A](../docs/AHFF.3A.md#consumer-cost-and-publication-cadence) · [AHFF.3A-E fidelity](../docs/evidence/ahff.3a-e/fidelity.csv) |
| Reuse of writer-private changed-source staging | Supported, deferred | Accepted Sandbox.0-D sampled an upper bound of about 18.3 MiB/s at 60 Hz. The undo map shares the same entry-array type. Revisit for material integrated GC latency, allocation-limited scaling, simultaneous producers compounding pressure or practical deployment constraints on allocation or retained memory. Check high-water capacity, cleanup on success and failure, ordered edits, rollback, isolation and historical ownership. [Sandbox.0-D allocation and disposition](../docs/Sandbox.0-D.md#disposition-and-verification) |
| Simpler single-contributor staging, localized validation, directory repartitioning and compact branching | Deferred | Sandbox.0-D attributed material allocation to contributor staging and hierarchy reconstruction. Revisit individual mechanisms when matched phase evidence and an active consumer justify a specific change. [Sandbox.0-D allocation results](../docs/Sandbox.0-D.md#b--allocation-and-loh-pressure-in-the-godot-host) · [Sandbox.0 host results](../docs/Sandbox.0.md#complete-workload-results) |

## Longer-term work and archives

| Mechanism | Disposition | Evidence, purpose and trigger |
|---|---|---|
| W1 contiguous WSVT occupancy | Reference | One array per mixed region isolates contiguous authority. Sparse resident memory and eight-view managed history exceeded the guardrails. Revisit for a dense, read-heavy named consumer. [WSVT.0 decision](../docs/WSVT.0.md#decision-and-verification) |
| W2 paged WSVT occupancy | Experimental | Retain Compact. W2 improved localized publication and complete mesh preparation, while its fixed T2 configuration missed the primary benefits and Q1 guardrail. Preserve the direct-traversal ablation. Revisit with a named consumer and a fixed end-to-end configuration, or screen the existing implementation on the planned larger Sandbox.1 fixture after authorization. [WSVT.0 decision](../docs/WSVT.0.md#decision-and-verification) |
| W3 sparse WSVT brick table | Deferred | Lean supplies the established sparse-brick control. A new 512-entry regional table needs a specific consumer advantage and a compatible lifetime contract. [WSVT.0 inventory](../docs/WSVT.0.md#source-inventory-and-frozen-comparison) |
| Upward condensation, mixed-resolution evolution and hierarchical arenas | Deferred | Revisit on measurements of stable redundant detail, refinement churn or sustained allocation pressure. Define fidelity and lifetimes before permitting adaptation or backing reuse. [Operating Band proposal](../docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [Arena research](HIERARCHICAL_ARENA_STORAGE.md) |
| Moving-domain transfers, generalized distribution and larger coupled laboratories | Deferred | Revisit with a named consumer, an explicit authority or delivery need, and an isolated proof fixture. [Ideas](IDEAS.md) · [Future research](FUTURE_RESEARCH.md) |
| Frozen checkpoints and raw workers | Archived | Preserve their revisions, fixtures and raw evidence. Re-run targeted controls when semantics, dependencies or comparable performance need verification. [Occupancy report](../docs/R1.8.md) · [Wind corpus](../docs/Wind-Baseline-Corpus.md) · [AHFF.3A evidence](../docs/AHFF.3A.md#verification-and-reproduction) |

Runtime reachability of individual historical variants remains to be inventoried. Before cleanup, trace the supported facade, independently used consumers, viewer, tests and replay tools. Preserve the evidence and a reproducible route to the historical implementation.
