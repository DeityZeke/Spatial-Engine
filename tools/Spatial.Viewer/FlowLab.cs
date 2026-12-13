using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Flow;
using Velocity = System.Numerics.Vector3;

internal sealed partial class FlowLab
{
    private static readonly DomainLattice Lattice = new(30, 8, 6, 7);
    private static readonly CellAddress Region = new(new(-1, 0, 0), default, 0);
    private static readonly DomainBounds Bounds = Lattice.GetBounds(Region);
    private static readonly Velocity Baseline = new(5, 0, 2);
    private static readonly int[] DisplaySides = [12, 24, 48];
    private readonly OptionButton _fixture = Options("Uniform current", "Altitude bands", "Coupled river bend");
    private readonly OptionButton _complexity = Options("0  Uniform", "1  One axis", "2  Two axes", "3  Three axes", "4  Full field");
    private readonly OptionButton _encoding = Options("Float3", "Weighted 18", "Signed 18", "Signs 6", "Packed velocity");
    private readonly OptionButton _plane = Options("XZ", "XY", "YZ");
    private readonly OptionButton _display = Options("12 × 12", "24 × 24", "48 × 48");
    private readonly CheckBox[] _axes = [new() { Text = "X" }, new() { Text = "Y" }, new() { Text = "Z" }];
    private readonly SpinBox[] _depths = [Depth(5, 3), Depth(5, 4), Depth(5, 2)];
    private readonly SpinBox _owner = Depth(30, 6);
    private readonly SpinBox _sampling = Depth(30, 8);
    private readonly SpinBox _limit = Depth(64, 24, 1);
    private readonly HSlider _slice = new() { MinValue = 0, MaxValue = 1, Step = 1.0 / 128, Value = .5625, CustomMinimumSize = new(160, 0) };
    private readonly Label _status = new();
    private readonly Label _measure = new();
    private readonly Label _inspect = new();
    private readonly Label _referenceName = new();
    private readonly FlowPlot _referencePlot = new(), _actualPlot = new();
    private DomainPoint[] _points = [];
    private Velocity[] _reference = [], _actual = [];
    private FlowField _field;
    private bool _busy, _sourcePending;
    private int _grid, _probe;
    private double _buildMs;
    private long _buildBytes;

