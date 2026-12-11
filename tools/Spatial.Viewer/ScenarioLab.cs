using System.Globalization;
using Godot;
using SpatialLab;

internal enum ScenarioRayKind { Region, Empty, Gap, Return, Terminal, IndexNode, IndexRejected, IndexCandidate, RootSkip }
internal readonly record struct ScenarioRayStep(
    ScenarioRayKind Kind, string Label, GridBounds Bounds, RayInterval Interval, int Depth, int EvidenceDepth,
    int FineStart, int FineCount);

internal sealed class ScenarioLab
{
    private static readonly Color Text = new("#F0F4FC"), Muted = new("#ACB9D1"), Accent = new("#74DFCC");
    private readonly OptionButton _kind = new(), _backend = new(), _query = new(), _traversal = new();
    private readonly CheckBox _capped = new() { Text = "Cap query" };
    private readonly CheckBox _hierarchy = new() { Text = "Hierarchy", ButtonPressed = true };
    private readonly CheckBox _pathPrefixes = new() { Text = "Path prefixes" };
    private readonly CheckBox _rootIndex = new() { Text = "Root index" };
    private readonly CheckBox _rootCoverage = new() { Text = "Coverage" };
    private readonly CheckBox _virtual = new() { Text = "Virtual" };
    private readonly CheckBox _implicit = new() { Text = "Implicit" };
    private readonly CheckBox _traceVisible = new() { Text = "Trace", ButtonPressed = true };
    private readonly Button _stage = new(), _publish = new() { Text = "Publish" };
    private readonly Button _nativeExcavation = new() { Text = "Native excavation" };
    private readonly VoxelSceneView _view;
    private readonly Label _config, _status, _storage, _answer, _region, _selection, _event, _work, _legend;
    private readonly SpinBox _width, _height, _finest, _density, _spacing, _resident, _detail, _seed;
    private readonly SpinBox _display, _footprint, _cap, _budget, _maxT;
    private readonly SpinBox[] _origin, _direction;
    private readonly HSlider _replay = new() { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly HSlider _selected = new() { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly SpatialRegion[] _solid = new SpatialRegion[2048], _overlay = new SpatialRegion[2048];
    private readonly GridBounds[] _coverage = new GridBounds[2048];
    private readonly BrickStep[] _bricks = new BrickStep[512];
    private readonly VoxelVisit[] _fine = new VoxelVisit[1024];
    private readonly TreeRayTrace _tree = new(512, 1024);
    private readonly ScenarioRayStep[] _steps = new ScenarioRayStep[512];
    private LabSession _session = null!;
    private ComparedSnapshot _snapshot;
    private TreeSnapshot? _heldSubtree;
    private VoxelRay _ray;
    private BrickRayResult _proof;
    private int _stepCount, _solidCount, _overlayCount;
    private int _normalDepth = 12;
    private bool _fixedDepthPreset;
    private bool _loading, _traceCut, _geometryCut, _overlayCut;

    private const int FirstComposed = 11;
    private sealed record Profile(string Label, TreePageMode Pages, RootDirectoryMode Directory, bool Compress,
        RootAccelerationMode Routing, bool DirectColumnRoots = false, CompressionAwareness Awareness = CompressionAwareness.Disabled);

    private static readonly Profile[] Composed =
    [
        new("64-tree · Packed SoA points", TreePageMode.ParentPackedPoints, RootDirectoryMode.Flat, false, RootAccelerationMode.None),
        new("64-tree · SoA points + Hash256", TreePageMode.ParentPackedPoints, RootDirectoryMode.Hash256, false, RootAccelerationMode.None),
        new("64-tree · Paths + midpoint", TreePageMode.None, RootDirectoryMode.Flat, true, RootAccelerationMode.SpatialMidpoint),
        new("64-tree · Paths + midpoint + Hash256", TreePageMode.None, RootDirectoryMode.Hash256, true, RootAccelerationMode.SpatialMidpoint),
        new("64-tree · Sparse fields + Hash256", TreePageMode.ParentHybridFields, RootDirectoryMode.Hash256, false, RootAccelerationMode.None),
        new("64-tree · Sparse singleton + Hash256", TreePageMode.ParentHybridSingle, RootDirectoryMode.Hash256, false, RootAccelerationMode.None),
        new("64-tree · Compressed SoA", TreePageMode.ParentCompressed, RootDirectoryMode.Flat, false, RootAccelerationMode.None),
        new("64-tree · Compressed SoA + singleton", TreePageMode.ParentCompressedSingle, RootDirectoryMode.Flat, false, RootAccelerationMode.None),
        new("64-tree · Compressed SoA + Hash256 + midpoint", TreePageMode.ParentCompressedSingle, RootDirectoryMode.Hash256, false, RootAccelerationMode.SpatialMidpoint),
        new("64-tree · Upper-compressed pages", TreePageMode.UpperCompressedPages, RootDirectoryMode.Flat, false, RootAccelerationMode.None),
        new("64-tree · Upper pages + Hash256 + midpoint", TreePageMode.UpperCompressedPages, RootDirectoryMode.Hash256, false, RootAccelerationMode.SpatialMidpoint),
        new("64-tree · Compressed SoA, direct root points", TreePageMode.ParentCompressedSingle, RootDirectoryMode.Flat, false, RootAccelerationMode.None, true),
        new("64-tree · Upper pages, subtree handoff", TreePageMode.UpperCompressedPages, RootDirectoryMode.Flat, false, RootAccelerationMode.None,
            Awareness: CompressionAwareness.Handoff),
        new("64-tree · Compressed SoA, subtree points", TreePageMode.ParentCompressedSingle, RootDirectoryMode.Flat, false, RootAccelerationMode.None,
            true, CompressionAwareness.Handoff)
    ];
    private static readonly RayOptions[] Traversals =
    [
        RayOptions.Scalar, RayOptions.PreparedSigns, RayOptions.MovingMorton, RayOptions.AxisRows,
        RayOptions.OctantCull, RayOptions.ChildTables,
        RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables,
        RayOptions.FullClosest, RayOptions.HierarchyAxis
    ];

    public ScenarioLab(VBoxContainer page, Action openNativeExcavation)
    {
        var settings = Row(page);
        AddChoice(settings, "Scenario", _kind, "Building", "Sparse regions", "Excavation", "Fragmented", "Root spacing", "Page seam", "Column roots", "Subtree readers", "Full-region closest hit");
        _width = Number(settings, "Width", 16, 48, 32, 8);
        _height = Number(settings, "Height", 4, 12, 8, 4);
        _finest = Number(settings, "Finest L", 8, 16, 12);
        _seed = Number(settings, "Seed", 0, uint.MaxValue, 0x5A152026, controlWidth: 126);
        ButtonIn(settings, "Generate", Regenerate);
        _nativeExcavation.Pressed += openNativeExcavation;
        settings.AddChild(_nativeExcavation);

        var distribution = Row(page);
        _density = Number(distribution, "Density %", 0, 100, 50);
        _spacing = Number(distribution, "Gap (bricks)", 1, 64, 16);
        _resident = Number(distribution, "Remote bricks", 0, 8, 0);
        _detail = Number(distribution, "Anchor voxels", 1, 8, 1);
        _config = LabelIn(distribution, "", 14, Muted);

        var columns = Row(page);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var render = LatticeViewer.MakePanel(columns, 3);
        render.AddThemeConstantOverride("separation", 7);
        var viewTools = Row(render);
        viewTools.AddChild(_hierarchy);
        viewTools.AddChild(_virtual);
        viewTools.AddChild(_pathPrefixes);
        viewTools.AddChild(_rootIndex);
        viewTools.AddChild(_rootCoverage);
        viewTools.AddChild(_implicit);
        viewTools.AddChild(_traceVisible);
        _display = Number(viewTools, "Display L", 0, 16, 11);
        _view = new VoxelSceneView { DirectoryMode = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        ButtonIn(viewTools, "Orbit 90°", _view.RotateCamera);
        render.AddChild(_view);
        _legend = LabelIn(render, "Steel allocated  ·  mint uniform  ·  violet virtual  ·  red unavailable  ·  gold voxel visits", 13, Muted);

        var inspector = LatticeViewer.MakePanel(columns, 1.45f);
        inspector.AddThemeConstantOverride("separation", 6);
        AddChoice(inspector, "Backend", _backend, "Brick grid", "Compact octree", "64-tree",
            "Octree · Incremental", "64-tree · Incremental",
            "64-tree · One-level pages", "64-tree · Two-level pages", "64-tree · Pages with brick entries", "64-tree · Partitioned pages",
            "64-tree · Compressed paths", "64-tree · Root index");
        foreach (var preset in Composed)
            _backend.AddItem(preset.Label);
        _backend.TooltipText = "Presets cover compressed siblings, compressed SoA, and ordinary compact pages.";
        AddChoice(inspector, "Traversal", _traversal, "Scalar", "Prepared signs", "Moving Morton", "Axis rows",
            "Octant rejection", "Child tables", "Combined", "Analytical full", "Hierarchy axis");
        _status = LabelIn(inspector, "", 14, Accent);
        _storage = LabelIn(inspector, "", 13, Muted);
        _storage.TooltipText = "Calculated backing slots for this published snapshot, including reserved directory capacity.";
        var edits = Row(inspector);
        _stage.Pressed += Stage;
        _publish.Pressed += Publish;
        edits.AddChild(_stage);
        edits.AddChild(_publish);
        _answer = LabelIn(inspector, "", 15, Text);
        _work = LabelIn(inspector, "", 14, Muted);
        _region = LabelIn(inspector, "", 14, Muted);
        LabelIn(inspector, "Selected region", 17, Text);
        _selection = LabelIn(inspector, "", 14, Accent);

        var footer = LatticeViewer.MakePanel(Row(page), 1);
        footer.AddThemeConstantOverride("separation", 6);
        var inputs = Row(footer);
        _origin = ReadVector(inputs, "Origin");
        _direction = ReadVector(inputs, "Direction");
        _maxT = Number(inputs, "Max t", 0, 512, 48, 0.25);
        AddChoice(inputs, "Ray", _query, "Closest", "Any hit");
        var limits = Row(footer);
        limits.AddChild(_capped);
        _cap = Number(limits, "Inspection L", 0, 16, 12);
        _budget = Number(limits, "Work limit", 0, 4096, 128);
        _budget.TooltipText = "Ray work uses the units at right. Region work counts examined directory entries or tree regions.";
        _footprint = Number(limits, "Footprint L", 0, 16, 11);
        LabelIn(limits, "Grid probes · Tree root tests + child tests", 13, Muted);
        AddSlider(footer, "Ray replay", _replay);
        AddSlider(footer, "Region index", _selected);
        _event = LabelIn(footer, "", 14, Text);

        _kind.ItemSelected += _ => Regenerate();
        _backend.ItemSelected += index => SelectRepresentation((int)index);
        _traversal.ItemSelected += _ => RunQuery();
        _query.ItemSelected += _ => RunQuery();
        _capped.Toggled += _ => RunQuery();
        _hierarchy.Toggled += _ => Draw();
        _virtual.Toggled += _ => Inspect();
        _pathPrefixes.Toggled += _ => Inspect();
        _rootIndex.Toggled += _ => RunQuery();
        _rootCoverage.Toggled += _ => Draw();
        _implicit.Toggled += _ => Inspect();
        _traceVisible.Toggled += _ => Draw();
        _display.ValueChanged += _ => Inspect();
        _footprint.ValueChanged += _ => ShowFootprint();
        _cap.ValueChanged += _ => RunQuery();
        _budget.ValueChanged += _ => RunQuery();
        _maxT.ValueChanged += _ => RunQuery();
        _replay.ValueChanged += _ => Draw();
        _selected.ValueChanged += _ => Draw();
        foreach (var control in _origin.Concat(_direction))
            control.ValueChanged += _ => RunQuery();
        Regenerate();
    }

    public void SelectScene(LabScene scene)
    {
        _kind.Select((int)scene);
        Regenerate();
    }

    public void SelectBackend(ComparedBackend backend) => SelectRepresentation((int)backend);

    private void SelectRepresentation(int index)
    {
        double progress = _replay.MaxValue == 0 ? 1 : _replay.Value / _replay.MaxValue;
        _backend.Select(index);
        Refresh(progress);
    }

    public void PublishFirstEdit()
    {
        Stage();
        Publish();
    }

    public void SetDisplayDepth(int depth) => _display.Value = depth;

    public void ShowVirtualRegions() => _virtual.ButtonPressed = true;

    public void ShowCompressedPaths(bool columns = false)
    {
        if (columns)
            SelectScene(LabScene.Sparse);
        SelectRepresentation(columns ? FirstComposed + 7 : 9);
        SelectFirstPrefix();
    }

    public void ShowUpperPages()
    {
        _kind.Select(5);
        Regenerate();
        SelectRepresentation(FirstComposed + 9);
        SelectFirstPrefix();
    }

    public void ShowDirectColumns()
    {
        _kind.Select(6);
        Regenerate();
        SelectRepresentation(FirstComposed + 11);
        SelectFirstPrefix();
    }

    public void ShowSubtreeReaders(bool columns = false)
    {
        _kind.Select(7);
        Regenerate();
        SelectRepresentation(FirstComposed + (columns ? 13 : 12));
        SelectFirstPrefix();
        SetDisplayDepth(4);
    }

    private void SelectFirstPrefix()
    {
        _pathPrefixes.ButtonPressed = true;
        for (int i = 0; i < _overlayCount; i++)
            if (_overlay[i].Kind == SpatialRegionKind.CompressedPath)
            {
                _selected.Value = i + 1;
                break;
            }
    }

    public void ShowRootAcceleration()
    {
        _kind.Select(4);
        Regenerate();
        SelectRepresentation(10);
        _rootIndex.ButtonPressed = true;
    }

    public void ShowComposition(bool sparse)
    {
        if (sparse)
            SelectScene(LabScene.Sparse);
        else
            ShowRootAcceleration();
        _traversal.Select(6);
        SelectRepresentation(FirstComposed + (sparse ? 5 : 3));
        _pathPrefixes.ButtonPressed = !sparse;
    }

    public void ShowAnalyticalFull(bool analytical = true)
    {
        _kind.Select(8);
        _traversal.Select(analytical ? 7 : 0);
        Regenerate();
        SelectRepresentation(6);
    }

    public bool Verify()
    {
        SelectScene(LabScene.Sparse);
        var initial = _proof;
        string initialStorage = _storage.Text;
        long revision = _snapshot.Revision;
        var ray = _ray;
        _display.Value = 3;
        _implicit.ButtonPressed = true;
        bool displayStable = _proof == initial && _snapshot.Revision == revision;
        _stage.EmitSignal(BaseButton.SignalName.Pressed);
        bool staged = _proof == initial && _snapshot.Revision == revision && _storage.Text == initialStorage;
        _publish.EmitSignal(BaseButton.SignalName.Pressed);
        bool published = _proof.Proof == RayProof.Unresolved && _proof.Candidate.HasValue && _snapshot.Revision == revision + 1;
        for (int i = 0; i < _backend.ItemCount; i++)
        {
            SelectRepresentation(i);
            published &= _proof.Proof == RayProof.Unresolved && _proof.Stop == QueryStop.Nonresident
                && _ray == ray && _snapshot.Revision == revision + 1 && _stepCount > 0
                && _answer.Text.Contains("Reference agrees", StringComparison.Ordinal)
                && _storage.Text.StartsWith("Reserved slots ", StringComparison.Ordinal);
        }
        SelectRepresentation(9);
        _pathPrefixes.ButtonPressed = true;
        published &= _snapshot.Tree?.Memory.CompressedPaths > 0
            && _tree.Paths > 0 && _tree.LogicalPathSteps > _tree.Paths
            && _overlay.AsSpan(0, _overlayCount).ToArray().Any(region => region.Kind == SpatialRegionKind.PathPrefix);
        SelectRepresentation(8);
        published &= _storage.Text.Contains("Directory ", StringComparison.Ordinal)
            && _snapshot.Tree?.Publication.Directory.PartitionsChanged > 0;
        SelectRepresentation(9);
        _capped.ButtonPressed = true;
        _budget.Value = 0;
        bool bounded = _proof.Stop == QueryStop.WorkBudget && _answer.Text.Contains("Capped", StringComparison.Ordinal);
        _capped.ButtonPressed = false;
        ShowRootAcceleration();
        var original = _snapshot.Tree!.Accelerator;
        bool indexed = original?.Roots == 5 && _tree.UsedRootIndex && _tree.SkippedRoots > 0 && _tree.IndexCandidates == 2
            && _tree.IndexVisits > _tree.IndexCandidates && _proof.Stop == QueryStop.Nonresident && _proof.Candidate.HasValue;
        _rootIndex.ButtonPressed = false;
        indexed &= _tree.UsedRootIndex && !_steps.AsSpan(0, _stepCount).ToArray().Any(step => step.Kind == ScenarioRayKind.IndexCandidate);
        _rootIndex.ButtonPressed = true;
        PublishFirstEdit();
        indexed &= _snapshot.Tree!.Accelerator?.Roots == 4 && original?.Roots == 5 && _proof.Proof == RayProof.Hit;
        PublishFirstEdit();
        indexed &= _snapshot.Tree!.Accelerator?.Roots == 5 && _proof.Stop == QueryStop.Nonresident;
        ShowComposition(sparse: false);
        var composed = _snapshot.Tree!;
        bool composedParity = composed.Compress && composed.DirectoryMode == RootDirectoryMode.Hash256
            && composed.Accelerator?.Roots == 5 && _tree.UsedRootIndex && _proof.Stop == QueryStop.Nonresident
            && _tree.Paths > 0 && _work.Text.Contains("Logical", StringComparison.Ordinal);
        PublishFirstEdit();
        composedParity &= composed.Accelerator?.Roots == 5 && _snapshot.Tree!.Accelerator?.Roots == 4 && _proof.Proof == RayProof.Hit;
        ShowComposition(sparse: true);
        composedParity &= _snapshot.Tree!.Pages == TreePageMode.ParentHybridSingle && _proof.Proof == RayProof.Hit;
        PublishFirstEdit();
        composedParity &= _proof.Stop == QueryStop.Nonresident && _proof.Candidate.HasValue;
        ShowCompressedPaths(columns: true);
        composedParity &= _snapshot.Tree!.Pages == TreePageMode.ParentCompressedSingle && _proof.Proof == RayProof.Hit
            && _tree.Paths > 0 && _pathPrefixes.Visible;
        ShowDirectColumns();
        composedParity &= _snapshot.Tree!.DirectColumnRoots && _proof.Candidate?.Cell.X == -128
            && _storage.Text.Contains("Direct point roots 1 · prefix-aware point roots 1", StringComparison.Ordinal);
        PublishFirstEdit();
        composedParity &= _proof.Candidate?.Cell.X == -80;
        ShowUpperPages();
        composedParity &= _snapshot.Tree!.Pages == TreePageMode.UpperCompressedPages && _proof.Proof == RayProof.Hit
            && _tree.Paths == 2 && _tree.PathEndpoints == 2 && _selection.Text.Contains("Page entry 0");
        PublishFirstEdit();
        composedParity &= _proof.Stop == QueryStop.Nonresident && _proof.Candidate.HasValue;
        ShowSubtreeReaders();
        bool subtreeParity = _tree.AwarePageVisits > 0 && _tree.OrdinaryPageVisits > 0 && _tree.SubtreeHandoffs > 0
            && _steps.AsSpan(0, _stepCount).ToArray().Any(step => step.Label == "Ordinary page handoff");
        var mixedProof = _proof;
        PublishFirstEdit();
        subtreeParity &= _proof == mixedProof && _snapshot.Tree!.Memory.CompressedPaths == 0 && _tree.AwarePageVisits == 0
            && _heldSubtree?.GetCell(SubtreeFixture.Exception(0)) == PointOccupancy.Occupied;
        PublishFirstEdit();
        subtreeParity &= _snapshot.Tree!.Memory.CompressedPaths == 1 && _tree.AwarePageVisits > 0;
        ShowSubtreeReaders(columns: true);
        subtreeParity &= _snapshot.Tree!.Awareness == CompressionAwareness.Handoff && _proof == mixedProof;
        ShowAnalyticalFull(analytical: false);
        var fullProof = _proof;
        int fullWork = _tree.ChildTests, fullLoads = _tree.TerminalLoads;
        ShowAnalyticalFull();
        bool analyticalParity = _proof == fullProof && _tree.ChildTests == fullWork && _tree.TerminalLoads < fullLoads
            && _tree.AnalyticalFullRegions == 1;
        PublishFirstEdit();
        analyticalParity &= _proof.Candidate?.Cell.X == 1;
        return initial.Proof == RayProof.Hit && displayStable && staged && published && bounded && indexed && composedParity && subtreeParity && analyticalParity;
    }

    private void Regenerate()
    {
        _loading = true;
        bool roots = _kind.Selected == 4;
        bool pageSeam = _kind.Selected == 5;
        bool columnRoots = _kind.Selected == 6;
        bool subtree = _kind.Selected == 7;
        bool analytical = _kind.Selected == 8;
        bool fixedDepth = roots || pageSeam || columnRoots || subtree || analytical;
        _heldSubtree = null;
        if (fixedDepth && !_fixedDepthPreset)
            _normalDepth = (int)_finest.Value;
        _finest.MinValue = columnRoots ? 7 : 8;
        if (fixedDepth)
            _finest.SetValueNoSignal(subtree ? SubtreeFixture.Depth : columnRoots ? 7 : roots || analytical ? 8 : 11);
        else if (_fixedDepthPreset)
            _finest.SetValueNoSignal(_normalDepth);
        _fixedDepthPreset = fixedDepth;
        var options = new LabOptions(fixedDepth ? LabScene.Sparse : (LabScene)_kind.Selected, (int)_width.Value, (int)_height.Value, (int)_finest.Value,
            (int)_density.Value, (int)_spacing.Value, (int)_resident.Value, (int)_detail.Value, (uint)_seed.Value);
        bool sparse = options.Scene == LabScene.Sparse;
        _nativeExcavation.Visible = options.Scene == LabScene.Excavation;
        _width.Editable = _height.Editable = !sparse;
        _density.Editable = _seed.Editable = options.Scene == LabScene.Fragmented;
        _spacing.Editable = _resident.Editable = _detail.Editable = sparse && !fixedDepth;
        _finest.Editable = !fixedDepth;
        var scenario = roots ? RootSpacingScene(options) : pageSeam ? PageSeamScene(options)
            : columnRoots ? ColumnRootScene(options) : subtree ? SubtreeScene(options)
            : analytical ? AnalyticalFullScene(options) : LabScenario.Generate(options);
        options = scenario.Options;
        var composed = Composed.Select(preset => new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, incremental: true,
            pages: preset.Pages, directory: preset.Directory, compress: preset.Compress, acceleration: preset.Routing,
            directColumnRoots: preset.DirectColumnRoots, awareness: preset.Awareness)).ToArray();
        _session = new LabSession(scenario, includeIncremental: true, includePages: true, includePartitioned: true,
            includeCompressed: true, includeAcceleration: true, composed: composed);
        SetVector(_origin, scenario.Ray.Origin);
        SetVector(_direction, scenario.Ray.Direction);
        _maxT.MaxValue = Math.Max(512, scenario.Ray.MaxParameter);
        _maxT.SetValueNoSignal(scenario.Ray.MaxParameter);
        foreach (var input in new[] { _display, _footprint, _cap })
            input.MaxValue = options.FinestDepth;
        _display.SetValueNoSignal(options.FinestDepth - 1);
        _footprint.SetValueNoSignal(options.FinestDepth - 1);
        _cap.SetValueNoSignal(options.FinestDepth);
        _config.Text = $"{scenario.Fingerprint()}   ·   Finest {Fmt(scenario.Lattice.GetCellSize(options.FinestDepth).X)} m";
        _loading = false;
        Refresh(1);
    }

    private static LabScenario RootSpacingScene(LabOptions options)
    {
        const int depth = 8, width = 1 << depth, far = 12 * width;
        GridPoint hit = new(far + 1, 0, 0);
        var ray = new VoxelRay(new(-2, .5, .5), new(1, 0, 0), far + 5);
        var candidate = new WorldVoxelHit(hit, new RayInterval(far + 3, far + 4));
        var unresolved = new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, candidate);
        var complete = new BrickRayResult(RayProof.Hit, QueryStop.Complete, candidate);
        var gap = new LabEdit(LabEditKind.NonresidentBrick, default);
        return new LabScenario(options with { FinestDepth = depth }, new DomainLattice(depth, depth, depth, depth),
            new GridBounds(new(-width, 0, 0), new(far + width, width * 2, width)), hit, ray,
            [gap, new(LabEditKind.Occupy, new(0, width + 5, 2)), new(LabEditKind.Occupy, new(4 * width, width + 3, 5)),
                new(LabEditKind.Occupy, new(8 * width, width + 9, 3)), new(LabEditKind.Occupy, hit)], unresolved,
            [new LabFrame("Remove unavailable root", [new(LabEditKind.EmptyBrick, default)], complete),
                new LabFrame("Restore unavailable root", [gap], unresolved)]);
    }

    private static LabScenario PageSeamScene(LabOptions options)
    {
        const int depth = 11;
        var near = new LabEdit(LabEditKind.Occupy, new(-12, 2, 0));
        var brick = BrickCoordinates.OfCell(near.Position);
        var hit = new GridPoint(5, 0, 0);
        var ray = new VoxelRay(new(-18, .5, .5), new(1, 0, 0), 30);
        var candidate = new WorldVoxelHit(hit, new RayInterval(23, 24));
        var complete = new BrickRayResult(RayProof.Hit, QueryStop.Complete, candidate);
        var gap = new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, candidate);
        return new LabScenario(options, new DomainLattice(depth, depth, depth, depth),
            new GridBounds(new(-36, 0, 0), new(36, 12, 12)), hit, ray,
            [near, new(LabEditKind.Occupy, hit)], complete,
            [new LabFrame("Unload near page terminal", [new(LabEditKind.NonresidentBrick, brick)], gap),
                new LabFrame("Restore near page terminal", [new(LabEditKind.EmptyBrick, brick), near], complete)]);
    }

