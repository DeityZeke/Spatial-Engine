# WSVT.0 — Wide Storage with Virtual Traversal

## Source inventory and frozen comparison

The experiment starts at `d6c0e5c272c18cb4cd1b438bd68b5e3277336e10` and uses accepted Sandbox.0 revision `06630e90df379be740785ed5949cd8c54f4e9268`. The research specification and fixture manifest fix the workload, decision thresholds and early stop. [WSVT specification](SPATIALLAB_WSVT_RESEARCH_SPEC.md) · [Fixture manifest](../benchmarks/wsvt.0.json)

| Existing path | What it supplies |
|---|---|
| `TreePage` and public Compact | Immutable rank-packed two-level pages, stable-membership payload copies, partial region enumeration and proof-aware queries. Use as the primary comparator. W2 tests fixed arithmetic slots and independent 16³ replacements. |
| `SparseBrickGrid` and public Lean | Sparse immutable shards of 4³ authority words, whole-brick unavailable coverage and directed traversal. This covers the sparse terminal question without creating W3's 512-entry per-region reference table. W3 is omitted. |
| `BatchedUniformBrickGrid` and public Uniform | Exact homogeneous native regions, inherited exceptions and local grouped replacement. Use for uniform-region controls. |
| `RootPartitioning`, `PartitionedRootDirectory`, `CellRayStepper`, `BlockRayTraversal` | Hash256 replacement, signed DDA in original ray coordinates, and exact 4³ resolution. W1 and W2 reuse these mechanisms. The frozen primary path uses region DDA for discovery; long gaps charge each directory probe. |
| `SandboxWorld` and `SandboxTerrain` | Existing seed, dirty seam rules, regional queries, hazard-aware halo and exposed faces. Keep the 8³ processing granularity and compare the same output. |

Match signed known-empty background, exact binary occupancy, aligned 4³ unavailable replacements and retained immutable views. WSVT also tests its per-bit coverage internally. Native replacement is limited to aligned WSVT granularity; the existing Uniform profile remains the control for arbitrary inherited authority. Bounded output is a representation-dependent occupied prefix. Compare complete sets or prefix validity as applicable. Lean's full regional extraction is unavailable. Use the section 14 guardrails against Compact, including the A1/A2 publication check in both ownership modes.
