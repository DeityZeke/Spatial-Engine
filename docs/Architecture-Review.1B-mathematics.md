# Architecture Review.1B · Naming the same place

[Decision](Architecture-Review.1B.md) · [Executable controls](../experiments/Architecture.1B/Check/Program.cs) · [Results](evidence/architecture.1b/math.txt) · [1A regression](evidence/architecture.1b/contracts.txt)

## Minimum agreement at each seam

| Interaction | Required agreement | Usually supplied once per operation |
|---|---|---|
| Point | Signed components, scale per axis, origin, frame, range and exactness | Frame transform, orientation and physical units |
| Region | Lower included, upper excluded on each axis, valid nonempty extent, cell-edge or centre semantics | Alignment, pitch, interpretation of a partial overlap |
| Direction | Axis permutation, handedness, sign and normalization | Basis and direction convention |
| Velocity | Direction plus speed units, time base, relative motion at the point | Source and destination pose and derivatives at the same time |
| Material word | Region minimum, pitch, orientation, dimensions, bit order, availability and immutable source | Requested order, publication identity, gap policy |
| Observation | Quantity, authority, support, resolution, coverage, fidelity and valid time | Registry instance, volume and structure, binding, lifetime, publication, time and age policy |

These are interaction requirements. A long triple remains 24 bytes when a caller carries the mapping. Domain or volume IDs identify owners. Neither encodes valid support, simulation history, membership or the current frame. Match registry and provider instance, resource and structural revision, then validate the actual publication and clock for current reads. Revisions alone can collide across owners or reloads. Held reads intentionally use the old frame and state. [EF.4A](EF.4A.md), [ports](EF.4B.md) and [EF.4C](EF.4C.md) need these distinctions independently of coordinate choice.

## Numeric results

[Scale](../experiments/Architecture.1B/Math.cs) reduces the positive source and target scales by GCD. The exact affine map is source index × target/source + offset **in integral target ticks**. Wider or fractional origins need separate treatment. Int128 holds the product of two Int64 operands. Apply offset after division, compare the remainder, use the translated quotient's parity for nearest-even ties and narrow only after a range check. Long subtraction of two valid endpoints can overflow. A checked shift alone does not establish representability. Bound the operand before shifting or use checked multiplication as in the ×256 adapter.

20,000 deterministic inputs (seed 17117) each exercised exact, down, up and nearest-even conversion against independently formed BigInteger numerators. 5,308 exact, 9,628 fractional with in-range truncated quotient, 5,064 beyond quotient range. 20,000 overlap and enclosure checks used enumerated points and decimal floor/ceiling. Empty or inverted regions reject. Touching faces do not overlap. A checked endpoint beyond Int64 fails. Use minimum down, exclusive maximum up for enclosure and recheck membership in the source frame. This can add false positives. Exact regions require both endpoints. Signed division toward zero is wrong for unaligned negatives. For a positive power of two use arithmetic shift for floor and low-bit mask for nonnegative remainder. For arbitrary pitch use quotient and remainder with correction when remainder is negative.

| Width | 1,000/m | 1,024/m | 2,048/m | 256,000/m |
|---|---|---|---|---|
| 16, 8, 4, 1, ½, ¼ m | both | both | both | both |
| 125 mm | edge | both | both | both |
| 62.5 or 31.25 mm | restricted | both | both | both |
| 50 mm | both | restricted | restricted | both |
| 1 mm | edge | restricted | restricted | both |
| 1/1,024 m | restricted | edge | both | both |
| 1/2,048 m | restricted | restricted | edge | edge |
| 1/4,096 m or ⅓ m | restricted | restricted | restricted | restricted |
| Approximate positive signed range in metres | 9.22×10¹⁵ | 9.01×10¹⁵ | 4.50×10¹⁵ | 3.60×10¹³ |

For aligned zero origins, “both” means every edge and centre, “edge” means odd tick width and “restricted” means even the first positive edge fails. Specific coordinates may still convert exactly. Require integral transformed origin and width for all edges, even tick width for every centre. At 256,000/m the 1/1,024 m width is 250 ticks, the next is 125, then 62.5. Millimetres can be multiplied by 256 only in [−2⁵⁵, 2⁵⁵−1]. Even this format cannot cover the entire Next ±2⁵¹ range if those cells are metres. An application's own units, e.g. thirds, need a compatible scale or explicit rejection. Keep a rational oracle. A local integer index and context preserve exact remote positions without multiplying the entire world.

