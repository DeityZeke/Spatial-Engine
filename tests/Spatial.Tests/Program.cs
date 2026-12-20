using SpatialLab;

var tests = new (string Name, Action Run)[]
{
    ("Ray recording preserves profile, history, regional reads and cast reporting", RecordingTests.Profiles),
    ("Portable two-layer air balance, clocks and restart", AirTests.Balance),
    ("Volume ownership, independent channel and structural revisions, retained metadata", VolumeTests.Lifecycle),
    ("Volume signed seams, overlaps, truncation and shared geometry edits", VolumeTests.Discovery),
    ("Volume restore, stale identity, validation and revision exhaustion", VolumeTests.Restore),
    ("Volume discovery against independent randomized membership histories", VolumeTests.Randomized),
    ("Volume metadata remains coherent across concurrent acquisition", VolumeTests.Concurrent),
    ("Endpoint identities, foreign histories, parallel links and removal", ConnectivityTests.Lifetime),
    ("Port and channel permissions, opposing paths and retained closures", ConnectivityTests.Permissions),
    ("Broad bounds, externally verified apertures and channel coverage", ConnectivityTests.Geometry),
    ("Connection inventory, external provider, bridge and alternate routes", ConnectivityTests.Ownership),
    ("Topology archive, invalid references and original format", ConnectivityTests.Persistence),
    ("Randomized staged topology versus global scan", ConnectivityTests.Randomized),
    ("Atomic endpoint replacement with concurrent readers", ConnectivityTests.Concurrent),
    ("Patch unit-face oracle, tangential variation, directions, insulation and limits", ThermalTests.PatchSeams),
    ("Patch split, material transfer, deferred and successful merge, interrupted history", ThermalTests.PatchTransitions),
    ("Patch signed addressing, averages, local changes, gaps and full fallback", ThermalTests.PatchLocality),
    ("Patch structural wall, narrow openings and integrated transfer", ThermalTests.PatchWall),
    ("Patch source, common steps, profiles and representative coefficients", ThermalTests.PatchSource),
    ("Patch sustained mixed edits, source overlap, independent cadence and population", ThermalTests.PatchHistory),
    ("Material mapping, aligned solids, mixed and unavailable coverage", ThermalTests.Mapping),
    ("Material exchange, heterogeneous stability, exponential and equilibrium", ThermalTests.Pair),
    ("Thermal partition, door width, offset and reclosure", ThermalTests.Doors),
    ("Thermal geometry ledger, coherence and retained capacities", ThermalTests.Binding),
    ("Thermal sustained independent geometry and source ledger", ThermalTests.Transfers),
    ("Thermal matched source support, resolution and physical coefficients", ThermalTests.Localized),
    ("Thermal two-cell exponential, discrete solution, refinement and equilibrium", ThermalTests.Analytical),
    ("Thermal persistent, moved, overlapping, adjusted and removed sources", ThermalTests.Sources),
    ("Thermal decimal gather and partial volume averages", ThermalTests.Independent),
    ("Thermal monotonicity, symmetry, bounds and sustained conservation", ThermalTests.Stability),
    ("Thermal matched physical mode at three resolutions", ThermalTests.Resolution),
    ("Thermal independent cadences, private advances and interrupted batches", ThermalTests.Publication),
    ("Thermal signed boundaries, invalid requests and source contracts", ThermalTests.Invalid),
    ("Responsive flow interrupted doorway batches and retained dependencies", ResponsiveTests.Door),
    ("Responsive binary proof, uncertain fallback and closest candidate behind gap", ResponsiveTests.Coverage),
    ("Responsive upstream direction, signed boundaries and arbitrary edits", ResponsiveTests.Geometry),
    ("Responsive independent clocks and failed publication rollback", ResponsiveTests.Cadence),
    ("Sandbox storage thresholds, exact densities, brick coverage and signed reads", StorageTests.Adaptive),
    ("Sandbox extended residency preserves remote content, bounds and terrain features", StorageTests.Fixtures),
    ("Sandbox original and mixed partitions preserve isolation, rollback, gaps and removal", StorageTests.Partitions),
    ("Expanded signed chunks, closest proofs and faces match independent bounded truth", ExpandedTests.Local),
    ("Expanded lanes, remote edits, historical isolation and teleportation agree", ExpandedTests.Distant),
    ("Published dictionary rollback, gap proofs and unchanged sharing", ExpandedTests.Publication),
    ("Every populated expanded region and shuffled closest hit matches independent truth", ExpandedTests.Distributed),
    ("Sandbox demand and face identities match exhaustive discovery across navigation and reversals", SandboxDemandTests.Movement),
    ("Sandbox edits reconcile face neighbors, remote publications and simultaneous transitions", SandboxDemandTests.Edits),
    ("Sandbox enclosed regions and unavailable neighbors preserve exact exposed faces", SandboxDemandTests.Coverage),
    ("Sandbox local discovery stays bounded across extent, residency and teleport distance", SandboxDemandTests.Scaling),
    ("WSVT arithmetic slots, authority transitions, bounded reads and historical sharing", WsvtTests.Authority),
    ("WSVT direct, brick and summary rays agree with the independent geometric oracle", WsvtTests.Rays),
    ("WSVT publishes coherent observations to independent concurrent readers", WsvtTests.Concurrent),
    ("Sandbox exposes the same face identities across signed WSVT render, page and region seams", WsvtTests.MeshSeams),
    ("Prevailing flow supports every axis mask, signed anisotropic full references, and finite composition", PrevailingFlowTests.AxesAndReference),
    ("Flow ownership is implicit through depth 30 and bounds every future residual address", PrevailingFlowTests.OwnershipAndBounds),
    ("Weighted, signed, sign-only and packed flow encodings preserve their numerical contracts", PrevailingFlowTests.Encoding),
    ("Immutable prevailing sources preserve bulk order, bound contextual indices and independent readers", PrevailingFlowTests.BulkAndReaders),
    ("Local flow composes inherited deltas, absolute overrides and explicit calm in depth order", LocalFlowTests.Precedence),
    ("Local flow replacement and bounded sampling preserve old views and reject incompatible partitions", LocalFlowTests.ReplacementAndSampling),
    ("Local flow enforces Float3 rounding, finite composition and signed depth-30 coverage", LocalFlowTests.NumericsAndDeepAddressing),
    ("Randomized local flow edits and held views match an independent exact spatial oracle", LocalFlowTests.Randomized),
    ("Concurrent local flow readers retain their view and ownership during serialized replacement", LocalFlowTests.Concurrent),
    ("Compressed local flow preserves precedence, floating-point edge cases and bounded sampling", LocalFlowCompressionTests.Contracts),
    ("Compressed paths split and recompress across signed depths with equivalent diagnostic traces", LocalFlowCompressionTests.Transitions),
    ("Compressed local flow matches the independent edit oracle and future-edit sequences", LocalFlowCompressionTests.Randomized),
    ("Compressed local views support concurrent readers and release retired history", LocalFlowCompressionTests.ReadersAndLifetime),
    ("Direct flow records preserve authored precedence, compact bounds and populated depth masks", DirectFlowTests.Contracts),
    ("Direct flow randomized edits, historical masks and iteration agree with the independent list oracle", DirectFlowTests.Randomized),
    ("Direct flow preserves signed extremes, Float32 boundaries and atomic validation", DirectFlowTests.Extremes),
    ("Active local flow stages overlap, movement, exact retirement and independent sampling", ActiveFlowTests.Contracts),
    ("Active flow rolls back invalid transitions and checks joint depth-30 velocity", ActiveFlowTests.FailedUpdates),
    ("Active flow replay matches independent list histories at different resolutions", ActiveFlowTests.Replay),
    ("Concurrent active flow readers acquire one coherent observation across owners", ActiveFlowTests.Readers),
    ("Wind wraps half-open seams and refreshes correctly on extreme simulation clocks", WindIntegrationTests.SeamAndCadence),
    ("Directional clearance is unresolved beyond the supported lattice while occupied witnesses survive", WindIntegrationTests.DomainLimitedProbes),
    ("Failed wind preparations preserve explicit binding and partial fill contracts", WindIntegrationTests.BindingFailure),
    ("Exact per-cell wind direction reuse validates time, source, coverage and publication", WindIntegrationTests.VaryingDirection),
    ("Directional wind preserves symmetry, bounded speed, recovery, calm and disabled paths", WindDirectionalTests.EdgesAndRecovery),
    ("Local paths respond to published doors, roofs, vertical clearance and blocked routes", WindDirectionalTests.OpeningsAndVertical),
    ("Directional probes preserve unresolved, signed, half-open and anisotropic occupancy evidence", WindDirectionalTests.EvidenceAndCoordinates),
    ("Directional preparation matches exact variable-wind trajectories and retained independent consumers", WindDirectionalTests.PreparationAndHistory),
    ("Shelter preserves physical upstream distances, height, anisotropy and signed face ownership", WindShelterTests.Geometry),
    ("Shelter retains occupied, closest, missing and unresolved occupancy proofs", WindShelterTests.Proofs),
    ("Prepared shelter preserves direction, height, query dependencies and historical door publications", WindShelterTests.PreparationAndHistory),
    ("Sheltered particles maintain complete exact trajectories and independent historical readers", WindShelterTests.Consumer),
    ("Direct and prepared quantizers preserve signed lattice parity at every logical depth", WindPreparationTests.Quantization),
    ("Wind regional reuse preserves context, coverage, packed velocity and bounded capacity", WindPreparationTests.Regions),
    ("Independent cadence gives coherent held times, jumps, pause and refresh", WindPreparationTests.Cadence),
    ("Independent prepared consumers and exact particle strategies preserve complete state", WindPreparationTests.Particles),
    ("Wind sources preserve velocity, authored texture interpolation and periodic drift", WindTests.Sources),
    ("Wind evaluation depth preserves backing and signed anisotropic address semantics", WindTests.Granularity),
    ("Wind bulk reads are bounded and concurrent over retained configurations", WindTests.BulkAndReaders),
    ("Wind advection preserves analytical displacement, wrap and deterministic initialization", WindTests.Particles),
    ("Recursive parent columns preserve occupancy, proofs, and immutable backing", ParentColumnTests.Kernel),
    ("Field-aware masks, traversal traces and singleton residency transitions", ParentColumnTests.Refinements),
    ("Prepared numeric leaves preserve layout, chronology, and dependency identity", ParentColumnTests.Prepared),
    ("Finite position and half-open ownership", LatticeTests.BoundaryOwnership),
    ("Integer lattice round trips", LatticeTests.RoundTrips),
    ("Parent and child geometry", LatticeTests.Hierarchy),
    ("Anisotropic physical size rounding", LatticeTests.PhysicalSize),
    ("Coordinate and index limits", LatticeTests.Limits),
    ("All 64 occupancy indices and edits", BlockTests.AllIndices),
    ("Virtual octant classification", BlockTests.VirtualOctants),
    ("Deterministic kickoff fixture", BlockTests.Fixture),
    ("Analytical voxel ray ownership and ordering", VoxelRayTests.Analytical),
    ("Exhaustive discrete ray parity", VoxelRayTests.Exhaustive),
    ("Seeded randomized ray parity", VoxelRayTests.Randomized),
    ("Caller-owned ray diagnostics", VoxelRayTests.Diagnostics),
    ("Invalid and out-of-range ray inputs", VoxelRayTests.InvalidInputs),
    ("Brick mutation, retirement and snapshot publication", BrickGridTests.Publication),
    ("Editable multi-brick door parity and odd levels", BrickGridTests.DoorTrace),
    ("World query proofs, limits and bounded diagnostics", BrickGridTests.ProofsAndLimits),
    ("World ray seams, ties, clipping and far coordinates", BrickGridTests.WorldSeams),
    ("Three-backend door trace and retirement", HierarchyTests.DoorAndRetirement),
    ("Hierarchy bounds, full summaries and unknown space", HierarchyTests.CapsAndUnknown),
    ("Packed summaries across depths and retained snapshots", HierarchyTests.PackedSummaries),
    ("Seeded three-backend offline oracle and edit parity", HierarchyTests.SeededComparison),
    ("Seeded multi-brick dense oracle parity", BrickGridTests.Randomized),
    ("Scenario operation traces and publication lifetimes", ScenarioTests.ReplayAndPublish),
    ("Scenario ray parity with independent voxel geometry", ScenarioTests.SeededScenarioParity),
    ("Independent scenario scaling controls", ScenarioTests.IndependentScenarioControls),
    ("Shared backing storage across snapshots", CampaignDiagnosticsTests.SnapshotAccounting),
    ("Uniform any-hit diagnostic modes", CampaignDiagnosticsTests.UniformAnyTrace),
    ("Incremental randomized publications and capped proof parity", IncrementalTreeTests.RandomizedPublications),
    ("Incremental deduplicated paths, exact summaries and shared storage", IncrementalTreeTests.DeduplicatedPathsAndSummaries),
    ("Incremental extrema, availability and rejected writes", IncrementalTreeTests.ExtremaAndRejectedWrites),
    ("Incremental concurrent historical readers", IncrementalTreeTests.ConcurrentHistoricalReaders),
    ("Paged layout rollover, relocation, retirement and proof parity", PagedTreeTests.RolloverBoundsAndAvailability),
    ("Paged payload-only copy, immutable sharing and reader release", PagedTreeTests.PayloadOnlyCopyAndRelease),
    ("Upper compact-page paths preserve entry ranks, offsets and logical proof boundaries", UpperPageTests.PageSeams),
    ("Upper compact-page splits preserve immutable page ownership and reclamation", UpperPageTests.History),
    ("Subtree compression summaries, reader handoffs and immutable history", SubtreeAwarenessTests.PropagationAndHistory),
    ("Tracked upper and column groups reclaim after the last reader", SubtreeAwarenessTests.Reclamation),
    ("Partitioned directory signed extrema, ties and backing sharing", RootDirectoryTests.SignedExtremesAndSharing),
    ("Partitioned metadata and proof parity after seeded edits", RootDirectoryTests.SeededRecomputation),
    ("Partitioned publication revisions, reclamation and concurrent readers", RootDirectoryTests.TransactionsAndHistory),
    ("Compressed path encoding, signed geometry and 84-bit limit", CompressedPathTests.Encoding),
    ("Compressed path split and recompression at every depth", CompressedPathTests.SplitAndRecompress),
    ("Compressed path proof oracle and concurrent historical readers", CompressedPathTests.OracleAndHeldReaders),
    ("Compressed columns preserve all 64 ranks, endpoint types and immutable numeric spans", CompressedColumnTests.RanksAndSpans),
    ("Compressed column proof replay, concurrent history and weak reclamation", CompressedColumnTests.ProofsAndLifetime),
    ("Direct compressed-column root reads preserve dense, sparse and held occupancy", CompressedColumnTests.DirectRootPoints),
    ("Root index completeness, candidate order and capped DDA parity", RootAccelerationTests.CompletenessAndOrdering),
    ("Root index signed extremes, finite work budgets and sparse proof parity", RootAccelerationTests.ExtremeBudgetsAndProofs),
    ("Root index immutable membership, rejected edits and historical readers", RootAccelerationTests.PublicationAndReaders),
    ("Explicit compositions preserve exact and capped proofs through retained publications", CompositionTests.ProofAndHistory),
    ("Combined explicit backing retires and unsupported storage is rejected", CompositionTests.RetirementAndUnsupported),
    ("Native uniform authority, wide volume and repeated collapse", UniformCoverageTests.AuthorityAndBounds),
    ("Split and inherited coverage against explicit trees and the oracle", UniformCoverageTests.BoundedOracle),
    ("Uniform seams, partial nonresidency, budgets and retained readers", UniformCoverageTests.SeamsPartialUnknownAndReaders),
    ("Grouped chronology, native proofs and independent dense histories", BatchedUniformTests.ChronologicalOracle),
    ("Grouped terminal and ancestor deduplication across construction and excavation", BatchedUniformTests.LocalReconstruction),
    ("Grouped wide authority, canceled identity and scratch lifetime", BatchedUniformTests.WideIdentityAndLifetime),
    ("Grouped mutations with optional publication and backing aggregates", BatchedUniformTests.OptionalAggregates),
    ("Native mask bounds and traversal preserve deep analytical authority and held readers", NativeCompositionTests.DeepAuthorityAndProofs),
    ("Native composed cancellation, aggregate dependency reuse and weak reclamation", NativeCompositionTests.CancellationAndContext),
    ("Native partition publication shares roots and preserves observation dependencies", NativePartitionTests.Publication),
    ("Native Hash64 and Hash256 readers match independent signed authority", NativePartitionTests.Readers),
    ("Native partition depth-30 history survives concurrent publication and reclaims backing", NativePartitionTests.WideAndConcurrent),
    ("Compact native tags, terminal ranks, and authority across inherited bases", CompactNativeTests.AuthorityAndRanks),
    ("Direct compact points preserve packed and referenced authority at every rank", CompactNativeTests.DirectPointDensity),
    ("Traversal lookup tables and signed axis rays across every local cell", TraversalExperimentTests.TablesAndAxisRows),
    ("Incremental Morton and octant rejection against independent tied and grazing rays", TraversalExperimentTests.MultiAxisAndTies),
    ("Traversal candidates preserve world proofs, work budgets and storage modes", TraversalExperimentTests.WorldProofsAndBudgets),
    ("Hierarchy axis setup preserves exact clipped intervals at signed extremes", TraversalReuseTests.AxisIntervals),
    ("Explicit analytical closest hits preserve logical work, proof gaps and immutable history", TraversalReuseTests.Proofs),
    ("Depth-30 diagnostic readers and publishers run on a bounded-stack thread", TraversalReuseTests.DepthAndStack),
    ("Conventional copy-on-write occupancy preserves pruning, history and exact ray proofs", ApplicationCompositionTests.RetainedConventional),
    ("Fixed H5 application compositions preserve independent directed and region proofs", ApplicationCompositionTests.FixedComposition),
    ("Conventional mutable and pruned octrees match signed occupancy and exact ray proofs", ConventionalWorkloadTests.Occupancy),
    ("Loose object buckets and published bins match repeated identities, nearest ties and collision pairs", ConventionalWorkloadTests.Items),
    ("Retained region readers preserve exact cells, logical LOD, availability and stop reasons", RegionReaderTests.Geometry),
    ("Native regional authority counts depth-30 coverage and preserves inherited exceptions", RegionReaderTests.NativeAndLimits),
    ("Region readers retain and reclaim published backing while concurrent writers change roots", RegionReaderTests.History),
    ("Retained bin masks, sphere and frustum preserve exact object outputs", RegionReaderTests.Items),
    ("Distance lower bounds and envelopes agree with wide integer arithmetic and half-open ownership", DistanceReaderTests.Bounds),
    ("Exact distance orders preserve identity, ties, mutation and bounded output", DistanceReaderTests.Items),
    ("Distance readers preserve analytical authority, unknown coverage and resource stops", DistanceReaderTests.Occupancy),
    ("Distance frontier releases retired backing and supports concurrent immutable readers", DistanceReaderTests.History),
    ("Compact object ranks, singleton transitions and large occupant ranges", ObjectAssociationTests.Slots),
    ("Mutable compact associations match independent regional, nearest, and collision results", ObjectAssociationTests.Mutable),
    ("Coherent object publication shares the correct backing and preserves generation history", ObjectAssociationTests.SharingAndIdentity),
    ("Randomized coherent object queries retain exact historical membership and payload", ObjectAssociationTests.RandomizedHistory),
    ("Optional aggregate policies against independent dense histories", AggregateExperimentTests.RandomizedPolicies),
    ("Wide aggregate arithmetic, inherited coverage and retirement", AggregateExperimentTests.WideCoverage),
    ("Aggregate backing reuse, synthetic dependencies and eviction", AggregateExperimentTests.Dependencies),
    ("Aggregate concurrent readers and weak cache reclamation", AggregateExperimentTests.ConcurrencyAndReclamation),
    ("Bounded physical and virtual inspection", ScenarioTests.BoundedInspection),
    ("Public occupancy rays preserve signed seams, ties and incomplete evidence", OccupancyApiTests.Directed),
    ("Public occupancy publication preserves chronology, held views and reclamation", OccupancyApiTests.Publication),
    ("Independent public readers observe coherent revisions during publication", OccupancyApiTests.Concurrent)
};

int failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {test.Name}{Environment.NewLine}{error}");
    }
}

Console.WriteLine($"{tests.Length - failures}/{tests.Length} groups passed.");
return failures == 0 ? 0 : 1;

internal static class Check
{
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}; got {actual}.");
    }

    public static void Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