    public FlowLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 11);
        var sourceRow = Row(page);
        Add(sourceRow, "Fixture", _fixture);
        Add(sourceRow, "Representation", _complexity);
        var axes = new HBoxContainer();
        foreach (var axis in _axes) axes.AddChild(axis);
        Add(sourceRow, "Active axes", axes);
        for (int i = 0; i < 3; i++) Add(sourceRow, $"{_axes[i].Text} backing depth", _depths[i]);
        var settings = Row(page);
        Add(settings, "Encoding", _encoding);
        Add(settings, "Packed component limit", _limit);
        Add(settings, "Ownership depth", _owner);
        Add(settings, "Consumer depth", _sampling);
        Add(settings, "Slice plane", _plane);
        Add(settings, "Slice position", _slice);
        Add(settings, "Display samples", _display);
        page.AddChild(_status);
        page.AddChild(_measure);
        page.AddChild(_inspect);
        var plots = Row(page);
        plots.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        AddPlot(_referencePlot, _referenceName);
        AddPlot(_actualPlot, new Label { Text = "Selected prevailing field" });
        page.AddChild(new Label { Text = "Cell color shows speed. Arrows show in-plane velocity. Circles show velocity perpendicular to the slice. Click to inspect." });

        _fixture.ItemSelected += _ => Rebuild();
        _encoding.ItemSelected += _ => Rebuild();
        _limit.ValueChanged += _ => Rebuild();
        _complexity.ItemSelected += item =>
        {
            _busy = true;
            SetAxes(item switch { 0 => FlowAxes.None, 1 => FlowAxes.Y, 2 => FlowAxes.Y | FlowAxes.Z, _ => FlowAxes.X | FlowAxes.Y | FlowAxes.Z });
            _busy = false;
            Rebuild();
        };
        foreach (var axis in _axes) axis.Toggled += _ =>
        {
            if (_busy) return;
            _complexity.Select(_axes.Count(a => a.ButtonPressed));
            Rebuild();
        };
        foreach (var depth in _depths) depth.ValueChanged += _ => Rebuild();
        _owner.ValueChanged += _ => { if (_sourcePending) Rebuild(); else UpdateConfiguration(); };
        _sampling.ValueChanged += _ => UpdateConfiguration();
        _plane.ItemSelected += _ => UpdateConfiguration();
        _display.ItemSelected += _ => UpdateConfiguration();
        _slice.ValueChanged += _ => UpdateConfiguration();
        Show("altitude");

        void AddPlot(FlowPlot plot, Label title)
        {
            var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            plots.AddChild(panel);
            panel.AddChild(title);
            panel.AddChild(plot);
            plot.SelectProbe = cell =>
            {
                _probe = cell;
                UpdateProbe();
            };
        }
    }

    public void Show(string preset)
    {
        _busy = true;
        _fixture.Select(preset switch { "uniform" => 0, "full" or "river-fit" => 2, _ => 1 });
        _encoding.Select(preset switch { "weighted" => 1, "signed" => 2, "packed" => 4, _ => 0 });
        _plane.Select(preset switch { "altitude" or "weighted" or "full" => 1, "river-fit" => 2, _ => 0 });
        _complexity.Select(preset switch { "uniform" => 0, "altitude" => 1, "full" => 4, _ => 3 });
        SetAxes(_complexity.Selected switch { 0 => FlowAxes.None, 1 => FlowAxes.Y, _ => FlowAxes.X | FlowAxes.Y | FlowAxes.Z });
        _owner.Value = preset switch { "uniform" => 2, "altitude" or "full" => 4, _ => 6 };
        _sampling.Value = 8;
        _display.Select(1);
        _slice.Value = .5625;
        _busy = false;
        Rebuild();
    }

    public bool Verify()
    {
        Show("uniform");
        if (_field.Source.Complexity != 0 || _actual.Any(v => v != Baseline)) return false;
        Show("altitude");
        if (_field.Source.Axes != FlowAxes.Y || !_actual.AsSpan().SequenceEqual(_reference)) return false;
        for (int mask = 0; mask < 8; mask++)
        {
            _busy = true;
            SetAxes((FlowAxes)mask);
            _complexity.Select(_axes.Count(a => a.ButtonPressed));
            _busy = false;
            Rebuild();
            if (_field.Source.Axes != (FlowAxes)mask || _field.Source.RawBackingBytes < 12) return false;
        }
        Show("weighted");
        if (_field.Source.Format.Encoding != FlowEncoding.Weighted18 || _actual.AsSpan().SequenceEqual(_reference)) return false;
        var oldSource = _field.Source;
        _owner.Value = 28;
        _sampling.Value = 2;
        if (!ReferenceEquals(oldSource, _field.Source) || _field.OwnershipDepth != 28 || _field.SamplingDepth != 2) return false;
        var oldField = _field;
        _owner.Value = 0;
        if (_field.OwnershipDepth != 28 || !_status.Text.StartsWith("Invalid", StringComparison.Ordinal)) return false;
        Show("full");
        if (_field.Source.Complexity != 4 || !_actual.AsSpan().SequenceEqual(_reference) || oldField.Source != oldSource) return false;
        for (int plane = 0; plane < 3; plane++)
        {
            _plane.Select(plane);
            UpdateConfiguration();
            if (!_actual.AsSpan().SequenceEqual(_reference) || _field.ResolveOwnership(_points[_probe]).Root != Region.Root) return false;
        }
        _display.Select(2);
        UpdateConfiguration();
        if (_points.Length != 48 * 48 || !_actual.AsSpan().SequenceEqual(_reference)) return false;
        return true;
    }

    private void SetAxes(FlowAxes axes)
    {
        for (int i = 0; i < 3; i++) _axes[i].SetPressedNoSignal(((int)axes & (1 << i)) != 0);
    }

    private void Rebuild()
    {
        if (_busy) return;
        _sourcePending = true;
        bool full = _complexity.Selected == 4;
        foreach (var axis in _axes) axis.Disabled = full;
        _limit.Editable = _encoding.Selected == (int)FlowEncoding.PackedVelocity;
        int dx = (int)_depths[0].Value, dy = (int)_depths[1].Value, dz = (int)_depths[2].Value;
        var format = new FlowFormat((FlowEncoding)_encoding.Selected, _limit.Editable ? (float)_limit.Value : 0);
        int fixture = _fixture.Selected;
        var x = Axis(dx, 0, _axes[0].ButtonPressed && !full);
        var y = Axis(dy, 1, _axes[1].ButtonPressed && !full);
        var z = Axis(dz, 2, _axes[2].ButtonPressed && !full);
        var data = full ? new Velocity[1 << (dx + dy + dz)] : [];
        for (int iz = 0; full && iz < (1 << dz); iz++)
        for (int iy = 0; iy < (1 << dy); iy++)
        for (int ix = 0; ix < (1 << dx); ix++)
            data[(iz * (1 << dy) + iy) * (1 << dx) + ix] = Oracle(fixture, ix, iy, iz, dx, dy, dz, true, true, true);
        try
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var source = full ? FlowSource.Full(Lattice, Region, new(dx, dy, dz), data, format)
                : FlowSource.Factorized(Lattice, Region, Baseline, Samples(dx, x), Samples(dy, y), Samples(dz, z), format);
            var field = new FlowField(source, (int)_owner.Value, 30, (int)_sampling.Value);
            _buildMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            _buildBytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            _field = field;
            _sourcePending = false;
            UpdateConfiguration();
        }
        catch (ArgumentException e) { Invalid(e); }

        Velocity[] Axis(int depth, int axis, bool enabled)
        {
            var values = new Velocity[enabled ? 1 << depth : 0];
            for (int i = 0; i < values.Length; i++) values[i] = Contribution(fixture, axis, i, depth);
            return values;
        }
        static FlowAxisSamples Samples(int depth, Velocity[] values) => values.Length == 0 ? default : new(depth, values);
    }

    private void UpdateConfiguration()
    {
        if (_busy || _sourcePending) return;
        try
        {
            _field = _field.WithOwnershipDepth((int)_owner.Value).WithSamplingDepth((int)_sampling.Value);
        }
        catch (ArgumentException e) { Invalid(e); return; }
        var source = _field.Source;
        int grid = DisplaySides[_display.Selected];
        if (_grid != grid)
        {
            _grid = grid;
            _points = new DomainPoint[grid * grid];
            _reference = new Velocity[_points.Length];
            _actual = new Velocity[_points.Length];
            _probe = (grid / 2) * grid + grid / 2;
        }
        bool full = source.Complexity == 4;
        var depths = source.BackingDepths;
        var referenceDepths = full ? depths : new FlowDepths((int)_depths[0].Value, (int)_depths[1].Value, (int)_depths[2].Value);
        int plane = _plane.Selected;
        for (int row = 0; row < grid; row++)
        for (int column = 0; column < grid; column++)
            _points[row * grid + column] = Point((column + .5) / grid, (row + .5) / grid, _slice.Value, plane);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < _points.Length; i++) _actual[i] = _field.Evaluate(_points[i]);
        double sampleMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long sampleBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        double squared = 0, max = 0;
        bool coupled = _fixture.Selected == 2;
        for (int i = 0; i < _points.Length; i++)
        {
            var p = Lattice.QuantizeToCenter(_points[i], _field.SamplingDepth);
            int ix = Local(p.X, Bounds.Min.X, 256, referenceDepths.X);
            int iy = Local(p.Y, Bounds.Min.Y, 64, referenceDepths.Y);
            int iz = Local(p.Z, Bounds.Min.Z, 128, referenceDepths.Z);
            _reference[i] = Oracle(_fixture.Selected, ix, iy, iz, referenceDepths.X, referenceDepths.Y, referenceDepths.Z,
                full || coupled || source.Axes.HasFlag(FlowAxes.X), full || coupled || source.Axes.HasFlag(FlowAxes.Y), full || coupled || source.Axes.HasFlag(FlowAxes.Z));
            double e = Velocity.DistanceSquared(_reference[i], _actual[i]);
            squared += e;
            max = Math.Max(max, e);
        }
        _referenceName.Text = coupled ? "Coupled full-field reference" : "Float3 reference with the same axes";
        _status.Text = $"Complexity {source.Complexity}   |   {source.Format.Encoding}   |   {source.StoredEntries:N0} entries   |   {source.RawBackingBytes:N0} B payload   |   " +
            (full ? $"Full field {source.FullEntries:N0}" : $"Axis entries X {source.XEntries:N0}   Y {source.YEntries:N0}   Z {source.ZEntries:N0}");
        _measure.Text = $"Build {_buildMs:F3} ms / {_buildBytes:N0} B allocated   |   {grid * grid} samples {sampleMs:F3} ms / {sampleBytes:N0} B   |   " +
            $"Vector error RMS {Math.Sqrt(squared / _actual.Length):F4}, max {Math.Sqrt(max):F4} units/s";
        _referencePlot.Set(_reference, grid, plane, _field.OwnershipDepth);
        _actualPlot.Set(_actual, grid, plane, _field.OwnershipDepth);
        UpdateProbe();

        static int Local(double v, double min, double extent, int depth) => (int)((v - min) / extent * (1 << depth));
    }

    private void Invalid(ArgumentException e) =>
        _status.Text = $"Invalid configuration ({e.ParamName}). Showing the last valid field.";

    private void UpdateProbe()
    {
        var p = Lattice.QuantizeToCenter(_points[_probe], _field.SamplingDepth);
        var sample = _field.Source.Inspect(p);
        var owner = _field.ResolveOwnership(p);
        _inspect.Text = $"Owner d{owner.Depth} ({owner.Local.X}, {owner.Local.Y}, {owner.Local.Z})   |   " +
            $"Indices ({sample.Index.X}, {sample.Index.Y}, {sample.Index.Z})   |   Velocity {Display(sample.Velocity)}\n" +
            (_field.Source.Complexity == 4 ? $"Reference {Display(_reference[_probe])}" :
                $"Base {Display(sample.Baseline)}    X {Display(sample.X)}    Y {Display(sample.Y)}    Z {Display(sample.Z)}");
        _referencePlot.Highlight = _actualPlot.Highlight = _probe;
        _referencePlot.QueueRedraw();
        _actualPlot.QueueRedraw();
        static string Display(Velocity v) => $"({v.X:F2}, {v.Y:F2}, {v.Z:F2})";
    }

    private static Velocity Contribution(int fixture, int axis, int index, int depth)
    {
        if (fixture == 0) return default;
        float t = (index + .5f) / (1 << depth);
        return axis switch
        {
            0 => new(0, 1.4f * MathF.Cos(6.28f * t), 5 * (t - .5f)),
            1 => new(13 - 29 * t, MathF.Sin(6.28f * t), t * 4 - 2),
            _ => new(3 * MathF.Sin(6.28f * t), 3 * (t - .5f), 5 * MathF.Cos(6.28f * t))
        };
    }

    private static Velocity Oracle(int fixture, int ix, int iy, int iz, int dx, int dy, int dz, bool x, bool y, bool z)
    {
        var a = x ? Contribution(fixture, 0, ix, dx) : default;
        var b = y ? Contribution(fixture, 1, iy, dy) : default;
        var c = z ? Contribution(fixture, 2, iz, dz) : default;
        if (fixture == 2)
        {
            float px = (ix + .5f) / (1 << dx), py = (iy + .5f) / (1 << dy), pz = (iz + .5f) / (1 << dz);
            float route = .5f + .25f * MathF.Sin(6.28f * pz);
            float channel = Math.Max(0, 1 - Math.Abs(px - route) * 7);
            b += new Velocity(3 * channel * MathF.Cos(6.28f * pz), -12 * channel * py * pz, 9 * channel * (1 - py));
        }
        return new((float)((double)Baseline.X + a.X + b.X + c.X),
            (float)((double)Baseline.Y + a.Y + b.Y + c.Y), (float)((double)Baseline.Z + a.Z + b.Z + c.Z));
    }

    private static DomainPoint Point(double s, double t, double fixedAxis, int plane) => plane switch
    {
        0 => new(-256 + s * 256, fixedAxis * 64, t * 128),
        1 => new(-256 + s * 256, (1 - t) * 64, fixedAxis * 128),
        _ => new(-256 + fixedAxis * 256, (1 - t) * 64, s * 128)
    };

    private static HBoxContainer Row(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        page.AddChild(row);
        return row;
    }

    private static void Add(HBoxContainer row, string label, Control control)
    {
        var group = new VBoxContainer();
        row.AddChild(group);
        group.AddChild(new Label { Text = label });
        group.AddChild(control);
    }

    private static OptionButton Options(params string[] labels)
    {
        var option = new OptionButton();
        foreach (string label in labels) option.AddItem(label);
        return option;
    }

    private static SpinBox Depth(int max, int value, int min = 0) => new() { MinValue = min, MaxValue = max, Step = 1, Value = value };

    internal sealed partial class FlowPlot : Control
    {
        private static readonly Color Low = new("#15233c"), High = new("#197f80"), Ink = new("#dff8ff");
        private Velocity[] _data = [];
        private Color[]? _tint;
        private int _grid, _plane, _ownershipDepth;
        public Action<int>? SelectProbe { get; set; }
        public int Highlight { get; set; }

        public FlowPlot()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(220, 270);
        }

        public void Set(Velocity[] data, int grid, int plane, int ownershipDepth, Color[]? tint = null)
        {
            _data = data;
            _grid = grid;
            _plane = plane;
            _ownershipDepth = ownershipDepth;
            _tint = tint;
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse) return;
            var area = Graph();
            if (!area.HasPoint(mouse.Position)) return;
            var relative = (mouse.Position - area.Position) / area.Size * _grid;
            SelectProbe?.Invoke((int)relative.Y * _grid + (int)relative.X);
        }

        public override void _Draw()
        {
            if (_data.Length == 0) return;
            var area = Graph();
            var cell = area.Size / _grid;
            for (int i = 0; i < _data.Length; i++)
            {
                var v = _data[i];
                var offset = area.Position + new Vector2(i % _grid, i / _grid) * cell;
                var color = Low.Lerp(High, Math.Clamp(v.Length() / 19, 0, 1));
                if (_tint is not null) color = color.Lerp(_tint[i], _tint[i].A) with { A = 1 };
                DrawRect(new Rect2(offset, cell + Vector2.One), color);
            }
            const int maxVisibleOwnershipDepth = 4;
            if (_ownershipDepth <= maxVisibleOwnershipDepth)
            {
                int side = 1 << _ownershipDepth;
                var gridColor = Ink with { A = .26f };
                for (int i = 1; i < side; i++)
                {
                    var mark = area.Position + area.Size * ((float)i / side);
                    DrawLine(new(mark.X, area.Position.Y), new(mark.X, area.End.Y), gridColor);
                    DrawLine(new(area.Position.X, mark.Y), new(area.End.X, mark.Y), gridColor);
                }
            }
            for (int row = 0; row < _grid; row += 2)
            for (int col = 0; col < _grid; col += 2)
            {
                var v = _data[row * _grid + col];
                var center = area.Position + new Vector2(col + .5f, row + .5f) * cell;
                var direction = _plane switch { 0 => new Vector2(v.X, v.Z), 1 => new Vector2(v.X, -v.Y), _ => new Vector2(v.Z, -v.Y) };
                float outside = _plane switch { 0 => v.Y, 1 => v.Z, _ => v.X };
                if (Math.Abs(outside) > .2f) DrawCircle(center, Math.Min(4, 1 + Math.Abs(outside) * .22f), Ink with { A = .48f }, false, 1, true);
                if (direction.LengthSquared() < .005) continue;
                var unit = direction.Normalized();
                var tip = center + unit * Math.Min(Math.Min(cell.X, cell.Y) * .9f, direction.Length() * 1.5f);
                DrawLine(center, tip, Ink, 1.3f, true);
                if (direction.LengthSquared() > .7f)
                {
                    DrawLine(tip, tip - unit.Rotated(.5f) * 3.5f, Ink, 1.2f, true);
                    DrawLine(tip, tip - unit.Rotated(-.5f) * 3.5f, Ink, 1.2f, true);
                }
            }
            var selected = area.Position + new Vector2(Highlight % _grid, Highlight / _grid) * cell;
            DrawRect(new Rect2(selected, cell), new Color("#ffd78c"), false, 2);
            var font = GetThemeDefaultFont();
            DrawString(font, new(9, 22), _plane == 0 ? "+Z" : "+Y", fontSize: 13, modulate: Ink);
            DrawString(font, new(area.End.X - 30, area.End.Y + 20), _plane == 2 ? "+Z" : "+X", fontSize: 13, modulate: Ink);
            if (_ownershipDepth > maxVisibleOwnershipDepth)
                DrawString(font, new(area.Position.X, area.End.Y + 20), $"Ownership d{_ownershipDepth} · grid hidden at this scale", fontSize: 13, modulate: Ink);
        }

        private Rect2 Graph() => new(new Vector2(36, 7), new Vector2(Math.Max(1, Size.X - 42), Math.Max(1, Size.Y - 34)));
    }
}
