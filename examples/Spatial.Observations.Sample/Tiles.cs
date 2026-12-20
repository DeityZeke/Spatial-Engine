// Consumer-owned FIFO. One validated source per session, one horizontal layer.
// With bypass enabled a full cache serves misses directly instead of evicting.
internal sealed class Tiles(Observation<Vector3> source, int budget, bool bypass = false)
{
    private readonly Region<Vector3>?[] slots = new Region<Vector3>[budget];
    private int next;

    public Reading<Vector3> Read(Point p) => Read(p, out _);

    public Reading<Vector3> Read(Point p, out int evaluations)
    {
        evaluations = 1;
        if (!p.In(Workshop.Slice)) return source.Read(p);
        foreach (var page in slots)
        {
            if (page is null) break;
            if (!p.In(page.Bounds)) continue;
            evaluations = 0;
            return page.Read(p);
        }
        if (budget == 0 || (bypass && slots[next] != null)) return source.Read(p);
        long x = (p.X + 12000) / 1000 * 1000 - 12000;
        long z = (p.Z + 14000) / 1000 * 1000 - 14000;
        var fresh = new Region<Vector3>(source, new(x, 1000, z, x + 1000, 1250, z + 1000), 250, 16);
        slots[next] = fresh;
        next = (next + 1) % budget;
        evaluations = fresh.Count;
        return fresh.Read(p);
    }

    public void Retire()
    {
        Array.Clear(slots);
        next = 0;
    }
}
