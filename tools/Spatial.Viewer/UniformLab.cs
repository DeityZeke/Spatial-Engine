using System.Globalization;
using Godot;
using SpatialLab;

internal sealed class UniformLab
{
    private readonly OptionButton _preset = new(), _layout = new(), _query = new();
    private readonly OptionButton _mutation = new(), _traversal = new(), _observer = new();
    private readonly SpinBox _requests = new() { MinValue = 1, MaxValue = 16, Value = 4, Step = 1 };
    private readonly CheckBox _authority = new() { Text = "Authority", ButtonPressed = true };
    private readonly CheckBox _allocated = new() { Text = "Allocated", ButtonPressed = true };
    private readonly CheckBox _inherited = new() { Text = "Inherited" };
    private readonly CheckBox _overrides = new() { Text = "Overrides", ButtonPressed = true };
    private readonly CheckBox _traceEnabled = new() { Text = "Trace", ButtonPressed = true };
    private readonly CheckBox _capped = new() { Text = "Inspection cap" };
    private readonly SpinBox _depth = new() { MinValue = 0, MaxValue = 10, Value = 4, Step = 1 };
    private readonly HSlider _replay = new() { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly UniformRegion[] _regions = new UniformRegion[512], _shown = new UniformRegion[512];
    private readonly TreeRayTrace _trace = new(512, 64);
    private readonly Label _extent, _storage, _state, _proofLabel, _work, _selected;
    private readonly Label _batchState, _batchResult, _observation;
    private readonly SpinBox _older = new() { MinValue = 0, MaxValue = 0, Step = 1 };
    private readonly ColorRect[] _pendingLine = new ColorRect[64];
    private readonly List<UniformSnapshot[]> _history = [];
    private readonly VoxelSceneView _view;
    private UniformBrickGrid[] _worlds = [];
    private BatchedUniformBrickGrid[] _groups = [];
    private BatchedUniformBrickGrid[] _maskGroups = [];
    private BatchedUniformBrickGrid[] _compactGroups = [];
    private BatchedUniformBrickGrid[] _packedGroups = [];
    private BatchedUniformBrickGrid[] _directGroups = [];
    private UniformTerminalRuns[] _runs = [];
    private AggregateReader? _reader;
    private AggregateWork _observed;
    private DomainLattice _lattice = null!;
    private UniformSnapshot _snapshot = null!;
    private BrickRayResult _proof;
    private VoxelRay _ray;
    private GridBounds _visible;
    private long _width;
    private int _authored;
    private bool _sameGrouped, _sameEager, _sameMask, _sameRuns, _sameCompact, _samePacked, _sameDirect;

    public UniformLab(VBoxContainer page)
    {
        var actions = Row(page);
        Select(actions, _preset, "Excavation · 32³", "Large region · 1024³", "Fine tunnel · 64³");
        Select(actions, _layout, "Inherited overrides", "Split and collapse");
        Button(actions, "Create solid", () => AssignRoot(CoverageKind.Full));
        Button(actions, "Carve tunnel", () => Tunnel(CoverageKind.Empty));
        Button(actions, "Refill tunnel", () => Tunnel(CoverageKind.Full));
        Button(actions, "Unload entrance", () => Entrance(CoverageKind.Unavailable));
        Button(actions, "Place solid block", () => Entrance(CoverageKind.Full));
        Button(actions, "Clear region", () => AssignRoot(CoverageKind.Empty));

        var staging = Row(page);
        Select(staging, _mutation, "Immediate writer", "Grouped writer", "Terminal runs", "Grouped + mask bounds",
            "Compact native branches", "Parent-owned terminals", "Parent-owned terminals + direct points");
        Button(staging, "Stage fine tunnel", StageFineTunnel);
        Button(staging, "Stage coarse / fine", StageChronology);
        Button(staging, "Stage canceled edit", StageCancellation);
        Button(staging, "Publish batch", Publish);
        var strip = Row(page);
        Label(strip, "Pending tunnel slice", 14, "#ACB9D1");
        for (int i = 0; i < _pendingLine.Length; i++)
        {
            var tile = new ColorRect { CustomMinimumSize = new Vector2(4, 12), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _pendingLine[i] = tile;
            strip.AddChild(tile);
        }
        strip.AddThemeConstantOverride("separation", 2);

        var columns = Row(page);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var render = LatticeViewer.MakePanel(columns, 3);
        var tools = Row(render);
        foreach (var toggle in new[] { _authority, _allocated, _inherited, _overrides, _traceEnabled })
        {
            tools.AddChild(toggle);
            toggle.Toggled += _ => Draw();
        }
        _view = new VoxelSceneView { DirectoryMode = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        Button(tools, "Orbit 90°", _view.RotateCamera);
        render.AddChild(_view);
        Label(render, "Teal solid · steel allocated · muted inherited · amber air · red unavailable", 13, "#ACB9D1");

        var inspectorPanel = LatticeViewer.MakePanel(columns, 1.45f);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        inspectorPanel.AddChild(scroll);
        var inspector = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(inspector);
        _extent = Label(inspector, "", 18, "#74DFCC");
        _storage = Label(inspector, "", 15);
        _state = Label(inspector, "", 14, "#ACB9D1");
        var history = Row(inspector);
        Label(history, "Publications ago", 14, "#ACB9D1");
        history.AddChild(_older);
        _proofLabel = Label(inspector, "", 16);
        _batchState = Label(inspector, "", 14, "#74DFCC");
        _batchResult = Label(inspector, "", 14, "#ACB9D1");
        var observe = Row(inspector);
        Select(observe, _observer, "Observation off", "Uncached", "Publication keys", "Backing keys");
        observe.AddChild(_requests);
        Button(observe, "Observe", Observe);
        _observation = Label(inspector, "", 14, "#ACB9D1");
        _work = Label(inspector, "", 14, "#ACB9D1");

        var footer = LatticeViewer.MakePanel(Row(page), 1);
        var replay = Row(footer);
        Select(replay, _query, "Closest hit", "Any hit");
        Select(replay, _traversal, "Scalar", "Axis rows", "Octant rejection", "Combined");
        replay.AddChild(_capped);
        replay.AddChild(_depth);
        Label(replay, "Ray replay", 14);
        Button(replay, "Prev", () => _replay.Value--);
        replay.AddChild(_replay);
        Button(replay, "Next", () => _replay.Value++);
        _selected = Label(footer, "", 14);

        _preset.ItemSelected += _ => Reset();
        _layout.ItemSelected += _ => Refresh();
        _mutation.ItemSelected += _ => Refresh();
        _traversal.ItemSelected += _ => Refresh();
        _observer.ItemSelected += _ => SelectObservation();
        _older.ValueChanged += _ => Refresh();
        _query.ItemSelected += _ => Refresh();
        _capped.Toggled += _ => Refresh();
        _depth.ValueChanged += _ => Refresh();
        _replay.ValueChanged += _ => Draw();
        Reset();
    }

    public void ShowLarge()
    {
        _preset.Select(1);
        Reset();
    }

    public void ShowExcavation()
    {
        _preset.Select(0);
        Reset();
    }

    public void CarveForCapture()
    {
        Tunnel(CoverageKind.Empty);
        _inherited.ButtonPressed = true;
    }

    public void ShowBatch(bool cancel, bool publish)
    {
        _preset.Select(2);
        Reset();
        _mutation.Select(1);
        if (cancel)
        {
            var offLine = _lattice.ResolveFinest(new GridPoint(0, 8, 0), _lattice.MaxDepth);
            Write(offLine, CoverageKind.Empty);
            Publish();
            StageCancellation();
        }
        else
            StageFineTunnel();
        if (publish)
            Publish();
        else
            Refresh();
    }

    public void ShowComposition(bool cancel)
    {
        _preset.Select(2);
        Reset();
        _mutation.Select(3);
        _traversal.Select(1);
        _observer.Select(3);
        SelectObservation();
        if (cancel)
        {
            Write(_lattice.ResolveFinest(new GridPoint(0, 8, 0), _lattice.MaxDepth), CoverageKind.Empty);
            Publish();
            Observe();
            StageCancellation();
        }
        else
            StageFineTunnel();
        Publish();
    }

    public void ShowCompact(bool packed, bool staged = false, bool direct = false)
    {
        _preset.Select(2);
        Reset();
        _mutation.Select(direct ? 6 : packed ? 5 : 4);
        _observer.Select(3);
        SelectObservation();
        Write(_lattice.ResolveFinest(new GridPoint(0, 32, 0), _lattice.MaxDepth), CoverageKind.Empty);
        Publish();
        StageFineTunnel();
        if (!staged)
            Publish();
    }

    public bool Verify()
    {
        ShowLarge();
        var original = _snapshot;
        var initial = _proof;
        var accounting = new UniformAccounting();
        original.Account(accounting);
        bool passed = initial.Proof == RayProof.Hit && original.OccupiedCells == 1L << 30
            && accounting.Descriptors == 1 && accounting.Terminals == 0;
        CarveForCapture();
        var carved = _snapshot;
        var cut = _proof;
        passed &= carved.OccupiedCells < original.OccupiedCells && cut.Candidate?.Cell.X == 768
            && _snapshot.Publication.Splits > 0 && carved.Inspect(_visible, 8, true, _regions).Count > 1;
        _layout.Select(1);
        Refresh();
        passed &= _proof == cut && _snapshot.OccupiedCells == carved.OccupiedCells;
        Entrance(CoverageKind.Unavailable);
        passed &= _proof.Stop == QueryStop.Nonresident && _proof.Candidate == cut.Candidate;
        Tunnel(CoverageKind.Full);
        passed &= _proof == initial && _snapshot.Publication.Collapses > 0 && original.Query(_ray, RayQuery.Closest) == initial;
        _layout.Select(0);
        AssignRoot(CoverageKind.Empty);
        Entrance(CoverageKind.Full);
        var overrides = _snapshot.Inspect(_visible, 8, false, _regions);
        passed &= _regions.AsSpan(0, overrides.Count).ToArray().Any(region => region.Role == UniformRegionRole.Override && region.Kind == CoverageKind.Full);
        ShowBatch(cancel: false, publish: false);
        var solid = _snapshot;
        passed &= _authored == 64 && _snapshot.GetCell(default) == PointOccupancy.Occupied
            && _groups[0].GetStagedCell(default) == PointOccupancy.Empty;
        Publish();
        passed &= _proof.Proof == RayProof.Miss && _groups[0].LastBatch.DirtyTerminals == 16
            && _groups[0].LastBatch.Writes.BranchesWritten < _worlds[0].Published.Publication.BranchesWritten;
        _older.Value = 1;
        passed &= _snapshot == solid && _proof.Proof == RayProof.Hit;
        ShowBatch(cancel: true, publish: true);
        passed &= _sameGrouped && !_sameEager && _groups[0].LastBatch.RestoredTerminals == 1;
        StageChronology();
        passed &= _groups[0].GetStagedCell(new GridPoint(0, 1, 0)) == PointOccupancy.Nonresident
            && _groups[0].GetStagedCell(default) == PointOccupancy.Occupied;
        Publish();
        passed &= _groups[0].LastBatch.Superseded > 0 && _snapshot.GetCell(new GridPoint(0, 1, 0)) == PointOccupancy.Nonresident;
        ShowComposition(cancel: true);
        passed &= _sameMask && _maskGroups[_layout.Selected].LastBatch.Writes.BranchesWritten == 0
            && _observed.Computations == 0 && _observed.Hits == (int)_requests.Value
            && _proof == _snapshot.Query(_ray, RayQuery.Closest);
        _mutation.Select(2);
        Refresh();
        passed &= _snapshot == _runs[_layout.Selected].Published;
        foreach (bool packed in new[] { false, true })
        {
            ShowCompact(packed, staged: true);
            var previous = _snapshot;
            passed &= _snapshot.GetCell(default) == PointOccupancy.Occupied && _authored == 64;
            Publish();
            accounting = new UniformAccounting();
            _snapshot.Account(accounting);
            passed &= _proof.Proof == RayProof.Miss && accounting.CompactBranches > 0
                && (accounting.PackedTerminals > 0) == packed && _snapshot.Query(_ray, RayQuery.Closest) == _proof;
            _older.Value = 1;
            passed &= _snapshot == previous && _proof.Proof == RayProof.Hit;
            AssignRoot(CoverageKind.Full);
            passed &= _snapshot.Root(default).Kind == CoverageKind.Full;
        }
        ShowCompact(packed: true, direct: true);
        passed &= _snapshot.DirectPoints && _proof.Proof == RayProof.Miss && _snapshot.GetCell(default) == PointOccupancy.Empty;
        _older.Value = 1;
        passed &= _snapshot.GetCell(default) == PointOccupancy.Occupied && _proof.Proof == RayProof.Hit;
        return passed;
    }

    private void Reset()
    {
        int depth = _preset.Selected switch { 1 => 10, 2 => 6, _ => 5 };
        _width = 1L << depth;
        _lattice = new DomainLattice(depth, depth, depth, depth);
        _visible = TreeCoordinates.Box(default, _width);
        double line = _preset.Selected == 2 ? .5 : _width / 32d + .5;
        _ray = new VoxelRay(new(-2, line, line), new(1, 0, 0), _width + 4);
        _worlds = [new UniformBrickGrid(_lattice, UniformLayout.Overlay), new UniformBrickGrid(_lattice, UniformLayout.Split)];
        _groups = [new BatchedUniformBrickGrid(_lattice, UniformLayout.Overlay), new BatchedUniformBrickGrid(_lattice, UniformLayout.Split)];
        _maskGroups = [new BatchedUniformBrickGrid(_lattice, UniformLayout.Overlay, maskSummaries: true),
            new BatchedUniformBrickGrid(_lattice, UniformLayout.Split, maskSummaries: true)];
        _compactGroups = CompactWriters(UniformBacking.CompactBranches);
        _packedGroups = CompactWriters(UniformBacking.PackedTerminals);
        _directGroups = CompactWriters(UniformBacking.PackedTerminals, direct: true);
        _runs = [new UniformTerminalRuns(_lattice, UniformLayout.Overlay), new UniformTerminalRuns(_lattice, UniformLayout.Split)];
        _history.Clear();
        _older.SetValueNoSignal(0);
        _older.MaxValue = 0;
        _mutation.Select(0);
        _traversal.Select(0);
        _observer.Select(0);
        SelectObservation();
        _authored = 0;
        _depth.MaxValue = depth;
        AssignRoot(CoverageKind.Full);
    }

    private BatchedUniformBrickGrid[] CompactWriters(UniformBacking backing, bool direct = false) =>
        [new(_lattice, UniformLayout.Overlay, maskSummaries: true, backing: backing, directPoints: direct),
            new(_lattice, UniformLayout.Split, maskSummaries: true, backing: backing, directPoints: direct)];

    private void AssignRoot(CoverageKind kind)
    {
        var root = _lattice.ResolveFinest(default, 0);
        Write(root, kind);
        Publish();
    }

    private void Entrance(CoverageKind kind)
    {
        Write(_lattice.ResolveFinest(default, 4), kind);
        Publish();
    }

    private void Tunnel(CoverageKind kind)
    {
        for (int i = 0; i < 12; i++)
        {
            var tile = _lattice.ResolveFinest(new GridPoint(i * (_width / 16), 0, 0), 4);
            Write(tile, kind);
        }
        Publish();
    }

    private void Write(CellAddress address, CoverageKind kind)
    {
        foreach (var writer in _worlds)
            writer.SetRegion(address, kind);
        foreach (var writer in _groups)
            writer.SetRegion(address, kind);
        foreach (var writer in _maskGroups)
            writer.SetRegion(address, kind);
        foreach (var writer in _compactGroups)
            writer.SetRegion(address, kind);
        foreach (var writer in _packedGroups)
            writer.SetRegion(address, kind);
        foreach (var writer in _directGroups)
            writer.SetRegion(address, kind);
        foreach (var writer in _runs)
            writer.SetRegion(address, kind);
        _authored++;
    }

    private void StageFineTunnel()
    {
        var kind = _groups[_layout.Selected].GetStagedCell(default) == PointOccupancy.Occupied ? CoverageKind.Empty : CoverageKind.Full;
        for (int x = 0; x < Math.Min(_width, _pendingLine.Length); x++)
            Write(_lattice.ResolveFinest(new GridPoint(x, 0, 0), _lattice.MaxDepth), kind);
        Refresh();
    }

    private void StageChronology()
    {
        var previous = _groups[_layout.Selected].GetStagedCell(default);
        Write(_lattice.ResolveFinest(default, _lattice.MaxDepth),
            previous == PointOccupancy.Occupied ? CoverageKind.Empty : CoverageKind.Full);
        Write(_lattice.ResolveFinest(default, 0), CoverageKind.Full);
        Write(_lattice.ResolveFinest(default, 2), CoverageKind.Unavailable);
        Write(_lattice.ResolveFinest(default, _lattice.MaxDepth), CoverageKind.Full);
        Refresh();
    }

    private void StageCancellation()
    {
        var cell = _lattice.ResolveFinest(default, _lattice.MaxDepth);
        var previous = _groups[_layout.Selected].GetStagedCell(default) switch
        {
            PointOccupancy.Occupied => CoverageKind.Full,
            PointOccupancy.Nonresident => CoverageKind.Unavailable,
            _ => CoverageKind.Empty
        };
        Write(cell, previous == CoverageKind.Full ? CoverageKind.Empty : CoverageKind.Full);
        Write(cell, previous);
        Refresh();
    }

    private void Publish()
    {
        int layout = _layout.Selected;
        var eagerBefore = _worlds[layout].Published;
        var groupBefore = _groups[layout].Published;
        var maskBefore = _maskGroups[layout].Published;
        var compactBefore = _compactGroups[layout].Published;
        var packedBefore = _packedGroups[layout].Published;
        var directBefore = _directGroups[layout].Published;
        var runsBefore = _runs[layout].Published;
        foreach (var world in _worlds)
            world.Publish();
        foreach (var writer in _groups)
            writer.Publish();
        foreach (var writer in _maskGroups)
            writer.Publish();
        foreach (var writer in _compactGroups)
            writer.Publish();
        foreach (var writer in _packedGroups)
            writer.Publish();
        foreach (var writer in _directGroups)
            writer.Publish();
        foreach (var writer in _runs)
            writer.Publish();
        _sameGrouped = _groups[layout].Published == groupBefore;
        _sameEager = _worlds[layout].Published == eagerBefore;
        _sameMask = _maskGroups[layout].Published == maskBefore;
        _sameCompact = _compactGroups[layout].Published == compactBefore;
        _samePacked = _packedGroups[layout].Published == packedBefore;
        _sameDirect = _directGroups[layout].Published == directBefore;
        _sameRuns = _runs[layout].Published == runsBefore;
        UniformSnapshot[] latest = [_worlds[0].Published, _worlds[1].Published, _groups[0].Published, _groups[1].Published,
            _runs[0].Published, _runs[1].Published, _maskGroups[0].Published, _maskGroups[1].Published,
            _compactGroups[0].Published, _compactGroups[1].Published, _packedGroups[0].Published, _packedGroups[1].Published,
            _directGroups[0].Published, _directGroups[1].Published];
        if (_history.Count == 0 || !_history[^1].SequenceEqual(latest))
        {
            _history.Add(latest);
            if (_history.Count > 8)
                _history.RemoveAt(0);
        }
        _older.SetValueNoSignal(0);
        _older.MaxValue = _history.Count - 1;
        _authored = 0;
        Refresh();
        if (_reader is not null)
            Observe();
    }

    private void SelectObservation()
    {
        int choice = _observer.Selected;
        _reader = choice == 0 ? null : new AggregateReader(choice == 2 ? AggregateIdentity.Snapshot : AggregateIdentity.Backing,
            choice == 1 ? 0 : 1024);
        _requests.Editable = _reader is not null;
        _observation.Text = _reader is null ? "" : "Observe this view or publish a batch to request root moments.";
    }

    private void Observe()
    {
        _observed = default;
        if (_reader is null)
            return;
        var view = new AggregateView(_snapshot);
        RegionAggregate result = default;
        int count = (int)_requests.Value;
        for (int i = 0; i < count; i++)
        {
            result = _reader.Read(view, new CellAddress(default, default, 0), AggregateKind.Moments, out var work);
            _observed.Add(work);
        }
        _observation.Text = $"r{view.Revision} · {count} moment requests · {result.Occupied:N0} occupied\n"
            + $"Hits {_observed.Hits:N0} · child hits {_observed.ChildHits:N0} · computations {_observed.Computations:N0}\n"
            + $"Cache {_reader.Storage.Bytes:N0} B";
    }

    private void Refresh()
    {
        int layout = _layout.Selected;
        int writerIndex = layout + 2 * _mutation.Selected;
        _snapshot = _history[_history.Count - 1 - (int)_older.Value][writerIndex];
        var account = new UniformAccounting();
        _snapshot.Account(account);
        var work = _snapshot.Publication;
        _extent.Text = $"Revision {_snapshot.Revision} · {_width}³ finest cells per root";
        _storage.Text = $"{_snapshot.OccupiedCells.ToString("N0", CultureInfo.InvariantCulture)} occupied of "
            + $"{_snapshot.RepresentedCells.ToString("N0", CultureInfo.InvariantCulture)} · {_snapshot.UnavailableCells:N0} unavailable"
            + $"\n{account.Descriptors} slots · {account.Terminals} mixed tiles · {account.AccountedBytes:N0} B";
        _state.Text = $"Wrote {work.SlotsWritten} slots · {work.Splits} splits · {work.Collapses} collapses"
            + (work.RedundantOverridesRemoved > 0 ? $" · removed {work.RedundantOverridesRemoved} overrides" : "");
        if (_snapshot.Root(default).Data is CompactUniformBranch branch)
        {
            int index = _history.Count - 1 - (int)_older.Value;
            var previous = new UniformAccounting();
            var union = new UniformAccounting();
            _snapshot.Account(union);
            if (index > 0)
            {
                _history[index - 1][writerIndex].Account(previous);
                _history[index - 1][writerIndex].Account(union);
            }
            long shared = account.AccountedBytes + previous.AccountedBytes - union.AccountedBytes;
            _state.Text += $"\nRoot basis {branch.Basis} · tags {branch.Tags:X4} · explicit {branch.Explicit:X2} · mixed {branch.Mixed:X2}"
                + $"\n{account.MixedReferences:N0} references · {account.PackedTerminals:N0} packed tiles · {account.BranchSummaryBytes:N0} B summaries"
                + $"\n{work.CompactPayloadBytes:N0} B payload written · {shared:N0} B shared with preceding view";
        }
        RefreshBatch(layout, writerIndex);
        int? cap = _capped.ButtonPressed ? (int)_depth.Value : null;
        _depth.Editable = cap.HasValue;
        var options = _traversal.Selected switch
        {
            1 => RayOptions.AxisRows,
            2 => RayOptions.OctantCull,
            3 => RayOptions.PreparedSigns | RayOptions.AxisRows | RayOptions.MovingMorton | RayOptions.ChildTables,
            _ => RayOptions.Scalar
        };
        _proof = _snapshot.Query(_ray, _query.Selected == 0 ? RayQuery.Closest : RayQuery.Any, cap, trace: _trace, options: options);
        _proofLabel.Text = $"{(cap.HasValue ? $"Cap L{cap}" : "Exact")} · {_proof.Proof} · {_proof.Stop}"
            + (_proof.Candidate is { } hit ? $"\nVerified ({hit.Cell.X}, {hit.Cell.Y}, {hit.Cell.Z}) at t={hit.Interval.Enter:G}" : "");
        _work.Text = $"Root tests {_trace.RootTests} · Child tests {_trace.ChildTests}\n"
            + $"Branch visits {_trace.NodeVisits} · Mixed terminal loads {_trace.TerminalLoads} · Fine visits {_trace.LocalSteps}";
        if (_snapshot.Backing != UniformBacking.Slots)
            _work.Text += $"\n{_trace.NativeChildResolutions} state reads · {_trace.NativeMixedReferences} references · {_trace.NativePackedTerminals} packed tiles";
        _replay.MaxValue = _trace.Count;
        _replay.SetValueNoSignal(_trace.Count);
        Draw();
    }

    private void RefreshBatch(int layout, int writerIndex)
    {
        var group = _mutation.Selected switch
        {
            3 => _maskGroups[layout], 4 => _compactGroups[layout], 5 => _packedGroups[layout], 6 => _directGroups[layout], _ => _groups[layout]
        };
        var current = group.Published;
        int changed = 0, samples = (int)Math.Min(_width, _pendingLine.Length);
        for (int i = 0; i < _pendingLine.Length; i++)
        {
            var tile = _pendingLine[i];
            tile.Visible = i < samples;
            if (!tile.Visible)
                continue;
            var point = new GridPoint(i, 0, 0);
            var actual = current.GetCell(point);
            var pending = group.GetStagedCell(point);
            changed += actual != pending ? 1 : 0;
            tile.Color = new Color(actual != pending ? "#e7ab55" : actual switch
            {
                PointOccupancy.Occupied => "#478f88",
                PointOccupancy.Nonresident => "#ac545e",
                _ => "#35435c"
            });
            tile.TooltipText = $"x={i} · published {actual} · staged {pending}";
        }
        _batchState.Text = $"Pending {_authored} edits · {changed}/{samples} slice cells differ\n"
            + $"Grouped scratch {group.ScratchBytes:N0} B · {group.Pending.StagedNodes:N0} pending nodes";
        var batch = group.LastBatch;
        bool kept = _mutation.Selected switch
        {
            0 => _sameEager, 2 => _sameRuns, 3 => _sameMask, 4 => _sameCompact, 5 => _samePacked, 6 => _sameDirect, _ => _sameGrouped
        };
        long eager = _sameEager ? 0 : _worlds[layout].Published.Publication.BranchesWritten;
        var total = new UniformAccounting();
        foreach (var history in _history)
            history[writerIndex].Account(total);
        _batchResult.Text = $"Last batch {batch.Authored:N0} edits · {batch.Superseded:N0} superseded\n"
            + $"{batch.DirtyTerminals:N0} dirty tiles · {batch.DirtyBranches:N0} dirty ancestors\n"
            + $"Groups rebuilt  immediate {eager:N0} · grouped {batch.Writes.BranchesWritten:N0}\n"
            + $"{batch.Writes.Collapses:N0} collapses · {batch.RestoredTerminals:N0} restored tiles\n"
            + (_mutation.Selected == 2 ? $"Terminal runs {_runs[layout].LastBatch.Runs:N0}\n" : "")
            + $"Identity {(kept ? "held" : "changed")} · {_history.Count} views · {total.AccountedBytes:N0} B shared-aware";
    }

    private void Draw()
    {
        if (_snapshot is null)
            return;
        var inspected = _snapshot.Inspect(_visible, _snapshot.Lattice.MaxDepth, _inherited.ButtonPressed, _regions);
        int shown = 0;
        foreach (var region in _regions.AsSpan(0, inspected.Count))
        {
            bool visible = region.Role switch
            {
                UniformRegionRole.Branch or UniformRegionRole.Terminal => _allocated.ButtonPressed,
                UniformRegionRole.Inherited => _inherited.ButtonPressed,
                UniformRegionRole.Override => _overrides.ButtonPressed,
                _ => _authority.ButtonPressed
            };
            if (visible)
                _shown[shown++] = region;
        }
        int steps = _traceEnabled.ButtonPressed ? (int)_replay.Value : 0;
        _selected.Text = steps == 0 ? "Before ray traversal" : $"{steps}/{_trace.Count} · {_trace.Steps[steps - 1].Kind} · L{_trace.Steps[steps - 1].Depth}"
            + $" · t={_trace.Steps[steps - 1].Interval.Enter:G}…{_trace.Steps[steps - 1].Interval.Exit:G}";
        if (inspected.Truncated || _trace.Truncated)
            _selected.Text += " · Display buffer truncated";
        _view.ShowUniform(_visible, _ray, _shown.AsSpan(0, shown), _trace.Steps.AsSpan(0, steps),
            _traceEnabled.ButtonPressed && steps == _trace.Count ? _proof.Candidate : null);
    }

    private static HBoxContainer Row(Container parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        return row;
    }

    private static Label Label(Container parent, string content, int size, string color = "#F0F4FC")
    {
        var label = LatticeViewer.MakeLabel(content, size, new Color(color));
        parent.AddChild(label);
        if (parent is VBoxContainer)
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    private static void Select(Container parent, OptionButton option, params string[] values)
    {
        foreach (var value in values)
            option.AddItem(value);
        option.Select(0);
        parent.AddChild(option);
    }

    private static void Button(Container parent, string label, Action action)
    {
        var button = new Button { Text = label };
        button.Pressed += action;
        parent.AddChild(button);
    }
}
