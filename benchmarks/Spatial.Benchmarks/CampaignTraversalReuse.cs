using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private void TraversalReuse()
    {
        const int depth = 12;
        var lattice = SubtreeFixture.Lattice();
        LabEdit[] geometry = [.. SubtreeFixture.Edits(PrefixDistribution.Single), .. FullRegion()];
        var reference = new LabReference();
        reference.Apply(geometry);
        long baseline = GC.GetTotalMemory(true);
        var world = World(lattice);
        Apply(world, geometry);
        var view = world.Publish();
        var memory = Memory(view, baseline);
        var rays = new (string Name, VoxelRay Ray)[]
        {
            ("full-axis", Ray(-2, 0.5, 820.5, 32)),
            ("full-inside", Ray(6.5, 2.5, 820.5, 32)),
            ("full-diagonal", new(new(-1, .5, 819.5), new(1, 1, 1), 32)),
            ("short-axis", Ray(-1, .5, .5, 8)),
            ("long-axis", Ray(-1, .5, 1.5, 4096)),
            ("two-axis", new(new(-1, -.5, 1.5), new(1, 1, 0), 4096)),
            ("three-axis", new(new(-1, .5, 1.5), new(1, .001, .001), 4096)),
            ("prefix", Ray(2, 256.5, 1024.5, 14)),
            ("isolated-full-brick", Ray(-2, 700.5, 820.5, 32))
        };

        foreach (var (name, ray) in rays)
        {
            var expected = view.Query(ray, RayQuery.Closest);
            CheckRay(reference.Query(ray, RayQuery.Closest), expected, RayQuery.Closest, name);
            Check(view.Query(ray, RayQuery.Closest, rayOptions) == expected, $"{name} interval parity");
            var trace = new TreeRayTrace(8192, 4096, expandUniformAny: false);
            TreeRayTraversal.Query(view.Tree!, ray, RayQuery.Closest, trace: trace, options: rayOptions);
            Check(!trace.Truncated, $"{name} geometry diagnostics");
            Measure(name, 0, 8192, _ => Hash(view.Query(ray, RayQuery.Closest, rayOptions)),
                GeometryWork(view.Tree!, ray, trace), memory);
        }

        var edit = new LabEdit(LabEditKind.Occupy, new(1, 0, 0));
        var fixture = new EditFixture([.. geometry, edit], [edit with { Kind = LabEditKind.Clear }], [edit],
            [rays[0].Ray, rays[3].Ray, rays[4].Ray, rays[5].Ray]);
        foreach (int demand in new[] { 0, 4, 64, 1024 })
            MeasureEdits(fixture, demand, demand, 8, 16, "full-mixed-complete", studyDirections: true, lattice: lattice);

        Measure("stepper-size", depth, 1, _ => (ulong)Unsafe.SizeOf<CellRayStepper>());
    }

    private static IEnumerable<LabEdit> FullRegion()
    {
        for (int z = 816; z < 832; z++)
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
            yield return Occupy(x, y, z);
        for (int z = 820; z < 824; z++)
        for (int y = 700; y < 704; y++)
        for (int x = 0; x < 4; x++)
            yield return Occupy(x, y, z);
    }

    // Replay initialization from the actual emitted regions. The timed traversal never executes this accounting.
    private object GeometryWork(TreeSnapshot view, VoxelRay ray, TreeRayTrace trace)
    {
        var signs = RaySigns.From(ray.Direction);
        int moving = (signs.X != 0 ? 1 : 0) + (signs.Y != 0 ? 1 : 0) + (signs.Z != 0 ? 1 : 0);
        int starts = 0, outerPlanes = 0, auditedCorrections = 0;
        foreach (var step in trace.Steps.AsSpan(0, trace.Count))
        {
            if (step.Kind != TreeStepKind.Node || BitOperations.PopCount(step.Presence) < 2)
                continue;
            starts++;
            int childShift = view.Lattice.MaxDepth - Math.Min(step.Depth + view.MaxStep, view.BrickDepth);
            Audit(step.Bounds.Min.X, step.Bounds.Max.X, ray.Origin.X, ray.Direction.X, signs.X, childShift, step.Interval.Enter);
            Audit(step.Bounds.Min.Y, step.Bounds.Max.Y, ray.Origin.Y, ray.Direction.Y, signs.Y, childShift, step.Interval.Enter);
            Audit(step.Bounds.Min.Z, step.Bounds.Max.Z, ray.Origin.Z, ray.Direction.Z, signs.Z, childShift, step.Interval.Enter);
        }
        return new
        {
            Geometry = new
            {
                MovingAxes = moving, BranchStepperStarts = starts, StationaryInitialCells = starts * (3 - moving),
                OriginalInitialPlaneDivisions = starts * moving, RedundantAxisOuterPlanes = signs.Axis >= 0 ? outerPlanes : 0,
                InitialCorrections = auditedCorrections, DirectionSignCallsInScalarBranches = 3 * starts,
                trace.HierarchyAxisStarts
            },
            Tree = new { trace.RootTests, trace.ClipTests, trace.ChildTests, trace.ChildIndices, trace.NodeVisits, trace.Paths,
                trace.TerminalLoads, trace.AnalyticalFullRegions, trace.SubtreeHandoffs, trace.LocalSteps }
        };

        void Audit(long min, long max, double origin, double direction, int sign, int shift, double enter)
        {
            if (sign == 0)
                return;
            long first = min >> shift, last = (max >> shift) - 1;
            long prediction = Math.Clamp((long)Math.Floor(Math.FusedMultiplyAdd(direction, enter, origin) / (1L << shift)), first, last);
            long corrected = CellRayStepper.Initial(min, max, origin, direction, shift, enter);
            auditedCorrections += (int)Math.Abs(prediction - corrected);
            if (corrected == (sign > 0 ? last : first))
                outerPlanes++;
        }
    }
}
