namespace SpatialLab;

internal record struct NumericReduction(long Sum, int Above, int Count)
{
    public void Add(int value)
    {
        if (value == PreparedColumn.Missing)
            return;
        Sum += (long)value * 3 + 5;
        Above += value > 20 ? 1 : 0;
        Count++;
    }
}

internal static class PreparedConsumption
{
    public static NumericReduction Addresses(PreparedSnapshot view, NumericContext context)
    {
        NumericReduction result = default;
        for (int p = 0; p < view.ParentCount; p++)
        for (int k = 0; k < PreparedParent.Fanout; k++)
        for (int local = 0; local < view.Length(false); local++)
            result.Add(view.Parent(p).Child(k)?.Primary.Value(local, context) ?? PreparedColumn.Missing);
        return result;
    }

    public static NumericReduction Indexed(PreparedSnapshot view, NumericContext context)
    {
        NumericReduction result = default;
        foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
                for (int local = 0; local < child.Primary.Length; local++)
                    result.Add(child.Primary.Value(local, context));
        return result;
    }

    public static NumericReduction Segmented(PreparedSnapshot view, NumericContext context)
    {
        NumericReduction result = default;
        foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
                ReduceBlock(child.Primary, context, ref result);
        return result;
    }

    public static void ReduceBlock(PreparedColumn column, NumericContext context, ref NumericReduction result)
    {
        if (column.TryBorrowDense(out var values))
        {
            int basis = context.EffectiveBase;
            if (column.Absolute == 0)
            {
                foreach (short value in values)
                    result.Add((basis + value) * context.Scale);
                return;
            }
            for (int i = 0; i < values.Length; i++)
                result.Add((values[i] + ((column.Absolute & (1UL << i)) == 0 ? basis : 0)) * context.Scale);
            return;
        }
        for (int i = 0; i < column.Length; i++)
            result.Add(column.Value(i, context));
    }

    public static NumericReduction CopyOneAtATime(PreparedSnapshot view, NumericContext context, Span<int> scratch)
    {
        var block = scratch[..view.Length(false)];
        NumericReduction result = default;
        foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
            {
                child.Primary.CopyEffective(block, context);
                foreach (int value in block)
                    result.Add(value);
            }
        return result;
    }

    public static int Gather(PreparedSnapshot view, NumericContext context, Span<int> scratch)
    {
        int end = 0;
        int length = view.Length(false);
        foreach (var parent in view.Parents)
            foreach (var child in parent.Children)
            {
                child.Primary.CopyEffective(scratch.Slice(end, length), context);
                end += length;
            }
        return end;
    }

    public static NumericReduction Reduce(ReadOnlySpan<int> values)
    {
        NumericReduction result = default;
        foreach (int value in values)
            result.Add(value);
        return result;
    }
}
