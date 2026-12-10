using System.Globalization;
using Godot;
using SpatialLab;

internal sealed class UniformLab
{
    private readonly OptionButton _preset = new(), _layout = new(), _query = new();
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
    private readonly VoxelSceneView _view;
    private UniformBrickGrid[] _worlds = [];
    private DomainLattice _lattice = null!;
    private UniformSnapshot _snapshot = null!;
    private BrickRayResult _proof;
    private VoxelRay _ray;
    private GridBounds _visible;
    private long _width;

    public UniformLab(VBoxContainer page)
    {
        var actions = Row(page);
        Select(actions, _preset, "Excavation · 32³", "Large region · 1024³");
        Select(actions, _layout, "Inherited overrides", "Split and collapse");
        Button(actions, "Create solid", () => AssignRoot(CoverageKind.Full));
        Button(actions, "Carve tunnel", () => Tunnel(CoverageKind.Empty));
        Button(actions, "Refill tunnel", () => Tunnel(CoverageKind.Full));
        Button(actions, "Unload entrance", () => Entrance(CoverageKind.Unavailable));
        Button(actions, "Place solid block", () => Entrance(CoverageKind.Full));
        Button(actions, "Clear region", () => AssignRoot(CoverageKind.Empty));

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

        var inspector = LatticeViewer.MakePanel(columns, 1.45f);
        _extent = Label(inspector, "", 18, "#74DFCC");
        _storage = Label(inspector, "", 15);
        _state = Label(inspector, "", 14, "#ACB9D1");
        _proofLabel = Label(inspector, "", 16);
        _work = Label(inspector, "", 14, "#ACB9D1");

        var footer = LatticeViewer.MakePanel(Row(page), 1);
        var query = Row(footer);
        Select(query, _query, "Closest hit", "Any hit");
        query.AddChild(_capped);
        query.AddChild(_depth);
        var replay = Row(footer);
        Label(replay, "Ray replay", 14);
        Button(replay, "Prev", () => _replay.Value--);
        replay.AddChild(_replay);
        Button(replay, "Next", () => _replay.Value++);
        _selected = Label(footer, "", 14);

        _preset.ItemSelected += _ => Reset();
        _layout.ItemSelected += _ => Refresh();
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
        return passed;
    }

    private void Reset()
    {
        int depth = _preset.Selected == 0 ? 5 : 10;
        _width = 1L << depth;
        _lattice = new DomainLattice(depth, depth, depth, depth);
        _visible = TreeCoordinates.Box(default, _width);
        double line = _width / 32d + .5;
        _ray = new VoxelRay(new(-2, line, line), new(1, 0, 0), _width + 4);
        _worlds = [new UniformBrickGrid(_lattice, UniformLayout.Overlay), new UniformBrickGrid(_lattice, UniformLayout.Split)];
        _depth.MaxValue = depth;
        AssignRoot(CoverageKind.Full);
    }

    private void AssignRoot(CoverageKind kind)
    {
        var root = _lattice.ResolveFinest(default, 0);
        foreach (var world in _worlds)
            world.SetRegion(root, kind);
        Publish();
    }

    private void Entrance(CoverageKind kind)
    {
        foreach (var world in _worlds)
            world.SetRegion(_lattice.ResolveFinest(default, 4), kind);
        Publish();
    }

    private void Tunnel(CoverageKind kind)
    {
        for (int i = 0; i < 12; i++)
        {
            var tile = _lattice.ResolveFinest(new GridPoint(i * (_width / 16), 0, 0), 4);
            foreach (var world in _worlds)
                world.SetRegion(tile, kind);
        }
        Publish();
    }

    private void Publish()
    {
        foreach (var world in _worlds)
            world.Publish();
        Refresh();
    }

    private void Refresh()
    {
        _snapshot = _worlds[_layout.Selected].Published;
        var account = new UniformAccounting();
        _snapshot.Account(account);
        var work = _snapshot.Publication;
        _extent.Text = $"Revision {_snapshot.Revision} · {_width}³ finest cells per root";
        _storage.Text = $"Represented {_snapshot.RepresentedCells.ToString("N0", CultureInfo.InvariantCulture)} cells"
            + $"\nOccupied {_snapshot.OccupiedCells.ToString("N0", CultureInfo.InvariantCulture)} cells"
            + $"\nUnavailable {_snapshot.UnavailableCells.ToString("N0", CultureInfo.InvariantCulture)} cells"
            + $"\n{account.Descriptors} descriptor slots · {account.Terminals} mixed terminals"
            + $"\n{account.Overrides} override slots · {account.AccountedBytes:N0} tracked bytes";
        _state.Text = $"Last publish · {work.Splits} splits · {work.Collapses} collapses\n"
            + $"Wrote {work.SlotsWritten} child slots · removed {work.RedundantOverridesRemoved} redundant overrides";
        int? cap = _capped.ButtonPressed ? (int)_depth.Value : null;
        _depth.Editable = cap.HasValue;
        _proof = _snapshot.Query(_ray, _query.Selected == 0 ? RayQuery.Closest : RayQuery.Any, cap, trace: _trace);
        _proofLabel.Text = $"{(cap.HasValue ? $"Cap L{cap}" : "Exact")} · {_proof.Proof} · {_proof.Stop}"
            + (_proof.Candidate is { } hit ? $"\nVerified ({hit.Cell.X}, {hit.Cell.Y}, {hit.Cell.Z}) at t={hit.Interval.Enter:G}" : "");
        _work.Text = $"Root tests {_trace.RootTests} · Child tests {_trace.ChildTests}\n"
            + $"Branch visits {_trace.NodeVisits} · Mixed terminal loads {_trace.TerminalLoads} · Fine visits {_trace.LocalSteps}";
        _replay.MaxValue = _trace.Count;
        _replay.SetValueNoSignal(_trace.Count);
        Draw();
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
