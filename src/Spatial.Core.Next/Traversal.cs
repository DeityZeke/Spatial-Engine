namespace Spatial.Next;

// Both occupancy projects compile the private stepper from src/Shared.
internal static class BrickRayTraversal
{
    internal static void ValidateRay(VoxelRay ray)
    {
        const double limit = GridPoint.Limit;
        if (!(Math.Abs(ray.Origin.X) <= limit && Math.Abs(ray.Origin.Y) <= limit && Math.Abs(ray.Origin.Z) <= limit)
            || !double.IsFinite(ray.Direction.X) || !double.IsFinite(ray.Direction.Y) || !double.IsFinite(ray.Direction.Z)
            || ray.Direction == default || !double.IsFinite(ray.MaxParameter) || ray.MaxParameter < 0)
            throw new ArgumentOutOfRangeException(nameof(ray), "Use finest-grid domain units, finite parameters and a nonzero direction.");
    }
}

public sealed partial class OccupancyView
{
    // World is an aligned query envelope. Budget is physical probes, including cell tests.
    public RayResult Cast(GridBounds world, VoxelRay ray, RayQuery query = RayQuery.Closest,
        long budget = long.MaxValue, int inspectionDepth = 4)
    {
        BrickRayTraversal.ValidateRay(ray);
        if ((uint)inspectionDepth > 4) throw new ArgumentOutOfRangeException(nameof(inspectionDepth));
        if ((uint)query > 1) throw new ArgumentOutOfRangeException(nameof(query));
        world.Min.Validate();
        world.Max.Validate(0);
        if (world.Min.X >= world.Max.X || world.Min.Y >= world.Max.Y || world.Min.Z >= world.Max.Z)
            throw new ArgumentException("Empty or inverted bounds");
        if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
        if (((world.Min.X | world.Min.Y | world.Min.Z | world.Max.X | world.Max.Y | world.Max.Z) & 15) != 0)
            throw new ArgumentException("Expected aligned world");
        if (!CellRayStepper.Clip(ray, world, out var span)) return default;
        if (Mode != Travel.Direct)
        {
            if (Envelope is not GridBounds box || !CellRayStepper.Clip(ray, box, out var extent)) return default;
            span = new(Math.Max(span.Enter, extent.Enter), Math.Min(span.Exit, extent.Exit));
            if (span.Enter >= span.Exit) return default;
        }
        bool gap = false;
        if (Mode != Travel.Coarse)
            return Scan(world, ray, query, span, ref gap, ref budget, inspectionDepth) ?? End(gap);

        // Coarse grid may extend beyond world. Only the clipped interval is traversed.
        const long max = GridPoint.Limit;
        var regions = new CellRayStepper(ray, new(new(-max, -max, -max), new(max, max, max)), 10, span);
        while (regions.MoveNext(out var key, out var segment))
        {
            if (budget-- == 0) return Exhausted(gap);
            if (!Summary!.ContainsKey(key))
            {
                continue;
            }
            var result = Scan(world, ray, query, segment, ref gap, ref budget, inspectionDepth);
            if (result.HasValue) return result.Value;
        }
        return End(gap);
    }

    private static RayResult End(bool gap) => gap ? new(RayProof.Unresolved, QueryStop.Nonresident) : default;
    private static RayResult Exhausted(bool gap) => new(RayProof.Unresolved, QueryStop.WorkBudget, null,
        gap ? QueryStop.Nonresident : QueryStop.Complete);

    private RayResult? Scan(GridBounds world, VoxelRay ray, RayQuery query, RayInterval interval,
        ref bool gap, ref long budget, int inspectionDepth)
    {
        var chunks = new CellRayStepper(ray, world, 4, interval);
        while (chunks.MoveNext(out var key, out var segment))
        {
            if (budget-- == 0) return Exhausted(gap);
            var b = Find(key);
            if (!b.Present) continue;
            if (inspectionDepth < 4) return new(RayProof.Unresolved, QueryStop.InspectionDepth, null,
                gap ? QueryStop.Nonresident : QueryStop.Complete);
            var p = new GridPoint(key.X << 4, key.Y << 4, key.Z << 4);
            var cells = new CellRayStepper(ray, new(p, new(p.X + 16, p.Y + 16, p.Z + 16)), 0, segment);
            while (cells.MoveNext(out var cell, out var hit))
            {
                if (budget-- == 0) return Exhausted(gap);
                switch (b.Point(Address.Encode(cell)))
                {
                    case PointOccupancy.Nonresident: gap = true; break;
                    case PointOccupancy.Occupied:
                        if (query == RayQuery.Any) return new(RayProof.Hit, QueryStop.Complete);
                        return gap ? new(RayProof.Unresolved, QueryStop.Nonresident, new(cell, hit)) :
                            new(RayProof.Hit, QueryStop.Complete, new(cell, hit));
                }
            }
        }
        return null;
    }
}
