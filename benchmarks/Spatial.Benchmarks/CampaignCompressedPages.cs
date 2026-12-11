using System.Numerics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private void PageBoundaryWorkloads()
    {
        foreach (int depth in new[] { 12, 19, 30 })
        foreach (int branches in new[] { 1, 64 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var anchors = PageFootprint(depth, branches);
            var stable = Occupy(1, 0, 0);
            int pageDepth = (depth & 1) == 0 ? 4 : 3;
            var fork = Occupy(1L << (pageDepth + 2), 0, 0);
            VoxelRay[] rays =
            [
                Ray(-.25, .5, .5, 8), Ray(fork.Position.X - .25, .5, .5, 8),
                Ray(0, 1.5, .5, 8), new(new(-.25, -.25, .5), new(1, 1, 0), 12)
            ];
            foreach (var (label, mutation) in new[] { ("payload", stable), ("seam", fork) })
            foreach (int held in new[] { 2, 8 })
            {
                var fixture = new EditFixture([.. anchors, mutation], [mutation with { Kind = LabEditKind.Clear }], [mutation], rays);
                MeasureEdits(fixture, depth, 16, held, 16, $"{label}-branches{branches}-held{held}", studyDirections: true, lattice: lattice);
            }

            long baseline = GC.GetTotalMemory(true);
            var writer = World(lattice);
            Apply(writer, anchors);
            var view = writer.Publish();
            var memory = Memory(view, baseline);
            Measure($"construct-branches{branches}", depth, 8, _ =>
            {
                var created = World(lattice);
                Apply(created, anchors);
                return (ulong)created.Publish().OccupiedVoxels;
            }, memory: memory);
            Measure($"canceled-branches{branches}", depth, 128, _ =>
            {
                writer.SetCell(stable.Position, true);
                writer.SetCell(stable.Position, false);
                return (ulong)writer.Publish().OccupiedVoxels;
            }, new { Proof = view.GetCell(stable.Position) });
            Check(writer.Published.OccupiedVoxels == anchors.Length, "canceled page payload");
        }
    }

    private void BoundPageScans()
    {
        if (pages is not TreePageMode.TwoLevels and not TreePageMode.UpperCompressedPages)
            throw new ArgumentException("Page-local scans require a compact two-level page.");

        const int depth = 19;
        var lattice = new DomainLattice(depth, depth, depth, depth);
        foreach (int branches in new[] { 1, 8, 32, 64 })
        {
            long baseline = GC.GetTotalMemory(true);
            var world = World(lattice);
            var authored = PageFootprint(depth, branches);
            Apply(world, authored);
            var view = world.Publish();
            var tree = view.Tree!;
            Check(tree.TryGetSibling(default, out var root), "page scan root");
            var slot = UpperPageGroups.Read(root.Group, 0);
            while (slot.Children is Array upper && upper is SiblingNode[] or MixedSiblingNode[])
                slot = UpperPageGroups.Read(upper, 0);
            var page = (TreePage)slot.Children;
            Check(page.Terminals == authored.Length && page.Branches == branches, "bound compact page scan");
            var memory = Memory(view, baseline);
            Measure("page-branch-masks", branches, 16_384, _ =>
            {
                int total = 0;
                foreach (ulong presence in page.BranchPresence)
                    total += BitOperations.PopCount(presence);
                return (ulong)total;
            }, memory: memory);
            Measure("page-terminal-words", branches, 8192, _ =>
            {
                ulong total = 0;
                for (int index = 0; index < page.Terminals; index++)
                    total += (uint)page.Terminal(index).Block.Count;
                return total;
            }, new { page.Terminals, page.Branches });
        }
    }

    private static LabEdit[] PageFootprint(int depth, int branches)
    {
        int leafShift = (depth & 1) == 0 ? 2 : 1;
        return [.. Enumerable.Range(0, branches).SelectMany(rank =>
        {
            var leaf = TreeCoordinates.ChildMin(default, rank, leafShift);
            int terminals = (rank & 1) == 0 ? 1 : 8;
            return Enumerable.Range(0, terminals).Select(index =>
            {
                var cell = BrickCoordinates.MinCell(TreeCoordinates.ChildMin(leaf, index, 0));
                return Occupy(cell.X, cell.Y, cell.Z);
            });
        })];
    }
}
