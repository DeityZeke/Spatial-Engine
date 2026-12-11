namespace SpatialLab;

internal enum PrefixDistribution { None, Single, Clustered, Distributed, MostlySparse }

internal static class SubtreeFixture
{
    public const int Depth = 12;
    public static DomainLattice Lattice() => new(Depth, Depth, Depth, Depth);
    public static GridPoint Head(int index) => new((index & 3) * 1024, (index >> 2) * 1024, 0);
    public static GridPoint Exception(int head, int offset = 0)
    {
        var start = Head(head);
        return new(start.X + 12 + offset * 128, start.Y + 256, 1024);
    }

    public static LabEdit[] Edits(PrefixDistribution distribution)
    {
        var edits = new List<LabEdit>();
        for (int head = 0; head < 16; head++)
        {
            var start = Head(head);
            int branches = distribution == PrefixDistribution.MostlySparse && head != 15 ? 4 : 16;
            for (int n = 0; n < branches; n++)
            {
                int x = (n & 1) * 4 + (n & 2) * 8 + (n & 4) * 16 + (n & 8) * 32;
                edits.Add(new(LabEditKind.Occupy, start with { X = start.X + x }));
            }
        }
        switch (distribution)
        {
            case PrefixDistribution.Single:
                edits.Add(new(LabEditKind.Occupy, Exception(0)));
                break;
            case PrefixDistribution.Clustered:
                foreach (int head in new[] { 0, 1, 4, 5 })
                    edits.Add(new(LabEditKind.Occupy, Exception(head)));
                break;
            case PrefixDistribution.Distributed:
                for (int quadrant = 0; quadrant < 4; quadrant++)
                {
                    var point = Exception(0);
                    edits.Add(new(LabEditKind.Occupy, point with
                    {
                        X = point.X + (quadrant & 1) * 4096,
                        Y = point.Y + (quadrant >> 1) * 4096
                    }));
                }
                break;
        }
        return edits.ToArray();
    }
}
