namespace SpatialLab;

// At most 28 bits per axis: logical depth 30 with a four-cell terminal.
// Each axis stores relative descendant prefix bits. High bits select the first step.
internal readonly record struct PathPrefix(uint X, uint Y, uint Z, int Length, bool EndpointFull)
{
    private const int AxisBits = DomainLattice.MaximumDepth - 2;
    private const uint AxisMask = (1u << AxisBits) - 1;
    private const ulong Tag = 1UL << 63;
    private const ulong Marker = 1UL << 62;
    private const ulong LowMask = Marker - 1;
    private const ulong HighMask = (1UL << 22) - 1;

    // A normal branch's full mask is a subset of its presence mask.
    public static bool IsEncoded(SiblingNode node) => (node.Full & ~node.Presence & Tag) != 0;

    public static PathPrefix Decode(SiblingNode node) => new(
        (uint)(node.Presence & AxisMask),
        (uint)((node.Presence >> AxisBits) & AxisMask),
        (uint)(((node.Presence & LowMask) >> (2 * AxisBits)) | ((node.Full & HighMask) << 6)),
        (int)((node.Full >> 22) & 31), (node.Full & (1UL << 27)) != 0);

    public SiblingNode Encode(object endpoint)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Length, AxisBits);
        if ((X | Y | Z) >= 1u << Length)
            throw new ArgumentOutOfRangeException(nameof(endpoint), "Path coordinates exceed the prefix length.");

        ulong low = X | ((ulong)Y << AxisBits) | ((ulong)Z << (2 * AxisBits) & LowMask);
        ulong high = ((ulong)Z >> 6) | ((ulong)Length << 22) | (EndpointFull ? 1UL << 27 : 0);
        return new SiblingNode(low | Marker, high | Tag, endpoint);
    }

    public int Steps(int maxStep) => (Length + maxStep - 1) / maxStep;

    public ulong HeadBit(int step)
    {
        int drop = Length - step;
        return 1UL << TreeCoordinates.Morton((int)(X >> drop), (int)(Y >> drop), (int)(Z >> drop));
    }

    public PathPrefix Tail(int step)
    {
        int length = Length - step;
        uint mask = (1u << length) - 1;
        return new PathPrefix(X & mask, Y & mask, Z & mask, length, EndpointFull);
    }

    public PathPrefix Prepend(int key, int step)
    {
        var head = TreeCoordinates.ChildMin(default, key, 0);
        return new PathPrefix(X | (uint)head.X << Length, Y | (uint)head.Y << Length, Z | (uint)head.Z << Length,
            Length + step, EndpointFull);
    }

    public static PathPrefix Single(int key, int step, bool full) => default(PathPrefix).Prepend(key, step) with { EndpointFull = full };

    public GridPoint Descendant(GridPoint min, int parentShift, int prefixLength)
    {
        int drop = Length - prefixLength;
        int shift = parentShift - prefixLength;
        return new GridPoint(min.X + ((long)(X >> drop) << shift), min.Y + ((long)(Y >> drop) << shift),
            min.Z + ((long)(Z >> drop) << shift));
    }

    public bool Contains(GridPoint brick, int remaining)
    {
        int shift = remaining - Length;
        long mask = (1L << Length) - 1;
        return ((brick.X >> shift) & mask) == X && ((brick.Y >> shift) & mask) == Y && ((brick.Z >> shift) & mask) == Z;
    }

    public SiblingNode AsBranch(object endpoint)
    {
        ulong bit = HeadBit(Length);
        return new SiblingNode(bit, EndpointFull ? bit : 0, endpoint);
    }

    public SiblingNode ExposeHead(SiblingNode encoded, int step, int maxStep, ref TreeUpdateWork work, out SiblingNode head)
    {
        var tail = Tail(step);
        bool tailEncoded = tail.Steps(maxStep) > 1;
        work.OmittedDelta--;
        work.PathCountDelta += tailEncoded ? 0 : -1;
        work.PathLevelsDelta += (tailEncoded ? tail.Length : 0) - Length;
        head = encoded with { Presence = HeadBit(step), Full = 0 };
        return tailEncoded ? tail.Encode(encoded.Children) : tail.AsBranch(encoded.Children);
    }
}

internal readonly record struct PathCursor(object Group) : ITreeCursor<PathCursor, SiblingNode>
{
    public static bool HasPaths => true;

    public bool TryPath(int index, out PathPrefix prefix, out PathCursor endpoint)
    {
        var slot = Branch(index);
        bool encoded = PathPrefix.IsEncoded(slot);
        prefix = encoded ? PathPrefix.Decode(slot) : default;
        endpoint = encoded ? new PathCursor(slot.Children) : default;
        return encoded;
    }
    public SiblingNode Branch(int index) => ((SiblingNode[])Group)[index];
    public BrickEntry Terminal(int index) => ((BrickEntry[])Group)[index];
    public PathCursor Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new PathCursor(branch.Children);
    }
}
