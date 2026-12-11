using System.Diagnostics;
using System.Numerics;

namespace SpatialLab;

internal sealed partial class CampaignUniformBatch
{
    private enum Observation { Repeated, Coverage, Mixed, Distinct, Broad, Historical, Context, Absolute }
    private sealed record NativeComposition(RayOptions Options, string Policy, AggregateIdentity Identity, int Capacity);
    private RayOptions Options => _composition?.Options ?? RayOptions.Scalar;

    private static bool IsExplicit(string mode) => mode is "OctreeIncremental" or "WideSibling" or "WidePagesHash256"
        or "WidePagesFlat" or "WideSoa" or "WideCompressedSoa";

    private void Compose(string group, string variant)
    {
        if (variant.Split('+') is not [var writer, var traversal, var policy, var capacityText]
            || !int.TryParse(capacityText, out int capacity)
            || capacity is < 1 or > 65536 || !BitOperations.IsPow2(capacity))
            throw new ArgumentException("Use Writer+Traversal+Policy+Capacity with a positive power-of-two capacity.");
        if (!IsExplicit(writer) && writer is not ("SplitEager" or "SplitRuns" or "SplitGrouped" or "SplitMaskSummary" or "SplitTransient"
            or "OverlayEager" or "OverlayRuns" or "OverlayGrouped" or "OverlayMaskSummary" or "OverlayTransient"
            or "OverlayCompact" or "OverlayCompactMaskSummary" or "OverlayPacked" or "OverlayPackedMaskSummary"
            or "OverlayCompactDirectMaskSummary" or "OverlayPackedDirectMaskSummary"
            or "SplitCompactMaskSummary" or "SplitPackedMaskSummary"))
            throw new ArgumentException($"Unknown native writer '{writer}'.");
        if (policy != "None" && policy != "Snapshot" && !Enum.GetNames<AggregatePolicy>().Contains(policy))
            throw new ArgumentException($"Unknown aggregate policy '{policy}'.");
        if (policy != "None" && (IsExplicit(writer) || writer.EndsWith("Runs", StringComparison.Ordinal)
            || (policy == "Eager" && !writer.EndsWith("Eager", StringComparison.Ordinal))))
            throw new ArgumentException($"Aggregate policy '{policy}' is incompatible with '{writer}'.");
        if ((group is "AJ" or "AK" or "AS" && policy != "None") || (group == "AM" && policy is not ("OnDemand" or "Snapshot" or "Cached")))
            throw new ArgumentException($"Aggregate policy '{policy}' is unsupported for group {group}.");
        if (group == "AS" && IsExplicit(writer))
            throw new ArgumentException("Native density requires native authority.");
        _composition = new(Campaign.ParseTraversal(traversal), policy == "Snapshot" ? "Cached" : policy,
            policy == "Snapshot" ? AggregateIdentity.Snapshot : AggregateIdentity.Backing, capacity);
        switch (group)
        {
            case "AJ":
                Main();
                var tunnel = Tunnel();
                Edit[] mixed = [.. Enumerable.Range(0, 32).Select(i => At(tunnel.Lattice, new(i, 0, 0), 6,
                    i % 3 == 0 ? CoverageKind.Unavailable : CoverageKind.Empty))];
                Measure(tunnel with { Name = "partial-unavailable", Change = mixed, Restore = Fill(mixed), NativeOnly = true, Retained = 8 });
                break;
            case "AK": RayScreen(); break;
            case "AL": ObservationScreen(); break;
            case "AM": ConcurrentScreen(); break;
            case "AN": CompleteScreen(); break;
            case "AS": NativeDensity(); break;
        }
    }

    private AggregateWork Attach(Writer writer, GridPoint[] roots) => _composition is { } settings
        ? writer.Attach(settings.Policy, settings.Identity, settings.Capacity, roots)
        : writer.Attach(_policy);

