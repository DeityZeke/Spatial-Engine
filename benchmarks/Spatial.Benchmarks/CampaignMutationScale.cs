namespace SpatialLab;

internal sealed partial class Campaign
{
    private void MutationScale()
    {
        foreach (int count in new[] { 16, 512, 4096, 16384 })
            Toggle("same-root-bricks", count, count, 0);
        foreach (int count in directoryStudy ? new[] { 1, 64, 1024, 16384, 65536 } : new[] { 1, 64, 1024, 16384 })
            Toggle("populated-roots", count, 128, count - 1);

        void Toggle(string name, int axis, int local, int other)
        {
            var witness = new GridPoint(1, 0, 0);
            LabEdit[] initial = [.. Enumerable.Range(0, local).Select(i => Occupy((i & 63) * 4, ((i >> 6) & 63) * 4, (i >> 12) * 4)),
                .. Enumerable.Range(1, other).Select(i => Occupy(i * 4096L, 0, 0)), new(LabEditKind.Occupy, witness)];
            var fixture = new EditFixture(initial, [new(LabEditKind.Clear, witness)], [new(LabEditKind.Occupy, witness)],
                [Ray(-1, 0.5, 0.5, 8), Ray(0.75, 0.5, 0.5, 2.5), Ray(-1, 1.5, 0.5, 16), Ray(0.75, 0.25, 0.25, 2.5)]);
            MeasureEdits(fixture, axis, 0, 0, 16, name);
        }
    }
}
