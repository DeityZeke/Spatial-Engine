namespace SpatialLab;

internal sealed class ItemWorkload(WorkloadItem[] items, IWorkloadItemIndex index)
{
    public const int LargestHalf = 40;
    private readonly List<int> _candidates = [];
    public List<int> Results { get; } = [];
    public List<long> Pairs { get; } = [];
    public ItemQueryWork Work;

    public void Range(GridBounds box, bool points = false)
    {
        Begin(points ? box : Envelope(box));
        foreach (int id in _candidates)
        {
            Work.PayloadReads++;
            if (points ? WorkloadGeometry.Contains(box, items[id].Center) : WorkloadGeometry.Intersects(box, items[id].Bounds))
                Results.Add(id);
        }
        Results.Sort();
    }

    public void Radius(GridPoint center, int radius)
    {
        Reset();
        var envelope = WorkloadGeometry.Around(center, radius);
        if (index is PublishedItemBins bins && bins.ShapeAware)
            bins.Retained(envelope, _candidates, ref Work, new BinSphere(center, radius));
        else
            index.Range(envelope, _candidates, ref Work);
        foreach (int id in _candidates)
        {
            Work.PayloadReads++;
            if (WorkloadGeometry.Distance(items[id].Center, center) <= (long)radius * radius)
                Results.Add(id);
        }
        Results.Sort();
    }

    public void Nearest(GridPoint center, int count)
    {
        Results.Clear();
        Work = default;
        index.Nearest(center, count, Results, ref Work);
    }

    public void Frustum(WorkloadFrustum camera)
    {
        Reset();
        var envelope = Envelope(camera.Envelope);
        if (index is PublishedItemBins bins && bins.ShapeAware)
            bins.Retained(envelope, _candidates, ref Work, new BinFrustum(camera));
        else
            index.Range(envelope, _candidates, ref Work);
        foreach (int id in _candidates)
        {
            Work.PayloadReads++;
            if (camera.Intersects(items[id].Bounds))
                Results.Add(id);
        }
        Results.Sort();
    }

    public long CandidatePairs { get; private set; }

    public void OverlappingPairs(int sourceCount)
    {
        Pairs.Clear();
        CandidatePairs = 0;
        Work = default;
        for (int i = 0; i < sourceCount; i++)
        {
            var bounds = items[i].Bounds;
            _candidates.Clear();
            index.Range(Envelope(bounds), _candidates, ref Work);
            foreach (int id in _candidates)
            {
                if (id <= i)
                    continue;
                CandidatePairs++;
                Work.PayloadReads++;
                if (WorkloadGeometry.Intersects(bounds, items[id].Bounds))
                    Pairs.Add(((long)i << 32) | (uint)id);
            }
        }
        Pairs.Sort();
    }

    private GridBounds Envelope(GridBounds box) => index is PublishedItemBins or AssociationItemIndex ? WorkloadGeometry.Expand(box, LargestHalf) : box;

    private void Begin(GridBounds box)
    {
        Reset();
        index.Range(box, _candidates, ref Work);
    }

    private void Reset()
    {
        Work = default;
        _candidates.Clear();
        Results.Clear();
    }

    public static WorkloadItem[] Scene(int count, string scene)
    {
        uint state = 0x71A17A;
        var result = new WorkloadItem[count];
        for (int i = 0; i < count; i++)
        {
            int spread = scene == "clustered" ? 96 : 2048;
            int x = Next(spread), y = Next(spread), z = Next(spread);
            if (scene == "clustered")
            {
                x += (i % 4 - 2) * 192;
                y += ((i / 4) % 4 - 2) * 192;
            }
            if (scene == "surface")
                z = 2 * (x >> 5) + (y >> 6) + z % 3;
            int half = scene == "objects" ? (i % 13 == 0 ? LargestHalf : 1 + (int)(state % 9)) : 0;
            result[i] = new(new(x, y, z), half);
        }
        if (count >= 5)
        {
            result[0] = new(new(-8, 0, 0), scene == "objects" ? 40 : 0);
            result[1] = new(new(-8, 0, 0), 0);
            result[2] = new(new(8, 0, 0), 0);
            result[3] = new(new(1, 7, -3), 0);
            result[4] = new(new(-1, -1, 0), 0);
        }
        return result;

        int Next(int extent)
        {
            state = unchecked(state * 1664525 + 1013904223);
            return (int)((state >> 8) % (uint)(2 * extent)) - extent;
        }
    }
}
