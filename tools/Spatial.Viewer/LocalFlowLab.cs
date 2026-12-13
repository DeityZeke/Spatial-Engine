using Godot;
using SpatialLab;
using SpatialLab.Flow;
using Velocity = System.Numerics.Vector3;

internal sealed partial class LocalFlowLab
{
    private static readonly DomainLattice Lattice = new(30, 6, 5, 7);
    private static readonly CellAddress Region = new(new(-1, 0, 0), default, 0);
    private static readonly Velocity BaseVelocity = new(6, 0, 2);
    private static readonly string[] Presets = ["implicit", "broad", "fine", "nested", "calm", "absolute", "replacement", "river", "deep", "split", "recompressed"];
    private static readonly DomainPoint DeepProbe = new(-42.78125, 12, 45.40625);
    private static readonly int[] Sizes = [12, 24, 48];
    private static readonly Color DeltaColor = new("#e1a64c"), AbsoluteColor = new("#975bce");
    private readonly OptionButton _fixture = Options("Implicit", "Broad correction", "Fine correction", "Nested additions",
        "Absolute calm", "Absolute + variation", "Prevailing replacement", "River and waterfall", "Isolated deep operation", "Divergent split", "Recompressed path");
    private readonly OptionButton _layout = Options("Explicit", "Compressed");
    private readonly OptionButton _plane = Options("XZ", "XY", "YZ");
    private readonly OptionButton _display = Options("12 × 12", "24 × 24", "48 × 48");
    private readonly SpinBox _ownership = Spin(0, 30, 2), _max = Spin(0, 30, 8), _sampling = Spin(0, 30, 8), _editDepth = Spin(0, 30, 4);
    private readonly SpinBox _x = Spin(-128, 128, -3, .25), _y = Spin(-128, 128, -2, .25), _z = Spin(-128, 128, 1, .25);
    private readonly HSlider _slice = new() { MinValue = 0, MaxValue = 1, Step = 1d / 128, Value = .375, CustomMinimumSize = new(127, 0) };
    private readonly CheckBox _compare = new() { Text = "Compare held view" };
    private readonly Label _status = new(), _probeInfo = new(), _trace = new(), _leftTitle = new();
    private readonly FlowLab.FlowPlot _left = new(), _right = new();
    private readonly RoutePlot _routes = new();
    private readonly Label _routing = new();
    private DomainPoint[] _points = [];
    private Velocity[] _comparison = [], _composed = [];
    private Color[] _colors = [];
    private (LocalFlowField Explicit, LocalFlowField Compressed) _views;
    private (LocalFlowField Explicit, LocalFlowField Compressed)? _history;
    private LocalFlowField View => _layout.Selected == 1 ? _views.Compressed : _views.Explicit;
    private LocalFlowField? Held => _layout.Selected == 1 ? _history?.Compressed : _history?.Explicit;
    private string? _configurationError;
    private DomainPoint _probe = new(-43, 11, 46);
    private bool _loading;
    private int _side;

