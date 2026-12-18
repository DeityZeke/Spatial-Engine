# 2D · Decision record

[Overview](Consolidation.2D.md) · [Acquisition and topology](Consolidation.2D-Connectivity.md) · [Activity](Consolidation.2D-Activity.md) · [Ownership](Consolidation.2D-Performance.md) · [Principles](Consolidation.2D-Principles.md) · [Proposed selection and 2E](Consolidation.2D-Architecture.md)

1. **What caused the inactive-room performance regression?** *Supported.* An unrelated root occupied the queried partition. Repeated misses took a sorted lookup. A single colliding root reproduced the loss.
2. **How many geometry reads were redundant?** *Supported.* 46,882 of 46,950 in-bounds donor and ceiling calls revisited one of 68 meter positions.
3. **Which geometry acquisition method performed best?** *Supported.* Neighborhood on the 4³ fixture, about 609 µs at 256 shells against 1,678 µs Point.
4. **What was the cost of geometry preparation and invalidation?** *Partially supported.* 51 stencils cost 1,377 reads. Editing and restoring raised the complete run to 678 µs including altered transport. Replacement still visits resident bricks.
5. **Did local acquisition restore inactive-residency independence?** *Supported.* Within the 10% gate at 256 shells, about 1.8% above zero. Other directory populations remain untested.
6. **Which connectivity requires explicit representation?** *Partially supported.* Mixed seams, changing ports and supply need enough explicit information to establish ownership. No proof requires storing every face.
7. **Can regular connectivity be derived efficiently?** *Partially supported.* Regular neighbors are cheap in S3. Hybrid recovered C3 faces but paid significant iterator cost.
8. **Can a local opening avoid complete connection reconstruction?** *Supported.* Patch regenerated 225 of 21,816 faces and copied 21,591.
9. **Can mixed-resolution connection changes remain local?** *Partially supported.* Local per-meter family reconstruction works with coarse checks and global ordering. Arbitrary child edits remain outside the proof.
10. **Which representation has the lowest complete connectivity cost?** *Partially supported.* Prefer Full for predictable general C3 use, Patch for repeated wet edits and Hybrid only as a storage control. No single cost minimum.
11. **Can operation-specific activity eliminate unnecessary work?** *Supported.* Endpoint and fading union saved 65% of application visits without omitting receipts.
12. **Are activity masks preferable to index arrays?** *Partially supported.* Masks need less bookkeeping, with similar sparse isolated timings. No clear overall elapsed win over lists.
13. **At what local activity does dense execution become preferable?** *Inconclusive.* Near parity with masks at 63–64 of 64. Half-full was too early.
14. **Can execution adapt independently of storage?** *Supported.* Four execution modes used unchanged brick storage.
15. **Can uniform dissipation operate directly on condensed volumes?** *Supported.* Yes with compatible deltas, unchanged membership and no source conflict.
16. **How frequently is complete expansion genuinely required?** *Partially supported.* Without transport 512 expansions were avoided. With layer transport 384 of 1,280 remained. A fallback count is no mathematical lower bound.
17. **Can stationary inventory safely avoid processing?** *Partially supported.* Only with proof of no applicable source, loss, flux or dependency change. A steady value may hide through-flow.
18. **How much work comes from negligible numerical concentrations?** *Supported.* At tick 320, 27,739 sealed positions below 1e−6 still participate in exact support.
19. **What happens to sparse performance over long simulation durations?** *Supported.* All 32,768 were wet by tick 112. Sparse occupancy lost its advantage on this bounded trace.
20. **Does an approximate significance policy deserve future study?** *Partially supported.* Only with an explicit error budget. D1 violated local and aggregate limits and delayed first signal.
21. **Can topology be shared across observations?** *Supported.* Immutable brick layout can be shared until membership changes. Geometry and historical values stay pinned.
22. **Can unchanged publication avoid unnecessary allocation?** *Supported.* Repeated identity acquisition allocated zero and took about 17 ns.
23. **What is the complete cost of historical retention?** *Partially supported.* Eight retained readers plus current cost approximately 3.23 MB Copy vs 0.97 MB Pages on localized writes. Churn, reclamation tails and longer lifetimes remain open.
24. **Can local changes publish without complete reconstruction?** *Supported.* Changed pages suffice on stable support. A changed layout rebuilds the map.
25. **What consumer migrations were completed?** *Supported.* Activity gained native Next acquisition, selective application and immutable pages. Historical Smoke gained experimental ordered repair. A separate DLL client exercises Activity.
26. **What historical dependencies remain?** *Supported.* Historical owners still consume Core. Restored C3 streams use research access. The experiment harness still needs historical controls.
27. **Which consumer simplifications transferred successfully?** *Supported.* Local acquisition, unchanged observation reuse and page sharing worked. Ordered repair transferred to the combined workshop.
28. **Which proposed simplifications failed?** *Supported.* Hybrid traversal regressed, the fixed switch lacked support and D1 failed exact equivalence.
29. **Which new abstractions earned their complexity?** *Partially supported.* Local preparation and immutable page ownership justified their cost here. Patch requires recurring edits.
30. **Which old abstractions should be removed or reconsidered?** *Proposed.* Reconsider list conversion, fixed thresholds, redundant reader policies and historical adapters after coverage and dependency review.
31. **Are independent environmental owners still operational?** *Supported.* Isolated clients and optional workshop observations passed. No solver was made mandatory for another.
32. **What fundamental design principles were missing or incomplete?** *Supported.* Independent work dimensions, active interfaces, lifetimes, deferred evolution, discovery, error accounting and presentation needed explicit rules.
33. **Where have those principles been integrated?** *Supported.* Reference 1.16 §§6.2.4–6 and the PDF appendix, with a separate thermal proposal.
34. **Are the maintained design reference and PDF consistent?** *Supported.* Aligned at principle level. The PDF summarizes the reference. Original rendered pages matched.
35. **Which mechanisms are demonstrated and which remain proposals?** *Supported.* See the reconciliation checklist. Tested smoke mechanisms are bounded. Thermal region growth, generic sleep, reservoirs and broader transfer remain proposals.
36. **What is the proposed maintained implementation selection?** *Proposed.* Keep Compact installed, Next preferred ordinary, Uniform specialized, independent Objects and Carrier, optional S2, sparse S3, Fine and C3 retained.
37. **What concrete correctness blockers remain?** *Partially supported.* No known blocker to matched benchmarking. D1 fails exact use. Unsupported mixed child edits, general ventilation in S3 and provider coverage gaps preclude blanket replacement.
38. **Which historical implementations must remain available?** *Supported.* Preserve Compact, Uniform, conventional and experimental comparisons, Fine, C3, frozen 2C, wind, flow, thermal, carrier and smoke references.
39. **Is another implementation research checkpoint genuinely necessary?** *Unsupported.* No evidence requires another major implementation checkpoint before comparison.
40. **Can the project proceed to Consolidation.2E?** *Proposed.* Yes after independent review and authorization. Freeze matched services first. Stop here.

**Outside tested scope** are universal selection, external engine timings, arbitrary historical migration, long-session GC bounds and production readiness. Preserve the [research boundaries](POST_SMOKE_CONSOLIDATION.md).