    private static LabScenario ColumnRootScene(LabOptions options)
    {
        const int depth = 7;
        GridPoint near = new(-128, 0, 0), next = new(-80, 0, 0);
        var ray = new VoxelRay(new(-130, .5, .5), new(1, 0, 0), 140);
        var first = new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(near, new(2, 3)));
        var changed = new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(next, new(50, 51)));
        return new LabScenario(options, new DomainLattice(depth, depth, depth, depth),
            new GridBounds(new(-132, 0, 0), new(12, 28, 12)), near, ray,
            [new(LabEditKind.Occupy, near), new(LabEditKind.Occupy, new(-124, 4, 0)),
                new(LabEditKind.Occupy, next), new(LabEditKind.Occupy, new(-76, 16, 4)),
                new(LabEditKind.NonresidentBrick, new(-18, 4, 1)), new(LabEditKind.Occupy, new(5, 0, 0))], first,
            [new("Remove near brick", [new(LabEditKind.EmptyBrick, new(-32, 0, 0))], changed),
                new("Restore near brick", [new(LabEditKind.Occupy, near)], first)]);
    }

    private static LabScenario SubtreeScene(LabOptions options)
    {
        var edits = SubtreeFixture.Edits(PrefixDistribution.Single);
        var exception = edits[^1];
        var ray = new VoxelRay(new(-.5, .5, 1.5), new(1, 0, 0), 640);
        var reference = new LabReference();
        reference.Apply(edits);
        var proof = reference.Query(ray, RayQuery.Closest);
        return new LabScenario(options, SubtreeFixture.Lattice(), new GridBounds(new(-16, 0, 0), new(640, 512, 1088)),
            exception.Position, ray, edits, proof,
            [new("Remove last prefix", [exception with { Kind = LabEditKind.Clear }], proof),
                new("Restore localized prefix", [exception], proof)]);
    }

    private static LabScenario AnalyticalFullScene(LabOptions options)
    {
        int depth = options.FinestDepth;
        var edits = new List<LabEdit>();
        for (int z = 0; z < 16; z++)
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
            edits.Add(new(LabEditKind.Occupy, new(x, y, z)));
        var ray = new VoxelRay(new(-3, .5, .5), new(1, 0, 0), 24);
        var reference = new LabReference();
        reference.Apply(edits.ToArray());
        var first = reference.Query(ray, RayQuery.Closest);
        var clear = new LabEdit(LabEditKind.Clear, default);
        reference.Apply([clear]);
        return new LabScenario(options, new DomainLattice(depth, depth, depth, depth), new(new(-4, -2, -2), new(22, 18, 18)),
            default, ray, edits.ToArray(), first,
            [new("Clear first cell", [clear], reference.Query(ray, RayQuery.Closest)), new("Fill first cell", [new(LabEditKind.Occupy, default)], first)]);
    }

    private void Stage()
    {
        _session.Stage();
        ShowState();
    }

    private void Publish()
    {
        if (_kind.Selected == 7 && _session.HasPending)
            _heldSubtree = _snapshot.Tree;
        _session.Publish();
        Refresh(1);
    }

    private void Refresh(double progress)
    {
        int selection = _backend.Selected;
        bool incremental = selection >= 3;
        _snapshot = selection switch
        {
            >= FirstComposed => _session.ComposedSnapshot(selection - FirstComposed),
            10 => _session.AcceleratedSnapshot(),
            9 => _session.CompressedSnapshot(),
            8 => _session.PartitionedSnapshot(),
            >= 5 => _session.PagedSnapshot((TreePageMode)(selection - 4)),
            _ => _session.Snapshot((ComparedBackend)(incremental ? selection - 2 : selection), incremental)
        };
        _pathPrefixes.Visible = _snapshot.Tree?.HasPaths == true;
        _rootIndex.Visible = selection == 10 || (selection >= FirstComposed
            && Composed[selection - FirstComposed].Routing != RootAccelerationMode.None);
        _rootCoverage.Visible = _rootIndex.Visible;
        _legend.Text = _rootIndex.Visible && _rootIndex.ButtonPressed ? RootIndexLegend : _pathPrefixes.Visible
            ? "Amber paths  ·  brown implicit prefixes  ·  violet virtual  ·  red unavailable"
            : "Steel allocated  ·  mint uniform  ·  violet virtual  ·  red unavailable  ·  gold voxel visits";
        var accounting = new SnapshotAccounting();
        if (_snapshot.Flat is { } flat)
            flat.Account(accounting);
        else
            _snapshot.Tree!.Account(accounting);
        _storage.Text = $"Reserved slots {Fmt(accounting.ReservedBytes / 1024d)} KiB";
        if (incremental && _snapshot.Tree is { } tree)
        {
            var work = tree.Publication.Incremental;
            _storage.Text += $"  ·  Group headers ≈ {Fmt(accounting.GroupHeaderEstimateBytes / 1024d)} KiB";
            if (_rootIndex.Visible)
                _storage.Text += tree.Accelerator is { } index
                    ? $"\nIndex r{index.Revision} · {index.Nodes.Length} nodes · {index.Roots} member roots"
                    : "\nIndex empty";
            if (tree.HasPaths)
                _storage.Text += $"\nPaths {tree.Memory.CompressedPaths} · omitted nodes {tree.Memory.OmittedNodes}"
                    + $"\nLast publish: {work.TerminalsChanged} terminals · {work.PathSplits} head splits · {work.PathMerges} merges";
            else
                _storage.Text += $"\nLast publish: {work.TerminalsChanged} terminals · {work.PathsVisited} paths"
                    + $"\nMasks changed {work.ChangedMasks} · groups reused {tree.Publication.ReusedGroups}";
            if (ParentColumnWriter.Enabled(tree.Pages))
                _storage.Text += $"\nCompact terminals {tree.Memory.CompactTerminals} · column arrays shared {work.PageArraysReused}"
                    + $"\nRecord backing written {Fmt(work.PageBytesWritten / 1024d)} KiB"
                    + (tree.HasPaths ? $" · {accounting.ColumnPrefixBytes} B prefix arrays" : "");
            else if (tree.Pages != TreePageMode.None)
                _storage.Text += $"\nPages {tree.Memory.Pages} · wrote {work.PagesWritten} ({Fmt(work.PageBytesWritten / 1024d)} KiB)"
                    + $"\nCompact terminals {tree.Memory.CompactTerminals} · shared page arrays {work.PageArraysReused}";
            if (tree.DirectColumnRoots)
            {
                int ordinary = tree.SiblingRoots!.Values.Count(root => !root.HasCompressedPaths);
                _storage.Text += $"\nDirect point roots {ordinary} · prefix-aware point roots {tree.Memory.Roots - ordinary}";
            }
            if (tree.Awareness != CompressionAwareness.Disabled)
                _storage.Text += $"\nMixed page groups {accounting.MixedUpperGroups} · prefix-aware column groups {accounting.CompressionColumnGroups}";
            if (_heldSubtree is { } held)
                _storage.Text += $"\nHeld r{held.Revision}: {held.Memory.CompressedPaths} prefixes · localized cell {held.GetCell(SubtreeFixture.Exception(0))}";
            if (tree.DirectoryMode != RootDirectoryMode.Flat)
            {
                var directory = tree.DirectoryOccupancy();
                var cost = tree.Publication.Directory;
                _storage.Text += $"\nDirectory {tree.Memory.Roots} roots · {directory.Nonempty}/{directory.Slots} partitions"
                    + $"\nChanged {cost.PartitionsChanged} · shared {cost.PartitionsShared} · copied {cost.EntriesCopied} entries"
                    + $"\nBounds scan {cost.PartitionRootsScanned} roots · {cost.GlobalPartitionSummariesScanned} partition summaries"
                    + $"\nGlobal bounds {Point(tree.Bounds.Min)} to {Point(tree.Bounds.Max)}";
            }
        }
        var solidResult = Describe(_session.Scenario.Lattice.MaxDepth, false, false, _solid);
        _solidCount = solidResult.Count;
        _geometryCut = solidResult.Truncated;
        Inspect(draw: false);
        ShowState();
        RunQuery(progress);
    }

    private void ShowState()
    {
        _status.Text = $"Revision {_snapshot.Revision}  ·  {_snapshot.ResidentBricks} bricks  ·  {_snapshot.OccupiedVoxels} voxels"
            + (_session.HasPending ? "\nEdit staged" : "");
        _stage.Text = _session.NextName;
        _stage.Disabled = _session.HasPending;
        _publish.Disabled = !_session.HasPending;
    }

    private void Inspect(bool draw = true)
    {
        if (_loading)
            return;
        var report = Describe((int)_display.Value, _virtual.ButtonPressed, _implicit.ButtonPressed, _overlay, pathPrefixes: _pathPrefixes.ButtonPressed);
        _overlayCount = report.Count;
        _overlayCut = report.Truncated;
        SetSlider(_selected, _overlayCount, _overlayCount == 0 ? 0 : 1);
        if (draw)
            Draw();
    }

    private InspectionResult Describe(int depth, bool virtuals, bool implicitRegions, Span<SpatialRegion> buffer, bool pathPrefixes = false)
    {
        var visible = _session.Scenario.Visible;
        return _snapshot.Flat is { } flat ? flat.Inspect(visible, depth, virtuals, buffer)
            : _snapshot.Tree!.Inspect(visible, depth, virtuals, implicitRegions, buffer, pathPrefixes);
    }

    private void RunQuery(double replayProgress = 1)
    {
        if (_loading)
            return;
        _ray = new VoxelRay(Read(_origin), Read(_direction), _maxT.Value);
        int? cap = _capped.ButtonPressed ? (int)_cap.Value : null;
        int work = cap.HasValue ? (int)_budget.Value : int.MaxValue;
        _cap.Editable = _budget.Editable = cap.HasValue;
        _stepCount = 0;
        _traceCut = false;
        _work.Text = "";
        if (_rootIndex.Visible)
        {
            _legend.Text = _rootIndex.ButtonPressed ? RootIndexLegend : "Steel allocated · red unavailable · gold voxel visits";
            _rootCoverage.Disabled = !_rootIndex.ButtonPressed;
        }
        if (_ray.Direction == default)
        {
            _proof = default;
            _answer.Text = "Direction must be nonzero.";
        }
        else
        {
            var query = _query.Selected == 0 ? RayQuery.Closest : RayQuery.Any;
            if (_snapshot.Flat is { } flat)
                RecordFlat(flat, query, cap, work);
            else
                RecordTree(_snapshot.Tree!, query, cap, work);

            var expected = _session.Reference.Query(_ray, query);
            bool valid = _proof.Proof != RayProof.Unresolved ? _proof == expected :
                _proof.Candidate is null || _proof.Candidate == expected.Candidate;
            string verification = !valid ? "Reference mismatch" : _proof == expected ? "Reference agrees" : $"Uncapped reference: {expected.Proof}";
            string mode = cap.HasValue ? "Capped" : "Exact";
            string candidate = _proof.Candidate is { } hit ? $"\nVerified {Point(hit.Cell)} at t={Fmt(hit.Interval.Enter)}" : "";
            _answer.Text = $"{mode} · {_proof.Proof} · {_proof.Stop}{candidate}\n{verification}";
        }

        SetSlider(_replay, _stepCount, (int)Math.Round(_stepCount * replayProgress));
        ShowFootprint();
        Draw();
    }

    private const string RootIndexLegend = "Teal index · blue nominal roots · gray rejected · amber candidates · blue ray skips";

    private void RecordFlat(BrickGridSnapshot flat, RayQuery query, int? cap, int work)
    {
        var trace = new BrickRayTrace(_bricks, _fine);
        _proof = BrickRayTraversal.Query(flat, _ray, query, ref trace, cap, work, Traversals[_traversal.Selected]);
        _stepCount = trace.BrickCount;
        _traceCut = trace.Truncated;
        var counts = trace.Counters;
        _work.Text = $"Probes {counts.DirectoryProbes} · Empty bricks {counts.EmptyBricks} · Fine visits {counts.LocalSteps}";
        for (int i = 0; i < _stepCount; i++)
        {
            var step = _bricks[i];
            var kind = step.Stop != QueryStop.Complete ? ScenarioRayKind.Gap : step.Kind == BrickKind.Empty
                ? ScenarioRayKind.Empty : ScenarioRayKind.Terminal;
            int depth = flat.Lattice.MaxDepth - 2;
            _steps[i] = new ScenarioRayStep(kind, step.Stop == QueryStop.Complete ? step.Kind.ToString() : step.Stop.ToString(),
                BrickCoordinates.BoundsOf(step.Brick), step.Interval, depth,
                step.FineCount > 0 ? flat.Lattice.MaxDepth : depth, step.FineStart, step.FineCount);
        }
    }

    private void RecordTree(TreeSnapshot tree, RayQuery query, int? cap, int work)
    {
        _proof = TreeRayTraversal.Query(tree, _ray, query, cap, work, _tree, Traversals[_traversal.Selected]);
        _traceCut = _tree.Truncated;
        _work.Text = $"Logical roots {_tree.RootTests} · Child tests {_tree.ChildTests}\n"
            + $"Root probes {_tree.RootProbes} · Nodes {_tree.NodeVisits} · Terminals {_tree.TerminalLoads}\n"
            + (tree.HasPaths
                ? $"Paths {_tree.Paths} · prefix tests {_tree.LogicalPathSteps} · clips {_tree.ClipTests} · fine {_tree.LocalSteps}"
                : $"Down/up {_tree.Descents}/{_tree.Ascents} · Fine visits {_tree.LocalSteps} · Empty t={Fmt(_tree.EmptyParameter)}");
        if (tree.Pages == TreePageMode.UpperCompressedPages)
            _work.Text += $"\nPrefix-aware/ordinary visits {_tree.AwarePageVisits}/{_tree.OrdinaryPageVisits} · early handoffs {_tree.SubtreeHandoffs}";
        bool showIndex = _rootIndex.Visible && _rootIndex.ButtonPressed;
        if (_rootIndex.Visible)
            _work.Text = $"Logical roots {_tree.RootTests} · Child tests {_tree.ChildTests}\n"
                + (_tree.UsedRootIndex ? $"Index visits {_tree.IndexVisits} · Candidates {_tree.IndexCandidates} · Skipped {_tree.SkippedRoots}\n"
                    : "Root DDA · local or multi-axis query\n")
                + $"Root probes {_tree.RootProbes} · Nodes {_tree.NodeVisits} · Fine {_tree.LocalSteps}"
                + (tree.HasPaths ? $"\nPaths {_tree.Paths} · Prefix tests {_tree.LogicalPathSteps}" : "");
        if (_kind.Selected == 8 || _tree.AnalyticalFullRegions != 0 || _tree.HierarchyAxisStarts != 0)
            _work.Text += $"\nAnalytical full hits {_tree.AnalyticalFullRegions} · specialized axis starts {_tree.HierarchyAxisStarts}";
        for (int i = 0; i < _tree.Count; i++)
        {
            var step = _tree.Steps[i];
            var kind = step.Kind switch
            {
                TreeStepKind.Empty or TreeStepKind.EmptySpan => ScenarioRayKind.Empty,
                TreeStepKind.Limited or TreeStepKind.Nonresident => ScenarioRayKind.Gap,
                TreeStepKind.Ascend => ScenarioRayKind.Return,
                TreeStepKind.Terminal or TreeStepKind.AnalyticalFull => ScenarioRayKind.Terminal,
                TreeStepKind.RootIndexNode => ScenarioRayKind.IndexNode,
                TreeStepKind.RootIndexRejected => ScenarioRayKind.IndexRejected,
                TreeStepKind.RootIndexCandidate => ScenarioRayKind.IndexCandidate,
                TreeStepKind.RootSkip => ScenarioRayKind.RootSkip,
                _ => ScenarioRayKind.Region
            };
            if (!showIndex && kind is ScenarioRayKind.IndexNode or ScenarioRayKind.IndexRejected or ScenarioRayKind.IndexCandidate or ScenarioRayKind.RootSkip)
                continue;
            string label = step.Kind switch
            {
                TreeStepKind.ReaderHandoff => "Ordinary page handoff",
                TreeStepKind.AnalyticalFull => "Fine hit from full authority",
                TreeStepKind.Path => $"Path to L{step.EndpointDepth}",
                TreeStepKind.RootIndexNode => "Intersected index node",
                TreeStepKind.RootIndexRejected => "Rejected index node",
                TreeStepKind.RootIndexCandidate => "Nominal root candidate",
                TreeStepKind.RootSkip => "Skipped empty roots",
                TreeStepKind.Root => "Root directory probe",
                _ => step.Kind.ToString()
            };
            _steps[_stepCount++] = new ScenarioRayStep(kind, label, step.Bounds, step.Interval,
                step.Kind == TreeStepKind.Terminal ? tree.BrickDepth : step.Depth,
                step.Kind == TreeStepKind.Node ? step.Depth + Math.Min(tree.MaxStep, tree.BrickDepth - step.Depth) : step.Depth,
                step.FineStart, step.FineCount);
        }
    }

    private void ShowFootprint()
    {
        if (_loading)
            return;
        var scenario = _session.Scenario;
        int depth = (int)_footprint.Value;
        var address = scenario.Lattice.ResolveFinest(scenario.Sample, depth);
        var result = _snapshot.Classify(address, _capped.ButtonPressed ? (int)_cap.Value : null,
            _capped.ButtonPressed ? (int)_budget.Value : int.MaxValue);
        var expected = _session.Reference.Classify(scenario.Lattice.GetFinestBounds(address));
        _region.Text = $"Footprint L{depth} · {Fmt(scenario.Lattice.GetCellSize(depth).X)} m · {result.Occupancy}" +
            (result.Occupancy == RegionOccupancy.Unresolved ? $" ({result.Stop}) · Reference {expected}" :
            result.Occupancy != expected ? " · Reference mismatch" : "");
    }

    private void Draw()
    {
        if (_loading)
            return;
        int selected = (int)_selected.Value - 1;
        if (selected >= 0)
        {
            var item = _overlay[selected];
            string physical = item.PhysicalDepth < 0 ? "unallocated" : $"physical {item.PhysicalDepth}";
            long width = item.Bounds.Max.X - item.Bounds.Min.X;
            _selection.Text = $"{item.Kind} · {physical}\n{Point(item.Bounds.Min)} · extent {width} cells / L{item.LogicalDepth}" +
                $"\nEvidence L{item.EvidenceDepth} · mask 0x{item.Presence:X}";
            if (item.Kind == SpatialRegionKind.CompressedPath)
            {
                var path = item.Path;
                bool page = _snapshot.Tree!.Pages == TreePageMode.UpperCompressedPages;
                string backing = item.LogicalDepth == 0 || _snapshot.Tree.Compress || page ? "24 B inline slot" : "16 B prefix + column rank";
                _selection.Text = $"Allocated path · L{item.LogicalDepth} to L{item.EvidenceDepth}\n"
                    + $"Prefix ({path.X}, {path.Y}, {path.Z}) · {3 * path.Length} bits · {backing}\n"
                    + (page ? $"Page entry 0 · omitted {path.Steps(_snapshot.Tree.MaxStep) - 1} upper descriptors"
                        : $"Omitted {path.Steps(_snapshot.Tree.MaxStep) - 1} physical descriptors");
            }
            if (item.Kind is SpatialRegionKind.Branch or SpatialRegionKind.Virtual)
                _selection.Text += $"\nFull mask 0x{item.Full:X}";
            if (_kind.Selected == 4 && item.LogicalDepth == 0)
                _selection.Text = $"{item.Kind} · nominal root\n{Point(item.Bounds.Min)} · extent {width} cells";
        }
        else
            _selection.Text = "No region selected at this display depth.";

        int progress = (int)_replay.Value;
        if (progress > 0)
        {
            var step = _steps[progress - 1];
            _event.Text = $"{progress}/{_stepCount} · {step.Label}"
                + (step.Kind >= ScenarioRayKind.IndexNode ? "" : $" · extent L{step.Depth} · evidence L{step.EvidenceDepth}")
                + (step.Kind == ScenarioRayKind.IndexRejected ? "" : $" · t={Fmt(step.Interval.Enter)}…{Fmt(step.Interval.Exit)}");
        }
        else
            _event.Text = "Before traversal";
        if (_traceCut || _overlayCut || _geometryCut)
            _event.Text += " · Display buffer truncated";

        WorldVoxelHit? candidate = _traceVisible.ButtonPressed && progress == _stepCount ? _proof.Candidate : null;
        ReadOnlySpan<RootIndexNode> index = _rootIndex.Visible && _rootIndex.ButtonPressed && _snapshot.Tree?.Accelerator is { } accelerator
            ? accelerator.Nodes : default;
        int coverageCount = 0;
        if (_rootCoverage.ButtonPressed && !index.IsEmpty)
        {
            var tree = _snapshot.Tree!;
            foreach (var node in index)
            {
                if (coverageCount == _coverage.Length)
                {
                    _event.Text += " · Coverage display truncated";
                    break;
                }
                if (node.Leaf && tree.TryGetSibling(RootAcceleration.Key(node.Bounds.Min, tree.Lattice.MaxDepth), out var root))
                    _coverage[coverageCount++] = root.Bounds;
            }
        }
        _view.ShowScenario(_snapshot, _session.Scenario.Visible, _ray, _solid.AsSpan(0, _solidCount),
            _overlay.AsSpan(0, _hierarchy.ButtonPressed ? _overlayCount : 0), selected,
            _steps.AsSpan(0, _traceVisible.ButtonPressed ? progress : 0), _snapshot.Flat is not null ? _fine : _tree.Fine,
            candidate, index, _coverage.AsSpan(0, coverageCount));
    }

    private static HBoxContainer Row(Container parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        return row;
    }

    private static Label LabelIn(Container parent, string text, int size, Color color)
    {
        var label = LatticeViewer.MakeLabel(text, size, color);
        if (parent is VBoxContainer)
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        parent.AddChild(label);
        return label;
    }

    private static void ButtonIn(Container parent, string text, Action action)
    {
        var button = new Button { Text = text };
        button.Pressed += action;
        parent.AddChild(button);
    }

    private static void AddChoice(Container parent, string text, OptionButton choice, params string[] choices)
    {
        LabelIn(parent, text, 14, Muted);
        foreach (var value in choices)
            choice.AddItem(value);
        choice.Select(0);
        parent.AddChild(choice);
    }

    private static SpinBox Number(Container parent, string text, double min, double max, double value, double step = 1, int controlWidth = 68)
    {
        LabelIn(parent, text, 14, Muted);
        var input = new SpinBox { MinValue = min, MaxValue = max, Value = value, Step = step, CustomMinimumSize = new Vector2(controlWidth, 0) };
        parent.AddChild(input);
        return input;
    }

    private static SpinBox[] ReadVector(Container parent, string label) =>
        [Number(parent, label + " X", -512, 512, 0, 0.25), Number(parent, "Y", -512, 512, 0, 0.25), Number(parent, "Z", -512, 512, 0, 0.25)];

    private static void SetVector(SpinBox[] controls, DomainPoint point)
    {
        controls[0].SetValueNoSignal(point.X);
        controls[1].SetValueNoSignal(point.Y);
        controls[2].SetValueNoSignal(point.Z);
    }

    private static DomainPoint Read(SpinBox[] controls) => new(controls[0].Value, controls[1].Value, controls[2].Value);

    private static void AddSlider(Container parent, string name, HSlider slider)
    {
        var row = Row(parent);
        var label = LabelIn(row, name, 14, Muted);
        label.CustomMinimumSize = new Vector2(98, 0);
        ButtonIn(row, "Prev", () => slider.Value--);
        row.AddChild(slider);
        ButtonIn(row, "Next", () => slider.Value++);
    }

    private static void SetSlider(HSlider slider, int length, int selection)
    {
        slider.SetValueNoSignal(0);
        slider.MaxValue = length;
        slider.SetValueNoSignal(selection);
    }

    private static string Fmt(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    private static string Point(GridPoint point) => $"({point.X}, {point.Y}, {point.Z})";
}
