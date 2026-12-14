using System.Numerics;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed class ActiveFlowEvidenceFixture
{
    internal const double StepSeconds = .125;
    internal const int OwnerDepth = 4, FinestDepth = 8;
    private const int MovementPeriod = 16;
    private static readonly Vector3 Base = new(2, .125f, .5f);

    private readonly FlowDisturbance?[][]? _movingStates;
    private readonly DisturbanceEdit[][]? _movingEdits;
    public DomainLattice Lattice { get; } = new(30, 8, 8, 8);
    public LocalFlowField Authored { get; }
    public DisturbanceEdit[] Seed { get; }
    public DomainBounds LocalBounds { get; } = new(new(-16, 0, 0), new(32, 16, 16));

    public ActiveFlowEvidenceFixture(string shape, int population, int active)
    {
        var config = new FlowField(FlowSource.Uniform(Lattice, Base), OwnerDepth, FinestDepth, FinestDepth);
        Authored = new(config, LocalFlowLayout.Compressed);
        Seed = new DisturbanceEdit[population];
        for (int i = 0; i < population; i++)
        {
            var cell = shape switch
            {
                "local" => Fine(i < 64 ? 0 : i - 63, i < 64 ? i : 0),
                "overlap" => Lattice.Resolve(new DomainPoint(-15.5, .5, .5), OwnerDepth + i % 4),
                "distributed" => Fine(i, 0),
                "clustered" => Fine(i / 64, i % 64),
                "moving" => Lattice.Resolve(new DomainPoint(-15.5, .5, .5), OwnerDepth + i),
                _ => throw new ArgumentException($"Unexpected shape {shape}.")
            };
            var direction = i % 2 == 0 ? new Vector3(.5f, 0, 1) : new Vector3(0, .5f, -1);
            Seed[i] = DisturbanceEdit.Set(i, new(cell, direction, 1 + i % 5 * .25, i < active ? .5 : 0));
        }
        if (population > 0)
        {
            var edits = new FlowEdit[16];
            for (int i = 0; i < edits.Length; i++)
                edits[i] = new(Fine(0, i), i % 7 == 0 ? FlowEditKind.SetAbsolute : FlowEditKind.SetDelta,
                    i % 7 == 0 ? Vector3.Zero : new(-.25f, .5f, 0));
            Authored = Authored.Apply(edits);
        }
        if (shape != "moving") return;
        Seed[0] = DisturbanceEdit.Set(0, Seed[0].Disturbance!.Value with { Strength = 1.5, StrengthPerSecond = -2 });
        Seed[1] = DisturbanceEdit.Set(1, Seed[1].Disturbance!.Value with { Strength = 1.5, StrengthPerSecond = -1 });
        _movingEdits = new DisturbanceEdit[MovementPeriod][];
        _movingStates = new FlowDisturbance?[MovementPeriod + 1][];
        _movingStates[0] = Seed.Select(e => e.Disturbance).ToArray();
        for (int i = 0; i < MovementPeriod; i++)
        {
            _movingEdits[i] = i switch
            {
                0 => [Seed[0], Seed[1]],
                2 => [Move(0, 1, 1)],
                4 => [Move(0, 2, .5)],
                6 => [Move(1, 2, .75)],
                _ => []
            };
            var next = (FlowDisturbance?[])_movingStates[i].Clone();
            foreach (var command in _movingEdits[i]) next[command.Id] = command.Disturbance;
            for (int j = 0; j < next.Length; j++)
                if (next[j] is { } source)
                {
                    double strength = source.Strength + source.StrengthPerSecond * StepSeconds;
                    next[j] = strength <= 0 ? null : source with { Strength = strength };
                }
            _movingStates[i + 1] = next;
        }
    }

    private DisturbanceEdit Move(int id, int owner, double strength)
    {
        var seed = Seed[id].Disturbance!.Value;
        var cell = Lattice.Resolve(Lattice.GetCenter(Fine(owner, 0)), seed.Cell.Depth);
        return DisturbanceEdit.Set(id, seed with { Cell = cell, Strength = strength });
    }

    public ReadOnlySpan<DisturbanceEdit> Commands(int step)
        => _movingEdits is null ? [] : _movingEdits[(step - 1) % MovementPeriod];

    public ActiveLocalFlow Create(LocalFlowLayout layout = LocalFlowLayout.Compressed)
    {
        var component = new ActiveLocalFlow(Authored, layout);
        component.Advance(0, Seed);
        component.Publish();
        return component;
    }

    public DomainPoint[] Queries(string shape, int count, bool shuffled)
    {
        var points = new DomainPoint[count];
        var bounds = shape is "local" or "overlap" ? new DomainBounds(LocalBounds.Min, new(0, 16, 16)) : LocalBounds;
        WindAdvection.Initialize(points, bounds, 4183);
        for (int i = 0; i < points.Length; i++)
        {
            if ((i & 1) != 0 || Seed.Length == 0) continue;
            int slots = shape switch { "local" => Math.Min(64, Seed.Length), "overlap" => 1, _ => Seed.Length };
            int index = (i / 2) % slots;
            points[i] = Lattice.GetCenter(Seed[index].Disturbance!.Value.Cell);
        }
        if (shuffled) new Random(6991).Shuffle(points.AsSpan());
        else Array.Sort(points, static (a, b) =>
        {
            int x = a.X.CompareTo(b.X), y = a.Y.CompareTo(b.Y);
            return x != 0 ? x : y != 0 ? y : a.Z.CompareTo(b.Z);
        });
        return points;
    }

    public FlowDisturbance? SourceAt(int id, int step)
    {
        if (_movingStates is not null)
        {
            int phase = step == 0 ? 0 : (step - 1) % MovementPeriod + 1;
            return _movingStates[phase][id];
        }
        var source = Seed[id].Disturbance!.Value;
        return source with { Strength = source.Strength + source.StrengthPerSecond * StepSeconds * step };
    }

    public Vector3 Expected(DomainPoint point, int step)
    {
        Span<Vector3> sums = stackalloc Vector3[FinestDepth - OwnerDepth + 1];
        sums.Clear();
        Span<CellAddress> path = stackalloc CellAddress[sums.Length];
        for (int i = 0; i < path.Length; i++) path[i] = Lattice.Resolve(point, OwnerDepth + i);
        for (int id = 0; id < Seed.Length; id++)
        {
            if (SourceAt(id, step) is not { } source) continue;
            int depth = source.Cell.Depth - OwnerDepth;
            if (path[depth] == source.Cell) sums[depth] += new Vector3((float)(source.Direction.X * source.Strength),
                (float)(source.Direction.Y * source.Strength), (float)(source.Direction.Z * source.Strength));
        }
        var dynamic = Vector3.Zero;
        foreach (var sum in sums) dynamic += sum;
        var authored = Authored.Sample(point);
        return dynamic == Vector3.Zero ? authored : authored + dynamic;
    }

    private CellAddress Fine(int owner, int cell)
    {
        const int side = 16, perAxis = 32;
        var p = new DomainPoint(side * (owner % perAxis - 1) + cell % side + .5,
            side * (owner / perAxis % perAxis) + cell / side % side + .5,
            side * (owner / perAxis / perAxis) + cell / side / side + .5);
        return Lattice.Resolve(p, FinestDepth);
    }
}
