using System.Numerics;

namespace SpatialLab;

internal enum BlockStrategy { Scalar, MovingMorton, AxisRows, OctantRejection }

internal sealed class BlockStudy
{
    public BlockStrategy Strategy;
    public ulong CandidateMask, RejectedOctants;
    public int OctantsTested, AxisCalls, OctantRejects, MovingCalls, ScalarCalls, OccupancyTests, PlaneSteps;

    public void Reset()
    {
        Strategy = BlockStrategy.Scalar;
        CandidateMask = RejectedOctants = 0;
        OctantsTested = AxisCalls = OctantRejects = MovingCalls = ScalarCalls = OccupancyTests = PlaneSteps = 0;
    }
}

internal static class BlockRayExperiment
{
    public static bool Walk(ulong occupancy, VoxelRay ray, GridPoint min, RayInterval interval, in RayPreparation preparation,
        Span<VoxelVisit> visits, out VoxelHit hit, out int steps, BlockStudy? study = null)
    {
        if (study is not null)
        {
            study.CandidateMask = 0;
            study.RejectedOctants = 0;
        }
        if ((preparation.Options & RayOptions.AxisRows) != 0 && preparation.Signs.Axis >= 0)
            return WalkAxis(occupancy, ray, min, interval, preparation.Signs, visits, out hit, out steps, study);

        if ((preparation.Options & RayOptions.OctantCull) != 0 && !HasOccupiedOctant(occupancy, ray, min, interval, study))
        {
            if (study is not null)
            {
                study.Strategy = BlockStrategy.OctantRejection;
                study.OctantRejects++;
            }
            steps = 0;
            hit = default;
            return false;
        }

        if ((preparation.Options & RayOptions.MovingMorton) != 0)
        {
            if (study is not null)
            {
                study.Strategy = BlockStrategy.MovingMorton;
                study.MovingCalls++;
            }
            return WalkBits(occupancy, ray, min, interval, preparation.Signs, visits, out hit, out steps, study);
        }

        bool found = BlockRayTraversal.Walk(occupancy, ray, min, interval, visits, out hit, out steps);
        if (study is not null)
        {
            study.Strategy = BlockStrategy.Scalar;
            study.ScalarCalls++;
            study.OccupancyTests += steps;
        }
        return found;
    }

    private static bool WalkAxis(ulong occupancy, VoxelRay ray, GridPoint min, RayInterval interval, RaySigns signs,
        Span<VoxelVisit> visits, out VoxelHit hit, out int steps, BlockStudy? study)
    {
        hit = default;
        steps = 0;
        if (study is not null)
        {
            study.Strategy = BlockStrategy.AxisRows;
            study.AxisCalls++;
            study.OccupancyTests++;
        }
        if (interval.Enter >= interval.Exit)
            return false;

        int axis = signs.Axis;
        var originPoint = ray.Origin;
        long acrossA = axis == 0 ? (long)Math.Floor(originPoint.Y) - min.Y : (long)Math.Floor(originPoint.X) - min.X;
        long acrossB = axis == 2 ? (long)Math.Floor(originPoint.Y) - min.Y : (long)Math.Floor(originPoint.Z) - min.Z;
        if (acrossA < 0 || acrossA >= 4 || acrossB < 0 || acrossB >= 4)
            return false;
        ulong row = RayRows.Mask(axis, (int)acrossA, (int)acrossB);
        ulong candidates = occupancy & row;
        if (study is not null)
            study.CandidateMask = row;
        if (candidates == 0)
            return false;

        double direction = axis == 0 ? ray.Direction.X : axis == 1 ? ray.Direction.Y : ray.Direction.Z;
        double origin = axis == 0 ? ray.Origin.X : axis == 1 ? ray.Origin.Y : ray.Origin.Z;
        long start = axis == 0 ? min.X : axis == 1 ? min.Y : min.Z;
        bool forward = direction > 0;
        int first = BlockRayTraversal.InitialCell(origin, direction, interval.Enter, start);
        int firstBit = axis == 0 ? TreeCoordinates.Morton(first, (int)acrossA, (int)acrossB)
            : axis == 1 ? TreeCoordinates.Morton((int)acrossA, first, (int)acrossB)
            : TreeCoordinates.Morton((int)acrossA, (int)acrossB, first);
        ulong prefix = forward ? ulong.MaxValue << firstBit : ulong.MaxValue >> (63 - firstBit);
        if (study is not null)
            study.CandidateMask = row & prefix;
        for (candidates &= prefix; candidates != 0;)
        {
            // On a fixed row Morton bit numbers increase monotonically with the moving coordinate.
            int index = forward ? BitOperations.TrailingZeroCount(candidates) : 63 - BitOperations.LeadingZeroCount(candidates);
            var local = TreeCoordinates.ChildMin(default, index, 0);
            long cell = axis == 0 ? local.X : axis == 1 ? local.Y : local.Z;
            double enter = Math.Max(interval.Enter, (start + cell + (forward ? 0 : 1) - origin) / direction);
            double exit = Math.Min(interval.Exit, (start + cell + (forward ? 1 : 0) - origin) / direction);
            if (study is not null)
                study.PlaneSteps++;
            if (enter >= interval.Exit)
                return false;
            if (enter < exit)
            {
                hit = new VoxelHit(new VoxelCell((int)local.X, (int)local.Y, (int)local.Z), new RayInterval(enter, exit));
                if (!visits.IsEmpty)
                    visits[steps++] = new VoxelVisit(hit.Cell, hit.Interval, true);
                return true;
            }
            candidates &= ~(1UL << index);
        }
        return false;
    }