* **Drift.** 161 signed mm positions survived 100 exact round trips each. Adding 62.5 mm one hundred times with nearest-even mm rounding ended at 6,200 mm instead of 6,250. Keep authoritative local state or an exact remainder.
* **Precision.** Adding +1/2,048 m then subtracting the global origin first lost the whole offset at the tested positive powers 2¹³ m for float and 2⁴² m for double. At the corresponding negative powers the step toward zero survived for one more exponent. Keeping the offset local preserved it. [Sandbox.1B](Sandbox.1B.md) already measured a 0.03125 m float spacing at 448,008.5 m with 0.01 m motion lost. Integer mask success does not contradict that camera result.
* **Moving room fixture.** Rotate a displacement through +90° before translating a point, omit translation for directions. Subtract frame translation velocity before rotating a relative velocity into the chosen basis. For rotating frames also subtract angular velocity crossed with the lever arm before mapping world velocity to local. Normals need inverse transpose for non-orthogonal transforms. Only rigid planar rotations and the translational velocity case were exercised. A ±2 by ±1 box rotated 45° has both axis half-extents 3/√2. Its integer enclosure spans [−3,3) on each axis. Test corners and expand outward, retaining the oriented test for narrow phase. Stale revision and wrong frame rejected. Ten thousand fresh transforms from local coordinates avoided incremental drift.

## Directional support and observation

The original [lattice proposal](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md), [operating band](SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) and [context encoding](../PROJECT_MEMORY/CONTEXT_DERIVED_ENCODING.md) allow a named region to exist without storage. Core DomainLattice with root exponents (4,0,4) gives 16 × 1 × 16 m at depth zero and 8 × ½ × 8 m next. Depth on a cubic 16 m root changes all axes together. In actual FlowSource.Full, depths (0,4,0) and (4,0,4) instead select slab and 1 × 16 × 1 m column supports. WindField.Evaluate matched direct centre sampling at negative and remote origins. The immediately preceding representable value selected the prior cell. A one-layer exception persisted, and a FlowIndex from the wrong owner was rejected. See [AHFF.2B](AHFF.2B.md).

In a per-axis hierarchy [3,4) × [4,8) × [0,8) has at least two immediate parents. Expand X to [2,4) or Z to [0,16). Both double volume. An extent plus frame suffices to intersect them. It does not select an ancestry. Keep axis schedules and hierarchy keys with the consumer. Explicit extents also cover 750 × 750 × 300 m nonbinary atmospheric cells without forcing them into DomainLattice.

**Observation fixture.** The offset support [−125,0) mm has centre −62.5 mm. The integer representative −62 mm can be exact for a cell-constant statement and still miss a calm sample at −63 mm in a varying source. A 560 mm wide example distinguishes calm, nonzero and outside. This is a synthetic exception using actual Point, Box and Reading. [Region](../src/Spatial.Observations/Region.cs) samples lower edge plus integer half-step. It requires globally aligned whole cells and a source CellMm divisible by the page pitch for exact reuse, including coverage. The source promise and freshness matter even with finer coordinates. The [actual EF.4C](EF.4C.md) tests ran in ordinary verification. Windward's [workshop](Bridge.0A.md) tests require geometric exclusions. A smaller display step cannot repair a missed wall or improve the provider's effective resolution.

**Atmosphere fixture.** Committed [ED.0](ED.0.md) uses a separate slab, 32² columns, six 300 m layers, east/north and ASL in metres with terrain blocking low samples. Its [Frame.Sample](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Observation.cs) requires the exact time. Our independent synthetic fixture uses these dimensions and a one-metre calm patch. At (−1,124.75, 375.1) m with 900 m ground, 150 m AGL reaches layer 3 (13°C and 0.013 synthetic moisture, zero vector). At 150 m ASL that request fails. The patch's eastern edge returns a different vector. No ED solver ran. No atmospheric refinement or performance conclusion follows from this fixture.

## Occupancy word

Define a 4³ interchange word relative to a signed minimum with increasing X, Y, Z, 64 bits of material presence and 64 gap bits, disjoint. Known = complement of gaps, known-empty = complement of their union. A held view or explicit owner/publication key travels alongside groups of words. The contract assumes the same frame, pitch and axis orientation. Reorient coordinates before permuting when these differ. Different pitches need a coverage and reduction policy.

Core internal bit planes run x₀ y₀ z₀ x₁ y₁ z₁ from low to high. Next linear uses x + 4y + 16z. WSVT Known has opposite polarity to Next gaps. [1A](Architecture-Review.1A-contracts.md) reconfirmed 56 differing positions and both unsupported reverse regional stops. A Morton bit number plus one need not be an east neighbour. Decode, apply displacement, validate and re-encode. A linear east step is +1 only inside a row.

The new oracle enumerated octants then children independently of the candidate's masks. Both directions, 64 one-hot occupied and 64 one-hot missing locations, empty, full, all missing and 4,096 random disjoint pairs passed. Overlap and occupied-outside-known rejected. Next offset masks crossing roots, signed ends and retained reads matched expectations. Compare explicit per-bit mapping, 16 KiB byte tables and three fixed plane exchanges. Reorder both words. No hardware-specific path was needed. For linear consumers request native linear where possible. A common external format may simplify a real seam. Internal Core SpatialBlock64 is not a public complete region or availability API.
