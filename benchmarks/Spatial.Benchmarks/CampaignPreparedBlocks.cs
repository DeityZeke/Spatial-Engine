using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private void PreparedBlocks()
    {
        var context = new NumericContext(14, AggregateProvider.Create(3));
        foreach (int width in new[] { 8, 64 })
        foreach (int blocks in new[] { 1, 8, 64, 1024, 8192 })
        {
            var view = PreparedFixture.Create(Math.Max(1, blocks / 8), width, mixed: false, blocks == 1 ? (byte)1 : byte.MaxValue);
            PreparedScans($"dense{width}", blocks, view, context);
        }
        foreach (int blocks in new[] { 8, 64, 1024 })
            PreparedScans("mixed64", blocks, PreparedFixture.Create(blocks / 8, 64, mixed: true), context);

        foreach (int parents in new[] { 1, 8, 128 })
            PreparedRefresh(parents, context);
        PreparedPublication(context);
    }

    private void PreparedScans(string shape, int blocks, PreparedSnapshot view, NumericContext context)
    {
        int width = view.Length(false);
        int operations = Math.Clamp(196608 / (blocks * width), 4, 2048);
        var scratch = new int[blocks * width];
        var oracle = PreparedConsumption.Addresses(view, context);
        Check(oracle == PreparedConsumption.Segmented(view, context), "prepared segments");
        Check(oracle == PreparedConsumption.Indexed(view, context), "prepared indices");
        Check(oracle == PreparedConsumption.CopyOneAtATime(view, context, scratch), "prepared selected copy");
        int copied = PreparedConsumption.Gather(view, context, scratch);
        Check(oracle == PreparedConsumption.Reduce(scratch.AsSpan(0, copied)), "prepared gathering");
        long payload = 0;
        foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
                payload += child.Primary.PayloadBytes;
        var memory = new { PrimaryPayloadBytes = payload, ScratchBytes = scratch.Length * sizeof(int), MandatoryBytes = 0 };

        Measure($"{shape}-addresses", blocks, operations, _ => HashPrepared(PreparedConsumption.Addresses(view, context)), memory: memory);
        Measure($"{shape}-indexed", blocks, operations, _ => HashPrepared(PreparedConsumption.Indexed(view, context)), memory: memory);
        Measure($"{shape}-segmented", blocks, operations, _ => HashPrepared(PreparedConsumption.Segmented(view, context)),
            new { NumericBytes = payload, Blocks = blocks }, memory);
        Measure($"{shape}-copy-one", blocks, operations, _ => HashPrepared(PreparedConsumption.CopyOneAtATime(view, context, scratch)),
            new { BytesCopied = width * blocks * sizeof(int), Blocks = blocks }, new { ScratchBytes = width * sizeof(int), MandatoryBytes = 0 });
        Measure($"{shape}-gather-process", blocks, operations, _ =>
        {
            int end = PreparedConsumption.Gather(view, context, scratch);
            return HashPrepared(PreparedConsumption.Reduce(scratch.AsSpan(0, end)));
        }, new { BytesCopied = width * blocks * sizeof(int), Blocks = blocks }, memory);
        Measure($"{shape}-gather-only", blocks, operations, i =>
        {
            int end = PreparedConsumption.Gather(view, context, scratch);
            return (ulong)(uint)scratch[i % end];
        }, new { BytesCopied = width * blocks * sizeof(int), Blocks = blocks }, memory);
        Measure($"{shape}-process-buffer", blocks, operations,
            _ => HashPrepared(PreparedConsumption.Reduce(scratch.AsSpan(0, copied))), new { BytesRead = copied * sizeof(int) }, memory);

        long DirectSum(NumericContext input)
        {
            long sum = 0;
            foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
            for (int i = 0; i < width; i++)
            {
                int value = child.Primary.Value(i, input);
                sum += value == PreparedColumn.Missing ? 0 : value;
            }
            return sum;
        }
        long PreparedSum(NumericContext input)
        {
            long sum = 0;
            foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
                sum += child.Primary.RelativeSum(input);
            return sum;
        }
        var shifted = context with { Base = 33 };
        Check(DirectSum(shifted) == PreparedSum(shifted) && DirectSum(context) == PreparedSum(context), "relative sum");
        Measure($"{shape}-base-sum-direct", blocks, operations, i => (ulong)DirectSum((i & 1) == 0 ? context : shifted));
        Measure($"{shape}-base-sum-prepared", blocks, operations, i => (ulong)PreparedSum((i & 1) == 0 ? context : shifted));
    }

    private void PreparedRefresh(int parents, NumericContext context)
    {
        const int width = 64;
        var view = PreparedFixture.Create(parents, width, mixed: true);
        int blocks = parents * 8;
        var one = view.SetValue(0, 4, secondary: false, 0, 13, absolute: true);
        var secondary = view.SetValue(0, 4, secondary: true, 0, 13, absolute: true);
        var removed = view.Replace(0, 0, null);
        var regional = view;
        var all = PreparedFixture.Create(parents, width, mixed: true);
        for (int parent = 0; parent < parents; parent++)
            regional = regional.SetValue(parent, 4, secondary: false, 0, 13, absolute: true);
        foreach (var fixture in new (string Name, PreparedSnapshot Snapshot, NumericContext Context)[]
        {
            ("same", view, context),
            ("one", one, context),
            ("unrelated-column", secondary, context),
            ("regional", regional, context),
            ("complete", all, context),
            ("relocated", removed, context),
            ("base", view, context with { Base = 31 }),
            ("provider", view, context with { Provider = context.Provider.SetDelta(5) }),
            ("irrelevant", view, context with { Provider = context.Provider.ChangeUnrelated() })
        })
        {
            int iterations = Math.Clamp(96000 / (blocks * width), 4, 256) & ~1;
            var oldExpected = PreparedConsumption.Addresses(view, context);
            var newExpected = PreparedConsumption.Addresses(fixture.Snapshot, fixture.Context);
            var scratch = new int[blocks * width];
            Measure($"refresh-{fixture.Name}-gather", blocks, iterations, i =>
            {
                var after = (i & 1) == 1;
                int copied = PreparedConsumption.Gather(after ? fixture.Snapshot : view, after ? fixture.Context : context, scratch);
                return HashPrepared(PreparedConsumption.Reduce(scratch.AsSpan(0, copied)));
            }, memory: new { ScratchBytes = scratch.Length * sizeof(int) });
            Measure($"refresh-{fixture.Name}-segmented", blocks, iterations, i => HashPrepared((i & 1) == 1
                ? PreparedConsumption.Segmented(fixture.Snapshot, fixture.Context) : PreparedConsumption.Segmented(view, context)));
            foreach (var identity in Enum.GetValues<PreparedIdentity>())
            foreach (var destination in Enum.GetValues<PreparedDestination>())
            {
                var buffer = new PreparedBuffer(parents, width, identity, destination);
                buffer.Refresh(view, false, context);
                Check(PreparedConsumption.Reduce(buffer.Values) == oldExpected, "consumer buffer start");
                var work = buffer.Refresh(fixture.Snapshot, false, fixture.Context);
                Check(PreparedConsumption.Reduce(buffer.Values) == newExpected, "consumer buffer transition");
                buffer.Refresh(view, false, context);
                var metadata = new { work.Checked, work.Refreshed, work.Reused, work.CopiedBytes, Destination = destination.ToString() };
                var memory = new { buffer.ScratchBytes };
                Measure($"refresh-{fixture.Name}-{identity}-{destination}", blocks, iterations, i =>
                {
                    bool after = (i & 1) == 1;
                    buffer.Refresh(after ? fixture.Snapshot : view, false, after ? fixture.Context : context);
                    return HashPrepared(PreparedConsumption.Reduce(buffer.Values));
                }, metadata, memory);
                if (identity == PreparedIdentity.Column && destination == PreparedDestination.Stable)
                {
                    buffer.Refresh(fixture.Snapshot, false, fixture.Context);
                    Measure($"validation-and-copy-{fixture.Name}", blocks, iterations, i =>
                    {
                        bool after = (i & 1) == 1;
                        var touched = buffer.Refresh(after ? fixture.Snapshot : view, false, after ? fixture.Context : context);
                        return (ulong)touched.Refreshed;
                    }, metadata, memory);
                }
            }
        }
    }

    private void PreparedPublication(NumericContext context)
    {
        var view = PreparedFixture.Create(128, 64, mixed: false);
        var replacement = PreparedFixture.Create(1, 64, mixed: true).Parent(0).Child(4);
        foreach (int histories in new[] { 0, 2, 8 })
        {
            var old = new PreparedSnapshot?[histories];
            var working = view;
            Measure("consumer-publish-one-column", histories, 128, i =>
            {
                if (i == 0)
                    working = view;
                var seed = working;
                working = working.SetValue(0, 4, secondary: false, i & 31, (short)i, absolute: false);
                if (old.Length != 0)
                    old[i % old.Length] = seed;
                return (ulong)working.Parent(0).Child(4)!.Primary.RelativeSum(context);
            }, new { RootsCopied = view.ParentCount, ChildSlotsCopied = 8, ColumnBytes = 128 });
            working = view;
            Measure("consumer-publish-whole-block", histories, 128, i =>
            {
                if (i == 0)
                    working = view;
                var seed = working;
                working = working.Replace(0, 4, (i & 1) == 0 ? replacement : view.Parent(0).Child(4));
                if (old.Length != 0)
                    old[i % old.Length] = seed;
                return (ulong)working.Parent(0).Child(4)!.Primary.RelativeSum(context);
            }, new { RootsCopied = view.ParentCount, ChildSlotsCopied = 8, ReusedColumnBlocks = 2 });
            GC.KeepAlive(old);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong HashPrepared(NumericReduction result) => Mix(Mix((ulong)result.Sum, (ulong)result.Above), (ulong)result.Count);
}