    public LocalFlowLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 8);
        var settings = Row(page);
        Add(settings, "Authored fixture", _fixture);
        Add(settings, "Local layout", _layout);
        Add(settings, "Ownership depth", _ownership);
        Add(settings, "Residual limit", _max);
        Add(settings, "Consumer depth", _sampling);
        Add(settings, "Slice plane", _plane);
        Add(settings, "Slice position", _slice);
        Add(settings, "Display samples", _display);
        var edit = Row(page);
        Add(edit, "Edit depth", _editDepth);
        Add(edit, "Velocity X", _x);
        Add(edit, "Y", _y);
        Add(edit, "Z", _z);
        Button(edit, "Set delta", () => Edit(FlowEditKind.SetDelta));
        Button(edit, "Set absolute", () => Edit(FlowEditKind.SetAbsolute));
        Button(edit, "Remove", () => Edit(FlowEditKind.RemoveOperation));
        Button(edit, "Clear subtree", () => Edit(FlowEditKind.ClearSubtree));
        Button(edit, "Replace prevailing", Replace);
        Button(edit, "Reset fixture", LoadFixture);
        edit.AddChild(_compare);
        page.AddChild(_status);
        page.AddChild(_probeInfo);
        page.AddChild(_trace);
        page.AddChild(_routing);
        page.AddChild(_routes);
        var plots = Row(page);
        plots.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        AddPlot(_left, _leftTitle);
        AddPlot(_right, new Label { Text = "Resolved velocity and applicable operations" });
        page.AddChild(new Label { Text = "Gold marks additions. Violet marks absolute overrides. Stronger tints indicate deeper operations. Select a cell to inspect or edit." });
        _fixture.ItemSelected += index => { if (index >= 8) Show(Presets[index]); else LoadFixture(); };
        _layout.ItemSelected += _ => { if (!_loading) Render(); };
        _plane.ItemSelected += _ => { if (!_loading) Render(); };
        _display.ItemSelected += _ => { if (!_loading) Render(); };
        _slice.ValueChanged += _ => { if (!_loading) Render(); };
        _compare.Toggled += _ => { if (!_loading) Render(); };
        _ownership.ValueChanged += _ => Configure();
        _max.ValueChanged += _ => Configure();
        _sampling.ValueChanged += _ => Configure();
        _editDepth.ValueChanged += _ => { if (!_loading) UpdateProbe(); };
        Show("nested");

        void AddPlot(FlowLab.FlowPlot plot, Label label)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            plots.AddChild(column);
            column.AddChild(label);
            column.AddChild(plot);
            plot.SelectProbe = i => { _probe = _points[i]; UpdateProbe(); };
        }
    }

    public void Show(string preset)
    {
        bool explicitLayout = preset.EndsWith("-explicit", StringComparison.Ordinal);
        if (explicitLayout) preset = preset[..^"-explicit".Length];
        bool probeMiss = preset == "deep-miss";
        if (probeMiss) preset = "deep";
        int selected = Array.IndexOf(Presets, preset);
        _loading = true;
        _fixture.Select(Math.Max(selected, 0));
        _layout.Select(selected >= 8 && !explicitLayout ? 1 : 0);
        _ownership.Value = 2;
        _max.Value = selected >= 8 ? 30 : 8;
        _sampling.Value = selected >= 8 ? 30 : 8;
        _editDepth.Value = selected >= 8 ? 11 : 4;
        _display.Select(1);
        _plane.Select(preset == "river" ? 2 : 0);
        _slice.Value = preset is "fine" or "nested" or "absolute" ? .46875 : .375;
        _probe = preset switch { "river" => new(-40, 9, 81), "fine" or "nested" or "absolute" => new(-38, 15, 46),
            "deep" or "split" or "recompressed" => DeepProbe, _ => new(-43, 11, 46) };
        if (probeMiss) _probe = _probe with { X = _probe.X + Lattice.GetCellSize(30).X };
        _loading = false;
        LoadFixture();
    }

    public bool Verify()
    {
        foreach (var preset in Presets)
        {
            Show(preset);
            if (View.OwnerCount == 0 != (preset == "implicit")) return false;
            for (int i = 0; i < _points.Length; i++)
                if (_composed[i] != _views.Explicit.Evaluate(_points[i]) || _composed[i] != _views.Compressed.Evaluate(_points[i])) return false;
        }
        Show("deep");
        var probe = Lattice.QuantizeToCenter(ProjectedProbe(), 30);
        if (_views.Explicit.InspectTraversal(probe).Work.PhysicalNodes != 29 || View.InspectTraversal(probe).Work.SkippedLevels != 28) return false;
        Edit(FlowEditKind.SetDelta);
        if (View.Inspect(probe).Total != 2 || Held?.Inspect(probe).Total != 1) return false;
        Edit(FlowEditKind.RemoveOperation);
        if (View.InspectTraversal(probe).Work.SkippedLevels != 28 || Held?.Inspect(probe).Total != 2) return false;
        Show("calm");
        var position = ProjectedProbe();
        if (View.Sample(position) != Velocity.Zero) return false;
        var old = View;
        _ownership.Value = 1;
        if (!ReferenceEquals(old, View) || !_status.Text.StartsWith("Invalid", StringComparison.Ordinal)) return false;
        _ownership.Value = 2;
        _editDepth.Value = 1;
        Edit(FlowEditKind.SetDelta);
        if (!ReferenceEquals(old, View)) return false;
        _editDepth.Value = 2;
        Edit(FlowEditKind.RemoveOperation);
        if (View.Sample(position) != BaseVelocity || old.Sample(position) != Velocity.Zero) return false;
        Show("replacement");
        if (Held is not { } held || View.Prevailing.Sample(position) == held.Prevailing.Sample(position) ||
            View.Sample(position) != held.Sample(position)) return false;
        Show("river");
        _display.Select(2);
        Render();
        return _points.Length == 48 * 48 && View.OwnerCount > 1;
    }

    private void LoadFixture()
    {
        TryEdit(() =>
        {
            var source = FlowSource.Uniform(Lattice, BaseVelocity, Region);
            var prevailing = new FlowField(source, (int)_ownership.Value, (int)_max.Value, (int)_sampling.Value);
            int broad = Math.Max(prevailing.OwnershipDepth, Math.Min(2, prevailing.MaximumResidualDepth));
            var center = Lattice.Resolve(new(-42, 12, 45), broad);
            var child = Descend(center, 3);
            var fine = Descend(child, 6);
            var delta = new Velocity(-3, -2, 1);
            var deep = Lattice.Resolve(DeepProbe, prevailing.MaximumResidualDepth);
            int difference = Math.Max(0, deep.Depth - prevailing.OwnershipDepth - 6);
            var fork = deep with { Local = deep.Local with { Z = deep.Local.Z ^ (1L << difference) } };
            LocalFlowField Build(LocalFlowField empty) => _fixture.Selected switch
            {
                1 => empty.SetDelta(center, delta),
                2 => empty.SetDelta(fine, new(-8, 0, 9)),
                3 => empty.SetDelta(center, delta).SetDelta(child, new(-2, 2, 4)).SetDelta(fine, new(0, -5, -3)),
                4 => empty.SetAbsolute(center, default),
                5 => empty.SetAbsolute(center, new(0, -2, 8)).SetDelta(child, new(2, 0, 1)).SetDelta(fine, new(0, -4, 2)),
                6 => empty.SetAbsolute(center, new(-3, 2, 0)).SetDelta(Lattice.Resolve(new(-11, 12, 45), broad), delta),
                7 => River(empty, broad),
                8 => empty.SetAbsolute(deep, new(0, -8, 8)),
                9 or 10 => empty.SetAbsolute(deep, new(0, -8, 8)).SetDelta(fork, new(-5, 2, -4)),
                _ => empty
            };
            var candidate = (Explicit: Build(new LocalFlowField(prevailing)), Compressed: Build(new LocalFlowField(prevailing, LocalFlowLayout.Compressed)));
            _views = candidate;
            _history = null;
            if (_fixture.Selected == 6) ChangeBoth(Revised, keepHistory: true);
            if (_fixture.Selected == 10) ChangeBoth(view => view.RemoveOperation(fork), keepHistory: true);
            _configurationError = null;
            _compare.SetPressedNoSignal(_history is not null);
            Render();

            CellAddress Descend(CellAddress address, int octant) => address.Depth < prevailing.MaximumResidualDepth ? Lattice.GetChild(address, octant) : address;
        });
    }

    private static LocalFlowField River(LocalFlowField field, int depth)
    {
        var head = Lattice.Resolve(new(-40, 21, 35), depth);
        var bend = Lattice.Resolve(new(-40, 21, 70), depth);
        var fall = Lattice.Resolve(new(-40, 13, 81), depth);
        var basin = Lattice.Resolve(new(-40, 4, 81), depth);
        var outlet = Lattice.Resolve(new(-25, 4, 111), depth);
        var lower = fall.Depth < field.Prevailing.MaximumResidualDepth ? Lattice.GetChild(fall, 4) : fall;
        return field.Apply([
            new(head, FlowEditKind.SetAbsolute, new(0, 0, 11)),
            new(bend, FlowEditKind.SetAbsolute, new(1, -1, 9)),
            new(fall, FlowEditKind.SetAbsolute, new(0, -9, 3)),
            new(lower, FlowEditKind.SetAbsolute, new(0, -14, 2)),
            new(basin, FlowEditKind.SetAbsolute, new(2, 1, 7)),
            new(outlet, FlowEditKind.SetAbsolute, new(1, 0, 10))
        ]);
    }

    private void Configure()
    {
        if (_loading) return;
        TryEdit(() =>
        {
            ChangeBoth(view => view.WithPrevailing(new FlowField(view.Prevailing.Source, (int)_ownership.Value, (int)_max.Value, (int)_sampling.Value)));
            _configurationError = null;
            Render();
        }, configuration: true);
    }

    private void Edit(FlowEditKind kind)
    {
        if (_configurationError is not null) return;
        TryEdit(() =>
        {
            var address = Lattice.Resolve(ProjectedProbe(), (int)_editDepth.Value);
            var value = kind is FlowEditKind.SetAbsolute or FlowEditKind.SetDelta
                ? new Velocity((float)_x.Value, (float)_y.Value, (float)_z.Value) : default;
            ChangeBoth(view => view.Apply([new(address, kind, value)]), keepHistory: true);
            Render();
        });
    }

    private void Replace()
    {
        if (_configurationError is not null) return;
        TryEdit(() =>
        {
            ChangeBoth(Revised, keepHistory: true);
            _compare.SetPressedNoSignal(true);
            Render();
        });
    }

    private void ChangeBoth(Func<LocalFlowField, LocalFlowField> change, bool keepHistory = false)
    {
        var updated = (Explicit: change(_views.Explicit), Compressed: change(_views.Compressed));
        if (keepHistory && !ReferenceEquals(updated.Explicit, _views.Explicit)) _history = _views;
        _views = updated;
    }

    private static LocalFlowField Revised(LocalFlowField view)
    {
        var old = view.Prevailing.Sample(Lattice.GetCenter(Region));
        var velocity = old == BaseVelocity ? new Velocity(10, 0, -1) : BaseVelocity;
        return view.WithPrevailing(view.Prevailing.WithSource(FlowSource.Uniform(Lattice, velocity, Region)));
    }

    private void TryEdit(Action apply, bool configuration = false)
    {
        try { apply(); }
        catch (Exception e) when (e is ArgumentException or OverflowException)
        {
            _status.Text = $"Invalid setting or edit. {e.Message.Split('\n')[0]}";
            if (configuration) _configurationError = _status.Text;
        }
    }

    private void Render()
    {
        int grid = Sizes[_display.Selected];
        if (_side != grid)
        {
            _side = grid;
            _points = new DomainPoint[grid * grid];
            _comparison = new Velocity[_points.Length];
            _composed = new Velocity[_points.Length];
            _colors = new Color[_points.Length];
        }
        var view = View;
        var prevailing = view.Prevailing;
        var prior = _compare.ButtonPressed ? Held : null;
        bool held = prior is not null;
        _leftTitle.Text = held ? "Resolved velocity in held view" : "Prevailing velocity";
        Span<FlowStep> steps = stackalloc FlowStep[31];
        for (int i = 0; i < _points.Length; i++)
        {
            var p = _points[i] = Point((i % grid + .5) / grid, (i / grid + .5) / grid, _slice.Value, _plane.Selected);
            var center = Lattice.QuantizeToCenter(p, prevailing.SamplingDepth);
            var inspection = view.Inspect(center, steps);
            _comparison[i] = prior?.Evaluate(p) ?? inspection.Prevailing;
            _composed[i] = inspection.Velocity;
            if (inspection.Total == 0) { _colors[i] = Colors.Transparent; continue; }
            var step = steps[inspection.Total - 1];
            float alpha = .32f + .55f * (step.Depth - prevailing.OwnershipDepth + 1) /
                (prevailing.MaximumResidualDepth - prevailing.OwnershipDepth + 1);
            _colors[i] = (step.Kind == FlowOperationKind.Additive ? DeltaColor : AbsoluteColor) with { A = alpha };
        }
        var a = LocalFlowField.MeasureStorage([_views.Explicit]);
        var b = LocalFlowField.MeasureStorage([_views.Compressed]);
        _status.Text = _configurationError ?? $"Owners {view.OwnerCount:N0}   |   Operations {a.OperationNodes:N0}   |   Explicit {a.RoutingNodes:N0} routing / {a.PayloadBytes:N0} B   |   " +
            $"Compressed {b.RoutingNodes:N0} routing + {b.CompressedPaths:N0} prefixes / {b.PayloadBytes:N0} B";
        _left.Set(_comparison, grid, _plane.Selected, prevailing.OwnershipDepth);
        _right.Set(_composed, grid, _plane.Selected, prevailing.OwnershipDepth, _colors);
        UpdateProbe();
    }

    private void UpdateProbe()
    {
        var p = ProjectedProbe();
        var center = Lattice.QuantizeToCenter(p, View.Prevailing.SamplingDepth);
        Span<FlowStep> steps = stackalloc FlowStep[31];
        var explicitTrace = _views.Explicit.InspectTraversal(center, View.Layout == LocalFlowLayout.Explicit ? steps : default, _routes.Explicit);
        var compressedTrace = _views.Compressed.InspectTraversal(center, View.Layout == LocalFlowLayout.Compressed ? steps : default, _routes.Compressed);
        var info = View.Layout == LocalFlowLayout.Explicit ? explicitTrace.Observation : compressedTrace.Observation;
        _routes.Set(explicitTrace.RouteWritten, compressedTrace.RouteWritten, View.Prevailing.OwnershipDepth, View.Prevailing.MaximumResidualDepth);
        _routing.Text = $"Probe visits   Explicit {explicitTrace.Work.PhysicalNodes}   ·   Compressed {compressedTrace.Work.PhysicalNodes}   |   " +
            $"Prefix hits {compressedTrace.Work.PrefixHits}   ·   Misses {compressedTrace.Work.PrefixMisses}   ·   Skipped levels {compressedTrace.Work.SkippedLevels}";
        if (_compare.ButtonPressed && Held is { } held)
            _routing.Text += $"   |   Held view {held.InspectTraversal(center).Work.PhysicalNodes} visits";
        var a = info.Owner;
        _probeInfo.Text = $"Owner d{a.Depth} ({a.Local.X}, {a.Local.Y}, {a.Local.Z})   |   Prevailing {Vector(info.Prevailing)}   |   Resolved {Vector(info.Velocity)}   |   " +
            (info.Total == 0 ? "Implicit at sample" : $"Deepest operation d{steps[info.Total - 1].Depth}");
        var segments = new List<string>();
        for (int i = 0; i < Math.Min(info.Total, 3); i++)
        {
            var step = steps[i];
            segments.Add($"d{step.Depth} {step.Kind} {Vector(step.Value)}   {Vector(step.Inherited)} → {Vector(step.Resolved)}");
        }
        _trace.Text = segments.Count == 0 ? "The selected center inherits prevailing velocity." :
            string.Join("   ·   ", segments) + (info.Total > segments.Count ? $"   ·   +{info.Total - segments.Count} finer" : "");
        var uv = Projection(p, _plane.Selected);
        int row = Math.Clamp((int)(uv.Y * _side), 0, _side - 1);
        int column = Math.Clamp((int)(uv.X * _side), 0, _side - 1);
        _left.Highlight = _right.Highlight = row * _side + column;
        _left.QueueRedraw();
        _right.QueueRedraw();
    }

    private DomainPoint ProjectedProbe()
    {
        var uv = Projection(_probe, _plane.Selected);
        return Point(uv.X, uv.Y, _slice.Value, _plane.Selected);
    }

    private static (double X, double Y) Projection(DomainPoint point, int plane) => plane switch
    {
        0 => ((point.X + 64) / 64, point.Z / 128),
        1 => ((point.X + 64) / 64, 1 - point.Y / 32),
        _ => (point.Z / 128, 1 - point.Y / 32)
    };

    private static DomainPoint Point(double s, double t, double fixedAxis, int plane)
    {
        // The slider endpoints select interior sample coordinates at both faces.
        double slice = Math.Clamp(fixedAxis, 1d / 256, 255d / 256);
        return plane switch
        {
            0 => new(-64 + s * 64, slice * 32, t * 128),
            1 => new(-64 + s * 64, (1 - t) * 32, slice * 128),
            _ => new(-64 + slice * 64, (1 - t) * 32, s * 128)
        };
    }

    private static string Vector(Velocity value) => $"({value.X:F1}, {value.Y:F1}, {value.Z:F1})";
    private static SpinBox Spin(int min, int max, double value, double step = 1) => new()
    {
        MinValue = min, MaxValue = max, Value = value, Step = step, CustomMinimumSize = new(70, 0)
    };

    private static HBoxContainer Row(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        page.AddChild(row);
        return row;
    }

    private static void Add(HBoxContainer row, string label, Control control)
    {
        var column = new VBoxContainer();
        row.AddChild(column);
        column.AddChild(new Label { Text = label });
        column.AddChild(control);
    }

    private static void Button(HBoxContainer row, string label, Action run)
    {
        var button = new Button { Text = label, SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        row.AddChild(button);
        button.Pressed += run;
    }

    private static OptionButton Options(params string[] labels)
    {
        var control = new OptionButton();
        foreach (string label in labels) control.AddItem(label);
        return control;
    }

    private sealed partial class RoutePlot : Control
    {
        private static readonly Color Ink = new("#dce9f4"), Tick = new("#495872"), Prefix = new("#73d8c8"), Miss = new("#dc8a72");
        private int _explicitCount, _compressedCount, _owner, _max;
        public FlowRouteStep[] Explicit { get; } = new FlowRouteStep[31];
        public FlowRouteStep[] Compressed { get; } = new FlowRouteStep[31];

        public RoutePlot() => CustomMinimumSize = new Vector2(0, 48);

        public void Set(int explicitCount, int compressedCount, int owner, int max)
        {
            (_explicitCount, _compressedCount, _owner, _max) = (explicitCount, compressedCount, owner, max);
            QueueRedraw();
        }

        public override void _Draw()
        {
            var font = GetThemeDefaultFont();
            DrawString(font, new(0, 15), "Explicit", fontSize: 13, modulate: Ink);
            DrawString(font, new(0, 37), "Compressed", fontSize: 13, modulate: Ink);
            Row(Explicit.AsSpan(0, _explicitCount), 11);
            Row(Compressed.AsSpan(0, _compressedCount), 33);
            DrawString(font, new(Size.X - 59, 14), $"d{_max}", fontSize: 12, modulate: Ink);
        }

        private void Row(ReadOnlySpan<FlowRouteStep> row, float y)
        {
            float left = 104, right = Size.X - 70;
            float X(int depth) => left + (right - left) * (depth - _owner) / Math.Max(1, _max - _owner);
            DrawLine(new(left, y), new(right, y), Tick, 1);
            foreach (var step in row)
            {
                float start = X(step.Depth);
                if (step.Kind is FlowRouteKind.PrefixHit or FlowRouteKind.PrefixMiss)
                {
                    DrawLine(new(start, y), new(X(step.EndDepth), y), step.Kind == FlowRouteKind.PrefixHit ? Prefix : Miss, 4);
                    continue;
                }
                float radius = step.Kind is FlowRouteKind.Operation or FlowRouteKind.Branch ? 5 : 2;
                var color = step.Kind == FlowRouteKind.Operation ? DeltaColor : step.Kind == FlowRouteKind.Branch ? AbsoluteColor : Ink;
                DrawCircle(new(start, y), radius, color);
            }
        }
    }
}
