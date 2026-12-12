using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureWindPreparation(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        switch (scene)
        {
            case "quantize": MeasureQuantizer(rows, profile, size); return;
            case "regional": MeasureRegional(rows, profile, size); return;
            case "temporal": MeasureTemporal(rows, profile, size); return;
            case "concurrent": MeasurePreparedReaders(rows, profile, size); return;
            default:
                if (scene.StartsWith("particles-", StringComparison.Ordinal))
                {
                    MeasurePreparedParticles(rows, profile, size, scene["particles-".Length..]);
                    return;
                }
                throw new ArgumentException("Unknown prepared wind scene.", nameof(scene));
        }
    }

    private static void MeasureQuantizer(List<AppMeasurement> rows, string profile, int count)
    {
        var (field, _, _, _) = BuildWind(profile, 256);
        var points = WindPositions(count);
        foreach (int depth in new[] { 0, 3, 5, 9, 15, 30 })
        {
            var configured = field.WithEvaluationDepth(depth);
            var prepared = field.Lattice.PrepareQuantization(depth);
            var expected = points.Select(p => field.Lattice.GetCenter(field.Lattice.Resolve(p, depth))).ToArray();
            for (int i = 0; i < count; i++)
                Check(prepared.QuantizeToCenter(points[i]) == expected[i] && field.Lattice.QuantizeToCenter(points[i], depth) == expected[i],
                    "exact quantization against R2.0 composition");
            Measure("resolve-and-center", i => field.Lattice.GetCenter(field.Lattice.Resolve(points[i], depth)));
            Measure("direct-center", i => field.Lattice.QuantizeToCenter(points[i], depth));
            Measure("prepared-center", i => prepared.QuantizeToCenter(points[i]));
            var expectedXZ = expected.Select(p => p with { Y = 0 }).ToArray();
            MeasureApp(rows, "Q01", $"prepared-horizontal-{depth}", count, 8192, i =>
            {
                return WindPointHash(prepared.QuantizeHorizontalToCenter(points[i % count]));
            }, i => WindPointHash(expectedXZ[i % count]));
            var velocity = expected.Select(p => WindHash(field.SampleSource(p, 3))).ToArray();
            MeasureApp(rows, "Q01", $"{profile}-reference-{depth}", count, 8192,
                i => WindHash(field.SampleSource(field.Lattice.GetCenter(field.Lattice.Resolve(points[i % count], depth)), 3)),
                i => velocity[i % count]);
            MeasureApp(rows, "Q01", $"{profile}-quantized-{depth}", count, 8192,
                i => WindHash(configured.Evaluate(points[i % count], 3)), i => velocity[i % count]);
            MeasureApp(rows, "Q01", $"{profile}-prepared-{depth}", count, 8192,
                i => WindHash(field.SampleSource(prepared.QuantizeToCenter(points[i % count]), 3)), i => velocity[i % count]);
            MeasureApp(rows, "Q01", $"{profile}-prepared-specialized-{depth}", count, 8192,
                i => WindHash(WindField.ReadQuantized(field.Source, prepared, points[i % count], 3)), i => velocity[i % count]);
            var continuous = points.Select(p => WindHash(field.SampleSource(p, 3))).ToArray();
            MeasureApp(rows, "Q01", $"{profile}-continuous-{depth}", count, 8192,
                i => WindHash(field.SampleSource(points[i % count], 3)), i => continuous[i % count]);

            void Measure(string name, Func<int, DomainPoint> read) =>
                MeasureApp(rows, "Q01", $"{name}-{depth}", count, 8192,
                    i => WindPointHash(read(i % count)), i => WindPointHash(expected[i % count]));
        }
        MeasureApp(rows, "Q01", "varying-depth-setup", 31, 8192, i =>
        {
            var setup = field.Lattice.PrepareQuantization(i % 31);
            return ReferenceEquals(setup.Lattice, field.Lattice) ? (uint)setup.Depth : ulong.MaxValue;
        }, i => (uint)(i % 31), memory: new { QuantizerBytes = Unsafe.SizeOf<LatticeQuantizer>() });
    }
}
