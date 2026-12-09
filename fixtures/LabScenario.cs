namespace SpatialLab;

internal enum LabScene { Building, Sparse, Excavation, Fragmented }
internal enum LabEditKind { Occupy, Clear, NonresidentBrick, EmptyBrick }
internal readonly record struct LabEdit(LabEditKind Kind, GridPoint Position);
internal readonly record struct LabFrame(string Name, LabEdit[] Edits, BrickRayResult Expected);

internal readonly record struct LabOptions(
    LabScene Scene, int Width = 32, int Height = 8, int FinestDepth = 12, int Density = 50,
    int Spacing = 16, int RemoteBricks = 0, int Detail = 1, uint Seed = 0x5A152026);

internal sealed record LabScenario(
    LabOptions Options, DomainLattice Lattice, GridBounds Visible, GridPoint Sample, VoxelRay Ray,
    LabEdit[] Initial, BrickRayResult ExpectedInitial, LabFrame[] Frames)
{
    public const int MaxInitialVoxels = 9_216;

    public static LabScenario Generate(LabOptions options)
    {
        if (!Enum.IsDefined(options.Scene) || options.Width is < 16 or > 48 || options.Width % 8 != 0
            || options.Height is < 4 or > 12 || options.Height % 4 != 0 || options.FinestDepth is < 8 or > 16
            || options.Density is < 0 or > 100 || options.Spacing is < 1 or > 64
            || options.RemoteBricks is < 0 or > 8 || options.Detail is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(options), "Scenario controls exceed the bounded laboratory range.");

        DomainLattice lattice = new(options.FinestDepth, 12, 12, 12);
        return options.Scene == LabScene.Sparse ? Sparse(options, lattice) : Bounded(options, lattice);
    }

    public string Fingerprint()
    {
        ulong hash = 14695981039346656037UL;
        Mix((uint)Options.Scene);
        Mix((uint)Options.Width);
        Mix((uint)Options.Height);
        Mix((uint)Options.FinestDepth);
        Mix((uint)Options.Density);
        Mix((uint)Options.Spacing);
        Mix((uint)Options.RemoteBricks);
        Mix((uint)Options.Detail);
        Mix(Options.Seed);
        foreach (LabEdit edit in Initial)
            Add(edit);
        foreach (var frame in Frames)
        {
            Mix((ulong)frame.Edits.Length);
            foreach (LabEdit edit in frame.Edits)
                Add(edit);
        }
        return hash.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);

        void Add(LabEdit edit)
        {
            Mix((uint)edit.Kind);
            Mix(unchecked((ulong)edit.Position.X));
            Mix(unchecked((ulong)edit.Position.Y));
            Mix(unchecked((ulong)edit.Position.Z));
        }

        void Mix(ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                hash = unchecked((hash ^ (byte)value) * 1099511628211UL);
                value >>= 8;
            }
        }
    }

    private static LabScenario Bounded(LabOptions options, DomainLattice lattice)
    {
        int left = -options.Width / 2, right = -left;
        var visible = new GridBounds(new(left, 0, -8), new(right, options.Height, 8));
        var initial = new List<LabEdit>();
        var cuts = new List<GridPoint>();
        uint random = options.Seed;
        for (int z = -8; z < 8; z++)
        for (int y = 0; y < options.Height; y++)
        for (int x = left; x < right; x++)
        {
            bool beam = y is 1 or 2 && z is 1 or 2;
            bool cut = options.Scene switch
            {
                LabScene.Building => x == 0 && beam,
                LabScene.Excavation => beam,
                _ => y == 1 && z == 1 && x == left
            };
            bool filled = options.Scene switch
            {
                LabScene.Building => x == 0 || z is -8 or 7 || y % 4 == 0
                    || (x == right / 2 && y >= 4) || (z == -2 && x < 0 && y < 4),
                LabScene.Excavation => true,
                _ => cut || !(y == 1 && z == 1) && Fragment(x, y, z)
            };
            if (filled)
                initial.Add(new LabEdit(LabEditKind.Occupy, new GridPoint(x, y, z)));
            if (cut)
                cuts.Add(new GridPoint(x, y, z));
        }

        if (initial.Count > MaxInitialVoxels)
            throw new InvalidOperationException("The scenario exceeded its volume budget.");
        var sample = new GridPoint(options.Scene == LabScene.Building ? 0 : left, 1, 1);
        var ray = new VoxelRay(new(left - 2, 1.5, 1.5), new(1, 0, 0), options.Width + 4);
        var hit = Hit(sample, sample.X - ray.Origin.X);
        string open = options.Scene == LabScene.Building ? "Open ground-floor doorway" :
            options.Scene == LabScene.Excavation ? "Excavate tunnel" : "Clear witness voxel";
        string close = options.Scene == LabScene.Building ? "Close test doorway" :
            options.Scene == LabScene.Excavation ? "Refill tunnel" : "Restore witness voxel";
        return new LabScenario(options, lattice, visible, sample, ray, initial.ToArray(), hit,
            [new LabFrame(open, Marks(cuts, LabEditKind.Clear), new BrickRayResult(RayProof.Miss, QueryStop.Complete)),
            new LabFrame(close, Marks(cuts, LabEditKind.Occupy), hit)]);

        bool Fragment(int x, int y, int z)
        {
            random = KickoffFixture.Next(random);
            return options.Density == 50 ? ((x ^ y ^ z ^ (int)options.Seed) & 1) == 0 :
                (random >> 16) * 100 < options.Density * 65_536;
        }
    }

    private static LabScenario Sparse(LabOptions options, DomainLattice lattice)
    {
        int last = options.Spacing * 4;
        var visible = new GridBounds(new(-4, 0, 0), new(last + 4, 8, 12));
        var anchor = new List<LabEdit>();
        for (int i = 0; i < options.Detail; i++)
            anchor.Add(new LabEdit(LabEditKind.Occupy, new GridPoint(i & 3, 2, i / 4)));

        var witness = new GridPoint(last + 1, 1, 1);
        var initial = new List<LabEdit>(anchor) { new(LabEditKind.Occupy, witness) };
        for (int i = 0; i < options.RemoteBricks; i++)
        {
            var min = new GridPoint((i & 1) * last, ((i >> 1) & 1) * 4, 4 + (i >> 2) * 4);
            initial.Add(new LabEdit(LabEditKind.Occupy, min));
        }

        var ray = new VoxelRay(new(-2, 1.5, 1.5), new(1, 0, 0), last + 8);
        var hit = Hit(witness, last + 3);
        var gap = new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, hit.Candidate);
        LabEdit[] load = [new LabEdit(LabEditKind.EmptyBrick, default), ..anchor];
        return new LabScenario(options, lattice, visible, witness, ray, initial.ToArray(), hit,
            [new LabFrame("Unload near brick", [new LabEdit(LabEditKind.NonresidentBrick, default)], gap),
            new LabFrame("Restore near brick", load, hit)]);
    }

    private static LabEdit[] Marks(List<GridPoint> cells, LabEditKind kind) =>
        cells.Select(cell => new LabEdit(kind, cell)).ToArray();

    private static BrickRayResult Hit(GridPoint cell, double t) =>
        new(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(cell, new RayInterval(t, t + 1)));
}
