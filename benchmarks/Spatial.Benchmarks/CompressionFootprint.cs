using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace SpatialLab;

internal static class CompressionFootprint
{
    public static void Run(string frozenCore)
    {
        var frozen = Assembly.LoadFile(Path.GetFullPath(frozenCore));
        var current = typeof(SiblingNode).Assembly;
        var rows = new[] { Describe(frozen, "FrozenG3"), Describe(current, "G3A") };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            WordBytes = IntPtr.Size,
            SiblingStride = Unsafe.SizeOf<SiblingNode>(),
            MixedStride = Unsafe.SizeOf<MixedSiblingNode>(),
            Repetitions = 32_768,
            Rows = rows
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static object Describe(Assembly core, string label)
    {
        var sibling = core.GetType("SpatialLab.SiblingNode", throwOnError: true)!;
        var mixed = core.GetType("SpatialLab.MixedSiblingNode");
        var parent = core.GetType("SpatialLab.ParentColumns", throwOnError: true)!;
        var path = core.GetType("SpatialLab.PathColumns", throwOnError: true)!;
        ulong[] presence = new ulong[32], words = new ulong[16];
        var links = new object[16];
        Expression[] parentValues = [Expression.Constant(presence), Expression.Constant(null, typeof(ulong[])),
            Expression.Constant(links), Expression.Constant(false), Expression.Constant(true)];
        return new
        {
            Label = label,
            OrdinaryArray = DescribeArray(sibling, 16),
            MixedArray = mixed is null ? null : DescribeArray(mixed, 16),
            ParentColumns = Allocated(Expression.New(Constructor(parent), parentValues.Take(Constructor(parent).GetParameters().Length))),
            PathColumns = Allocated(Expression.New(Constructor(path), Expression.Constant(presence), Expression.Constant(links), Expression.Constant(words))),
            PackedNumericArray = DescribeArray(typeof(ulong), presence.Length),
            ReferenceArray = DescribeArray(typeof(object), links.Length),
            PrefixNumericArray = DescribeArray(typeof(ulong), words.Length)
        };
    }

    private static ConstructorInfo Constructor(Type type) =>
        type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Single();

    private static object DescribeArray(Type element, int count)
    {
        long header = Allocated(Expression.NewArrayBounds(element, Expression.Constant(0)));
        long bytes = Allocated(Expression.NewArrayBounds(element, Expression.Constant(count)));
        return new { Header = header, Count = count, Bytes = bytes, Stride = (bytes - header) / count };
    }

    private static long Allocated(Expression expression)
    {
        var create = Expression.Lambda<Func<object>>(Expression.Convert(expression, typeof(object))).Compile();
        for (int i = 0; i < 256; i++)
            GC.KeepAlive(create());
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 32_768; i++)
            GC.KeepAlive(create());
        return (GC.GetAllocatedBytesForCurrentThread() - before) / 32_768;
    }
}
