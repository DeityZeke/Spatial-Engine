using System.Numerics;

namespace SpatialLab.Flow;

internal sealed class ActiveFlowWork
{
    public long InfluenceTicks, DiscoveryTicks, EvolutionTicks, StagingTicks, PreparationTicks, HierarchyTicks, ValidationTicks,
        DirectoryTicks, MutationTicks, CompositionTicks, VisibilityTicks, AdvanceBytes, PreparationBytes, MutationBytes, DirectoryBytes;
    public long Examined, Evolved, Retired, ChangedCells, InfluenceCells, AffectedOwners, SubmittedEdits,
        Mutations, ValidationPasses, ValidationOperations, CompositionNodes, CopiedEntries, Publications;
    public bool CaptureAllocations;
    public long ContributorBytes, WriterAuthorityBytes, HierarchyBytes, ValidationBytes, CompositionBytes, VisibilityBytes;
}

internal static class ActiveFlowValidation
{
    public static void Check(LocalFlowField authored, LocalFlowField dynamic, CellAddress owner, ActiveFlowWork? work)
    {
        if (dynamic.OwnerRoot(owner) is not { } root) return;
        Visit(new(authored.OwnerRoot(owner)), new(root), authored.Prevailing.SampleAtCenter(owner), default, work);
    }

    // Each joint path has constant inherited values until one side has another operation.
    private static void Visit(Route authored, Route dynamic, Vector3 basis, Vector3 contribution, ActiveFlowWork? work)
    {
        if (dynamic.Node is null && contribution == Vector3.Zero) return;
        if (work is not null) work.CompositionNodes++;
        if (authored.Node is LocalFlowValue a) basis = a.Compose(basis);
        if (dynamic.Node is LocalFlowValue d) contribution = d.Compose(contribution);
        ActiveLocalFlow.RequireFinite(ActiveFlowObservation.Combine(basis, contribution));
        for (uint children = authored.Mask | dynamic.Mask; children != 0; children &= children - 1)
        {
            int octant = BitOperations.TrailingZeroCount(children);
            Visit(authored.Child(octant), dynamic.Child(octant), basis, contribution, work);
        }
    }

    private readonly record struct Route(LocalFlowNode? Node, int PrefixOffset = 0)
    {
        public uint Mask => Node is LocalFlowPath path ? 1u << path.Prefix.OctantAt(PrefixOffset) : Node?.Mask ?? 0;

        public Route Child(int octant)
        {
            if (Node is not LocalFlowPath path) return new(Node?.Child(octant));
            if (octant != path.Prefix.OctantAt(PrefixOffset)) return default;
            int next = PrefixOffset + 1;
            return next == path.Prefix.Length ? new(path.Endpoint) : new(path, next);
        }
    }
}