    private static AggregateProvider AdvanceProvider(AggregateProvider provider, Observation observation, int round)
    {
        if (observation is not (Observation.Context or Observation.Absolute))
            return provider;
        return round % 4 == 3 ? provider.SetDelta((short)(5 + round % 7)) : provider.ChangeUnrelated();
    }

    private static ulong Observe(AggregateReader reader, Fixture fixture, View current, View[] history, GridPoint[] roots,
        AggregateProvider provider, int round, ulong hash, ref AggregateWork work)
    {
        for (int i = 0; i < fixture.Requests; i++)
        {
            GridPoint root = fixture.Observation == Observation.Broad ? roots[(i + round) % roots.Length] : roots[0];
            var read = fixture.Observation == Observation.Historical && i % 2 != 0 ? history[round % history.Length] : current;
            var view = new AggregateView(read.Native!);
            var address = new CellAddress(root, default, 0);
            AggregateWork result;
            if (fixture.Observation is Observation.Context or Observation.Absolute)
            {
                bool absolute = fixture.Observation == Observation.Absolute;
                var frame = new ComponentFrame((short)(4 + round % 3), provider, absolute ? 0 : -1, Absolute: -3);
                var value = reader.ReadComponent(view, root, frame, out result);
                hash = MixWide(MixWide(MixWide(hash, value.Count), value.Unavailable), unchecked((UInt128)value.Sum));
            }
            else
            {
                if (fixture.Observation == Observation.Distinct)
                    address = new CellAddress(root, new GridPoint(i & 1, (i >> 1) & 1, (i >> 2) & 1), 1);
                var kind = fixture.Observation == Observation.Coverage || (fixture.Observation == Observation.Mixed && i % 4 != 3)
                    ? AggregateKind.Coverage : AggregateKind.Moments;
                var value = reader.Read(view, address, kind, out result);
                hash = MixWide(MixWide(MixWide(MixWide(MixWide(MixWide(hash, value.Occupied), value.Unavailable), value.MixedTiles),
                    value.X), value.Y), value.Z);
            }
            work.Add(result);
        }
        return hash;
    }

    private static ulong MixWide(ulong hash, UInt128 value) => Mix(Mix(hash, (ulong)value), (ulong)(value >> 64));

    private void ObservationScreen()
    {
        var tunnel = Tunnel(16, 2);
        foreach (int demand in new[] { 0, 1, 2, 4, 8, 16 })
        {
            Observed(tunnel, "changing-tunnel", demand);
            Observed(CanceledMixed(tunnel) with { Retained = 8 }, "canceled-root", demand);
            Observed(RetireRecreate(), "retire-recreate", demand);
        }
        var mixed = Fragmented(16);
        foreach (int demand in new[] { 0, 1, 4, 16 })
        {
            Observed(mixed, "changed-siblings", demand);
            Observed(mixed with { Observation = Observation.Broad }, "broad-roots", demand);
            Observed(mixed with { Observation = Observation.Distinct }, "distinct-footprints", demand);
            Observed(mixed with { Observation = Observation.Mixed }, "coverage-and-moments", demand);
        }
        Observed(mixed with { Observation = Observation.Coverage }, "coverage-only", 8);
        Observed(mixed with { Observation = Observation.Historical, Retained = 8 }, "held-moments", 8);
        var unrelated = mixed with { Change = [At(mixed.Lattice, new(64, 0, 0), 6, CoverageKind.Empty)],
            Restore = [At(mixed.Lattice, new(64, 0, 0), 6, CoverageKind.Full)] };
        Observed(unrelated, "unchanged-root", 4);
        Observed(unrelated with { Observation = Observation.Context }, "relative-context", 4);
        Observed(unrelated with { Observation = Observation.Absolute }, "absolute-context", 4);
        foreach (int rounds in new[] { 16, 64, 256 })
            Observed(mixed with { Rounds = rounds }, $"lifetime-{rounds}", 4);

        var wide = Lattice(30);
        var root = At(wide, default, 0, CoverageKind.Full);
        var cut = At(wide, new(1, 1, 1), 30, CoverageKind.Unavailable);
        Observed(new("unused", 0, wide, [root], [cut], [cut with { Kind = CoverageKind.Full }],
            Rays(64), Queries: 4, Retained: 2, NativeOnly: true), "inherited-depth30", 4);
    }