    private static bool HasOccupiedOctant(ulong occupancy, VoxelRay ray, GridPoint min, RayInterval interval, BlockStudy? study)
    {
        ulong possible = 0;
        for (ulong remaining = occupancy; remaining != 0;)
        {
            int key = BitOperations.TrailingZeroCount(remaining) >> 3;
            ulong mask = SpatialBlock64.OctantMask(key);
            remaining &= ~mask;
            var lo = TreeCoordinates.ChildMin(min, key, 1);
            double enter = interval.Enter, exit = interval.Exit;
            bool overlaps = CellRayStepper.ClipAxis(lo.X, lo.X + 2, ray.Origin.X, ray.Direction.X, ref enter, ref exit)
                && CellRayStepper.ClipAxis(lo.Y, lo.Y + 2, ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
                && CellRayStepper.ClipAxis(lo.Z, lo.Z + 2, ray.Origin.Z, ray.Direction.Z, ref enter, ref exit);
            if (study is not null)
            {
                study.OctantsTested++;
                if (!overlaps)
                    study.RejectedOctants |= 1UL << key;
            }
            if (overlaps)
            {
                possible |= mask;
                break; // Untested occupied octants remain possible.
            }
        }
        if (study is not null && possible != 0)
        {
            for (int key = 0; key < 8; key++)
                if ((study.RejectedOctants & (1UL << key)) == 0)
                    study.CandidateMask |= SpatialBlock64.OctantMask(key);
        }
        return possible != 0;
    }

    private static bool WalkBits(ulong occupancy, VoxelRay ray, GridPoint min, RayInterval interval, RaySigns signs,
        Span<VoxelVisit> visits, out VoxelHit hit, out int count, BlockStudy? study)
    {
        double enter = interval.Enter;
        var d = ray.Direction;
        var o = ray.Origin;
        int x = BlockRayTraversal.InitialCell(o.X, d.X, enter, min.X);
        int y = BlockRayTraversal.InitialCell(o.Y, d.Y, enter, min.Y);
        int z = BlockRayTraversal.InitialCell(o.Z, d.Z, enter, min.Z);
        int mx = Spread(x), my = Spread(y) << 1, mz = Spread(z) << 2;
        double tx = BlockRayTraversal.ExitTime(x, signs.X, o.X, d.X, min.X);
        double ty = BlockRayTraversal.ExitTime(y, signs.Y, o.Y, d.Y, min.Y);
        double tz = BlockRayTraversal.ExitTime(z, signs.Z, o.Z, d.Z, min.Z);
        count = 0;
        while (true)
        {
            double next = Math.Min(tx, Math.Min(ty, tz));
            double exit = Math.Min(next, interval.Exit);
            if (enter < exit)
            {
                bool occupied = (occupancy & (1UL << (mx | my | mz))) != 0;
                if (study is not null)
                    study.OccupancyTests++;
                var cell = new VoxelCell(x, y, z);
                var span = new RayInterval(enter, exit);
                if (!visits.IsEmpty)
                    visits[count++] = new VoxelVisit(cell, span, occupied);
                if (occupied)
                {
                    hit = new VoxelHit(cell, span);
                    return true;
                }
            }
            if (exit == interval.Exit)
                break;
            if (study is not null)
                study.PlaneSteps++;
            if (tx == next)
            {
                x += signs.X;
                mx = Spread(x);
                tx = BlockRayTraversal.ExitTime(x, signs.X, o.X, d.X, min.X);
            }
            if (ty == next)
            {
                y += signs.Y;
                my = Spread(y) << 1;
                ty = BlockRayTraversal.ExitTime(y, signs.Y, o.Y, d.Y, min.Y);
            }
            if (tz == next)
            {
                z += signs.Z;
                mz = Spread(z) << 2;
                tz = BlockRayTraversal.ExitTime(z, signs.Z, o.Z, d.Z, min.Z);
            }
            enter = next;
        }
        hit = default;
        return false;
    }

    private static int Spread(int value) => (value & 1) | ((value & 2) << 2);
}

internal static class RayRows
{
    private static readonly ulong[] Rows;
    static RayRows() => Rows = Build();
    public const int PayloadBytes = 48 * sizeof(ulong);

    public static ulong[] Build()
    {
        var rows = new ulong[48];
        for (int axis = 0; axis < 3; axis++)
        for (int a = 0; a < 4; a++)
        for (int b = 0; b < 4; b++)
        for (int i = 0; i < 4; i++)
        {
            int key = axis == 0 ? TreeCoordinates.Morton(i, a, b)
                : axis == 1 ? TreeCoordinates.Morton(a, i, b) : TreeCoordinates.Morton(a, b, i);
            rows[axis * 16 + a * 4 + b] |= 1UL << key;
        }
        return rows;
    }

    public static ulong Mask(int axis, int a, int b) => Rows[axis * 16 + a * 4 + b];
}
