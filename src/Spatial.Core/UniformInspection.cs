namespace SpatialLab;

internal enum UniformRegionRole { Authority, Branch, Terminal, Override, Inherited }
internal readonly record struct UniformRegion(GridBounds Bounds, int Depth, CoverageKind Kind, UniformRegionRole Role);

internal sealed partial class UniformSnapshot
{
    public InspectionResult Inspect(GridBounds visible, int displayDepth, bool inherited, Span<UniformRegion> regions)
    {
        ValidateLimits(displayDepth, 0);
        int count = 0;
        foreach (var (key, node) in RootEntries())
        {
            int shift = Lattice.MaxDepth;
            if (!Describe(node, TreeCoordinates.RootMin(key, shift), shift, 0, UniformRegionRole.Authority,
                visible, displayDepth, inherited, regions, ref count))
                return new InspectionResult(count, true);
        }
        return new InspectionResult(count, false);
    }

    private static bool Describe(Coverage node, GridPoint min, int shift, int depth, UniformRegionRole role,
        GridBounds visible, int displayDepth, bool inherited, Span<UniformRegion> regions, ref int count)
    {
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        if (!BrickCoordinates.Overlaps(visible, bounds))
            return true;
        if (count == regions.Length)
            return false;

        if (node.IsBranch)
        {
            var branch = new UniformBranchView(node);
            regions[count++] = new UniformRegion(bounds, depth, node.Kind, UniformRegionRole.Branch);
            if (depth >= displayDepth)
                return true;
            for (int key = 0; key < 8; key++)
                if (branch.IsExplicit(key) || inherited)
                {
                    var child = branch.Child(key);
                    var childRole = !branch.IsExplicit(key) ? UniformRegionRole.Inherited
                        : child.Kind == branch.Basis ? UniformRegionRole.Authority : UniformRegionRole.Override;
                    if (!Describe(child, TreeCoordinates.ChildMin(min, key, shift - 1), shift - 1, depth + 1,
                        childRole, visible, displayDepth, inherited, regions, ref count))
                        return false;
                }
            return true;
        }

        if (node.IsTerminal)
            role = UniformRegionRole.Terminal;
        regions[count++] = new UniformRegion(bounds, depth, node.Kind, role);
        if (!inherited || role != UniformRegionRole.Authority || depth >= displayDepth || shift == 0)
            return true;

        // Show one representative subdivision. An implicit region needs neither recursion nor allocated descendants.
        for (int key = 0; key < 8; key++)
        {
            var child = TreeCoordinates.Box(TreeCoordinates.ChildMin(min, key, shift - 1), 1L << (shift - 1));
            if (!BrickCoordinates.Overlaps(visible, child))
                continue;
            if (count == regions.Length)
                return false;
            regions[count++] = new UniformRegion(child, depth + 1, node.Kind, UniformRegionRole.Inherited);
        }
        return true;
    }
}