    private void Observed(Fixture fixture, string name, int demand)
    {
        if (demand > 0 && _composition!.Policy == "None")
            return;
        Measure(fixture with { Name = name, Axis = demand, Requests = demand });
    }

    private static Fixture Fragmented(int roots)
    {
        var lattice = Lattice(6);
        var initial = new List<Edit>();
        for (int root = 0; root < roots; root++)
        for (int brick = 0; brick < 64; brick++)
        {
            var p = new GridPoint(root * 64 + (brick & 3) * 4, ((brick >> 2) & 3) * 4, (brick >> 4) * 4);
            initial.Add(At(lattice, p, 4, CoverageKind.Full) with
            {
                Brick = brick == 0 ? 0xA55A_FF00_5533_6969UL | 1 : BitOperations.RotateLeft(0xA55A_FF00_5533_6969UL, brick)
            });
        }
        var cut = At(lattice, default, 6, CoverageKind.Empty);
        return new("fragmented", roots, lattice, initial.ToArray(), [cut], [cut with { Kind = CoverageKind.Full }],
            Rays(64), Queries: 8, Retained: 2, Points: 4);
    }

    private static Fixture RetireRecreate()
    {
        var fixture = Fragmented(4);
        return fixture with { Change = [At(fixture.Lattice, default, 0, CoverageKind.Empty)],
            Restore = fixture.Initial.Where(edit => edit.Address.Root == default).ToArray(), Retained = 8 };
    }

    private void CompleteScreen()
    {
        var tunnel = Tunnel();
        Edit[] cavity = [At(tunnel.Lattice, new(24, 0, 0), 3, CoverageKind.Empty)];
        foreach (int rays in new[] { 0, 1, 16, 128, 512 })
        foreach (int demand in new[] { 0, 4 })
        {
            Observed(tunnel with { Queries = rays, Retained = 2 }, $"tunnel-{rays}-rays", demand);
            Observed(tunnel with { Change = cavity, Restore = Fill(cavity), Queries = rays, Retained = 2 }, $"cavity-{rays}-rays", demand);
        }
        foreach (int points in new[] { 16, 128 })
            Observed(tunnel with { Queries = 16, Points = points, Retained = 8 }, $"mixed-{points}-points", 4);
        var dense = Fragmented(16);
        Observed(dense, "fragmented-many-roots", 4);
        Observed(CanceledMixed(Tunnel(16, 8)), "canceled-multi-probe", 4);
        foreach (int roots in new[] { 1, 16, 128 })
        {
            var sparse = Enumerable.Range(0, roots).Select(i => At(tunnel.Lattice, new((i - roots / 2) * 64L, 0, 0), 6, CoverageKind.Full)).ToArray();
            Observed(tunnel with { Initial = [], Change = sparse, Restore = sparse.Select(e => e with { Kind = CoverageKind.Empty }).ToArray(),
                Queries = 1, Retained = 8 }, $"independent-membership-{roots}", 0);
        }
    }

    private static object? Identity(View before, View after)
    {
        if (before.Native is not { } a || after.Native is not { } b)
            return null;
        var old = a.Root(default);
        var current = b.Root(default);
        int children = 0;
        if (old.IsBranch && current.IsBranch)
        {
            var left = new UniformBranchView(old);
            var right = new UniformBranchView(current);
            for (int key = 0; key < 8; key++)
            {
                var child = left.Child(key);
                if (child.Data is not null && child == right.Child(key))
                    children++;
            }
        }
        return new { Snapshot = a == b, Root = old == current, SharedChildBacking = children };
    }
}
