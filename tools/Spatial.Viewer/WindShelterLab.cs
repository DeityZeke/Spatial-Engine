using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Wind;
using Velocity = System.Numerics.Vector3;
using VelocityXZ = System.Numerics.Vector2;

internal sealed partial class WindShelterLab
{
    private const int Width = 64;
    private static readonly DomainLattice Lattice = new(9, 9, 9, 9);
    private static readonly Color Clear = new("#70DACA"), Sheltered = new("#FDB96F"), Unknown = new("#D2A4FA"), Solid = new("#697D9B");
    private readonly OptionButton _scene = Choices(["Opening", "Finite wall", "Enclosure", "Unavailable"], 0);
    private readonly OptionButton _source = Choices(["Constant", "Procedural", "Texture"], 0);
    private readonly OptionButton _backing = Choices(["16²", "64²", "256²"], 1);
    private readonly OptionButton _processing = Choices(["Direct", "Dense layer", "On-demand layer"], 2);
    private readonly OptionButton _falloff = Choices(["Binary", "Closest linear"], 0);
    private readonly OptionButton _refresh = Choices(["Current", "Hold geometry", "Hold wind · 10 Hz", "Hold both"], 0);
    private readonly OptionButton _density = Choices(["8²", "16²", "24²", "32²"], 2);
    private readonly OptionButton _population = Choices(["0", "400", "1,200", "4,000"], 1);
    private readonly SpinBox _angle = Spin(0, 359, 0, 1, "°"), _speed = Spin(0, 48, 11, 1);
    private readonly SpinBox _depth = Spin(0, 9, 3, 1), _shelterDepth = Spin(0, 9, 7, 1), _inspection = Spin(0, 9, 9, 1);
    private readonly SpinBox _distance = Spin(0, 128, 28, 1), _multiplier = Spin(0, 1, .18, .01), _height = Spin(0, 15, 2.5, .5);
    private readonly SpinBox _time = Spin(-10000, 10000, 0, .01);
    private readonly Button _stage = new() { Text = "Stage open" }, _publish = new() { Text = "Publish" }, _play = new() { Text = "Play" };
    private readonly Label _metrics = new(), _context = new(), _probeText = new();
    private readonly ShelterPlot _base = new(), _influenced = new();
    private OccupancyWorld _world = null!;
    private OccupancyView _closed, _current, _held;
    private WindField _field;
    private WindShelter? _shelter;
    private WindShelterLayer? _layer;
    private WindRefreshCadence _cadence = new(.1);
    private WindShelterWork _work;
    private DomainPoint[] _baseParticles = [], _particles = [];
    private DomainPoint _probe = new(40, 2.5, 32);
    private bool _isOpen, _staged, _playing;
    private double _elapsed, _pending, _drawPending, _particleMs, _prepareMs, _sampleTime, _geometryTime;

    public WindShelterLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 7);
        var row = Row(page);
        Add(row, "Geometry", _scene); Add(row, "Source", _source); Add(row, "Texture", _backing); Add(row, "Direction", _angle); Add(row, "Speed", _speed);
        Add(row, "Slice Y", _height); Add(row, "Display", _density); Add(row, "Particles", _population);
        row = Row(page);
        Add(row, "Wind depth", _depth); Add(row, "Shelter depth", _shelterDepth); Add(row, "Inspection depth", _inspection);
        Add(row, "Distance", _distance); Add(row, "Attenuation", _falloff); Add(row, "Retained fraction", _multiplier);
        row = Row(page);
        Add(row, "Processing", _processing); Add(row, "Refresh", _refresh); Add(row, "Time (s)", _time);
        row.AddChild(_play); row.AddChild(_stage); row.AddChild(_publish);
        page.AddChild(_context); page.AddChild(_metrics); page.AddChild(_probeText);
        row = Row(page);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        Panel(row, "Base wind", _base);
        Panel(row, "Occupancy-influenced wind", _influenced);
        var legend = new HBoxContainer();
        page.AddChild(legend);
        foreach (var (label, color) in new[] { ("Unsheltered", Clear), ("Sheltered", Sheltered), ("Unresolved", Unknown), ("Solid", Solid) })
        {
            var item = new Label { Text = $"● {label}    " };
            item.AddThemeColorOverride("font_color", color);
            legend.AddChild(item);
        }
        legend.AddChild(new Label { Text = "Arrow length and brightness show speed  ·  click a sample to inspect upstream geometry" });
        page.AddChild(new Label { Text = "Tracer particles wrap at the edges and can pass through solids. X right, Z down." });

        _base.Pick = _influenced.Pick = location => { _probe = location; Redraw(); };
        _scene.ItemSelected += _ => { RebuildGeometry(); Redraw(); };
        _source.ItemSelected += _ => { SetSource(); Redraw(); };
        _backing.ItemSelected += _ => { SetSource(); Redraw(); };
        _angle.ValueChanged += _ => { SetSource(); Redraw(); };
        _speed.ValueChanged += _ => { SetSource(); Redraw(); };
        _depth.ValueChanged += value => { _field = _field.WithEvaluationDepth((int)value); Invalidate(); Redraw(); };
        foreach (var spin in new[] { _shelterDepth, _inspection, _distance, _multiplier }) spin.ValueChanged += _ => { Invalidate(); Redraw(); };
        _falloff.ItemSelected += _ => { _layer = null; Invalidate(); Redraw(); };
        _processing.ItemSelected += _ => { _layer = null; Redraw(); };
        _height.ValueChanged += _ => { ResetParticles(); Redraw(); };
        _density.ItemSelected += _ => Redraw();
        _population.ItemSelected += _ => { ResetParticles(); Redraw(); };
        _time.ValueChanged += value => { _elapsed = value; _cadence.Select(value, true); Redraw(); };
        _refresh.ItemSelected += _ => { _held = _current; _geometryTime = _elapsed; _cadence.Select(_elapsed, true); Invalidate(); Redraw(); };
        _stage.Pressed += StageDoor;
        _publish.Pressed += PublishDoor;
        _play.Pressed += () => { _playing = !_playing; _play.Text = _playing ? "Pause" : "Play"; };
        SetSource(); RebuildGeometry(); ResetParticles(); Redraw();
    }

    public void Frame(double seconds)
    {
        if (!_playing) return;
        _pending += seconds;
        if (_pending >= 1.0 / 60)
        {
            Advance(Math.Min(_pending, .075));
            _pending = 0;
        }
        _drawPending += seconds;
        if (_drawPending >= .08)
        {
            _drawPending = 0;
            _time.SetValueNoSignal(_elapsed);
            Redraw();
        }
    }

    public void Show(string preset)
    {
        _scene.Select(preset == "unavailable" ? 3 : 0);
        RebuildGeometry();
        if (preset == "open" || preset == "held") { StageDoor(); PublishDoor(); }
        if (preset == "held") { _held = _closed; _refresh.Select(1); Invalidate(); }
        if (preset == "above") _height.Value = 10.5;
        if (preset == "closed") { _falloff.Select(1); _layer = null; Invalidate(); }
        if (preset == "unavailable") { _probe = new(24, 2.5, 30); _falloff.Select(1); _layer = null; Invalidate(); }
        _population.Select(2);
        ResetParticles();
        for (int i = 0; i < 8; i++) Advance(1d / 60);
        _time.SetValueNoSignal(_elapsed);
        Redraw();
    }

    public bool Verify()
    {
        var probe = _probe with { Y = _height.Value };
        var source = _field.Source;
        bool closed = Active().Sample(probe, 0).Evidence.HasObstacle;
        StageDoor();
        bool staged = Active().Sample(probe, 0).Evidence.HasObstacle && _world.Acquire().SharesPublicationWith(_closed);
        PublishDoor();
        bool open = !Active().Sample(probe, 0).Evidence.HasObstacle && ReferenceEquals(source, _field.Source);
        _held = _closed;
        _refresh.Select(1);
        Invalidate();
        bool old = Active().Sample(probe, 0).Evidence.HasObstacle;
        Advance(1d / 60);
        bool prepared = _layer is { PreparedCount: > 0 } && _work.RayQueries > 0;
        _refresh.Select(0);
        Invalidate();
        Redraw();
        return closed && staged && open && old && prepared;
    }

    private void SetSource()
    {
        double angle = _angle.Value * Math.PI / 180;
        var prevailing = new Velocity((float)(_speed.Value * Math.Cos(angle)), 0, (float)(_speed.Value * Math.Sin(angle)));
        _backing.Disabled = _source.Selected != 2;
        WindSource selected = _source.Selected switch
        {
            1 => WindSource.Procedural(new(prevailing, new(2, .25f, 1), .025, .75, 7)),
            2 => Texture(prevailing),
            _ => WindSource.Constant(prevailing)
        };
        _field = new(Lattice, selected, (int)_depth.Value);
        Invalidate();
    }

    private WindSource Texture(Velocity prevailing)
    {
        int size = 16 << (_backing.Selected * 2);
        var values = new VelocityXZ[size * size];
        for (int z = 0, i = 0; z < size; z++)
        for (int x = 0; x < size; x++, i++)
            values[i] = new(prevailing.X + (float)Math.Sin(x * Math.Tau / size) * 2,
                prevailing.Z + (float)Math.Cos(z * Math.Tau / size));
        return WindSource.FromTexture(new(size, size, values), new(Width, Width, new(3, -2)), WindInterpolation.Bilinear);
    }

    private void RebuildGeometry()
    {
        _world = new(Lattice, OccupancyProfile.Uniform);
        for (int y = 0; y < 8; y++)
        for (int z = 9; z < 55; z++)
        {
            _world.StageCell(new(27, y, z), true);
            if (_scene.Selected != 2) continue;
            _world.StageCell(new(48, y, z), true);
        }
        if (_scene.Selected == 2)
        {
            for (int y = 0; y < 8; y++)
            for (int x = 28; x < 48; x++)
            {
                _world.StageCell(new(x, y, 9), true);
                _world.StageCell(new(x, y, 54), true);
            }
        }
        if (_scene.Selected == 3)
        {
            for (int z = 12; z < 52; z += 4)
                _world.StageRegion(Lattice.ResolveFinest(new(8, 0, z), 7), OccupancyAuthority.Unavailable);
        }
        _held = _closed = _current = _world.Publish();
        _geometryTime = _elapsed;
        _isOpen = _staged = false;
        UpdateDoor();
        Invalidate();
    }

    private void StageDoor()
    {
        if (_scene.Selected != 0 || _staged) return;
        for (int y = 0; y < 4; y++)
        for (int z = 26; z < 38; z++) _world.StageCell(new(27, y, z), _isOpen);
        _staged = true;
        UpdateDoor();
        Redraw();
    }

    private void PublishDoor()
    {
        if (!_staged) return;
        _current = _world.Publish();
        _isOpen = !_isOpen;
        _staged = false;
        UpdateDoor();
        Invalidate();
        Redraw();
    }

    private void UpdateDoor()
    {
        _stage.Disabled = _scene.Selected != 0 || _staged;
        _stage.Text = _isOpen ? "Stage closed" : "Stage open";
        _publish.Disabled = !_staged;
    }

    private void Invalidate() => _shelter = null;

    private WindShelter Active()
    {
        bool holdGeometry = _refresh.Selected is 1 or 3;
        if (holdGeometry && _elapsed - _geometryTime >= .5)
        {
            _geometryTime = _elapsed;
            _held = _current;
            Invalidate();
        }
        return _shelter ??= new(_field, holdGeometry ? _held : _current,
            new(_distance.Value, (int)_shelterDepth.Value, (int)_inspection.Value, _falloff.Selected == 0 ? RayQuery.Any : RayQuery.Closest),
            new((float)_multiplier.Value, (WindShelterFalloff)_falloff.Selected));
    }

    private DomainBounds ParticleBounds => new(new(0, _height.Value, 0), new(Width, _height.Value + .03125, Width));

    private void ResetParticles()
    {
        _baseParticles = new DomainPoint[new[] { 0, 400, 1200, 4000 }[_population.Selected]];
        WindAdvection.Initialize(_baseParticles, ParticleBounds, 245);
        _particles = _baseParticles.ToArray();
    }

    private void Advance(double step)
    {
        var shelter = Active();
        _sampleTime = _refresh.Selected is 2 or 3 ? _cadence.Select(_elapsed).SampleTime : _elapsed;
        WindShelterLayer? selected = null;
        _work = default;
        long start = Stopwatch.GetTimestamp();
        if (_processing.Selected != 0 && _shelterDepth.Value >= 3)
        {
            int edge = 1 << ((int)_shelterDepth.Value - 3);
            var mode = _processing.Selected == 1 ? WindShelterPreparation.Dense : WindShelterPreparation.OnDemand;
            if (_layer is null || _layer.Capacity != edge * edge || _layer.Query != shelter.Geometry.Query)
                _layer = new(mode, shelter.Geometry.Query, edge * edge);
            var reference = _field.Evaluate(new(32, _height.Value, 32), _sampleTime);
            if (_layer.TryPrepare(shelter, new(0, 0, 0, 0, edge, edge), _height.Value, reference, out _work)) selected = _layer;
        }
        long prepared = Stopwatch.GetTimestamp();
        WindAdvection.Advance(_baseParticles, _field, ParticleBounds, _elapsed, step, WindSampling.Discrete);
        WindAdvection.AdvanceShelteredTracked(_particles, shelter, ParticleBounds, _sampleTime, step, selected, ref _work);
        _prepareMs = Stopwatch.GetElapsedTime(start, prepared).TotalMilliseconds;
        _particleMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _elapsed += step;
    }

    private void Redraw()
    {
        var shelter = Active();
        double time = _refresh.Selected is 2 or 3 ? _cadence.Select(_elapsed).SampleTime : _elapsed;
        int edge = new[] { 8, 16, 24, 32 }[_density.Selected];
        var samples = new WindShelterSample[edge * edge];
        var baseWinds = new Velocity[samples.Length];
        for (int z = 0, i = 0; z < edge; z++)
        for (int x = 0; x < edge; x++, i++)
        {
            var p = new DomainPoint((x + .5) * Width / edge, _height.Value, (z + .5) * Width / edge);
            samples[i] = shelter.Sample(p, time);
            baseWinds[i] = _field.Evaluate(p, _elapsed);
        }
        var slice = new PointOccupancy[Width * Width];
        for (int z = 0; z < Width; z++)
        for (int x = 0; x < Width; x++) slice[z * Width + x] = _current.GetCell(new(x, (int)_height.Value, z));
        var probe = shelter.Inspect(_probe with { Y = _height.Value }, time);
        _base.Set(slice, edge, samples, baseWinds, _baseParticles, probe, false);
        _influenced.Set(slice, edge, samples, baseWinds, _particles, probe, true);
        string stage = _staged ? " · door edit staged" : "";
        _context.Text = $"Published geometry r{_current.Revision}  ·  sampled r{shelter.Occupancy.Revision}{stage}  ·  wind age {(_elapsed - time) * 1000:F0} ms  ·  horizontal attenuation";
        _metrics.Text = $"Last step  wind {_work.WindSamples:N0}  ·  rays {_work.RayQueries:N0}  ·  hits {_work.Obstacles:N0}  ·  closest {_work.Closest:N0}  ·  misses {_work.KnownMisses:N0}  ·  unresolved {_work.Unresolved:N0}\n"
            + $"Layer  {_layer?.PreparedCount ?? 0:N0} cells  ·  {_work.Hits:N0} reused  ·  {_work.Invalidated:N0} invalidated  ·  {_work.Fallbacks:N0} fallbacks  ·  {_layer?.BackingBytes ?? 0:N0} B  ·  prep {_prepareMs:F2} / total {_particleMs:F2} ms";
        var evidence = probe.Sample.Evidence;
        string closest = evidence.ClosestDistance is { } distance ? $" · closest {distance:F2}" : "";
        string state = probe.Sample.State == WindShelterState.Queried ? $"{evidence.Proof} / {evidence.Stop}{closest}" : probe.Sample.State.ToString();
        _probeText.Text = $"Probe ({_probe.X:F1}, {_height.Value:F1}, {_probe.Z:F1})   ·   {probe.Sample.BaseVelocity.Length():F2} → {probe.Sample.Velocity.Length():F2} units/s   ·   multiplier {probe.Sample.Multiplier:F2}   ·   {state}";
    }

    private static HBoxContainer Row(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        page.AddChild(row);
        return row;
    }

    private static void Add(HBoxContainer row, string label, Control control)
    {
        row.AddChild(new Label { Text = label });
        row.AddChild(control);
    }

    private static void Panel(HBoxContainer row, string label, ShelterPlot plot)
    {
        var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(panel);
        panel.AddChild(new Label { Text = label });
        panel.AddChild(plot);
    }

    private static OptionButton Choices(string[] values, int selected)
    {
        var control = new OptionButton();
        foreach (string value in values) control.AddItem(value);
        control.Select(selected);
        return control;
    }

    private static SpinBox Spin(double min, double max, double value, double step, string suffix = "") =>
        new() { MinValue = min, MaxValue = max, Step = step, Value = value, Suffix = suffix };

    private sealed partial class ShelterPlot : Control
    {
        private PointOccupancy[] _slice = [];
        private WindShelterSample[] _samples = [];
        private Velocity[] _base = [];
        private DomainPoint[] _particles = [];
        private WindShelterInspection _probe;
        private int _edge;
        private bool _influence;
        public Action<DomainPoint>? Pick { get; set; }
        private Rect2 Plot => new(new(8, 4), new(Math.Max(1, Size.X - 16), Math.Max(1, Size.Y - 8)));

        public ShelterPlot()
        {
            CustomMinimumSize = new(320, 300);
            SizeFlagsVertical = SizeFlags.ExpandFill;
            ClipContents = true;
        }

        public void Set(PointOccupancy[] slice, int edge, WindShelterSample[] samples, Velocity[] baseWinds,
            DomainPoint[] particles, WindShelterInspection probe, bool influence)
        {
            _slice = slice; _edge = edge; _samples = samples; _base = baseWinds;
            _particles = particles; _probe = probe; _influence = influence;
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent input)
        {
            if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click || !Plot.HasPoint(click.Position)) return;
            var uv = (click.Position - Plot.Position) / Plot.Size;
            Pick?.Invoke(new(uv.X * Width, 0, uv.Y * Width));
        }

        public override void _Draw()
        {
            if (_edge == 0) return;
            var plot = Plot;
            DrawRect(plot, new Color("#162034"));
            var cellSize = plot.Size / Width;
            for (int j = 0; j < _slice.Length; j++)
            {
                if (_slice[j] == PointOccupancy.Empty) continue;
                var color = _slice[j] == PointOccupancy.Occupied ? Solid : Unknown.Darkened(.62f);
                DrawRect(new Rect2(plot.Position + new Vector2(j % Width, j / Width) * cellSize, cellSize + new Vector2(.25f, .25f)), color);
            }
            var spacing = plot.Size / _edge;
            float length = Math.Min(spacing.X, spacing.Y);
            for (int i = 0; i < _samples.Length; i++)
            {
                var sample = _samples[i];
                var wind = _influence ? sample.Velocity : _base[i];
                var direction = new Vector2(wind.X, wind.Z);
                float intensity = Math.Clamp(direction.Length() / 15, 0, 1);
                var color = _influence && sample.Evidence.HasUnresolvedGeometry ? Unknown : _influence && sample.Multiplier < 1 ? Sheltered : Clear;
                Vector2 center = plot.Position + spacing * new Vector2(i % _edge + .5f, i / _edge + .5f);
                var unit = direction.Normalized();
                var tip = center + unit * length * intensity * .55f;
                color = color.Darkened(.35f * (1 - intensity));
                if (intensity < .02f) DrawCircle(center, 1.5f, color);
                else
                {
                    DrawLine(center - unit * length * intensity * .35f, tip, color, 1.4f, true);
                    var heel = tip - unit * 3;
                    var across = unit.Orthogonal() * 2;
                    DrawLine(heel + across, tip, color, 1.2f, true);
                    DrawLine(heel - across, tip, color, 1.2f, true);
                }
            }
            foreach (var p in _particles) DrawCircle(Project(p), 1.35f, new Color(.94f, .97f, 1, .48f));
            if (_probe.DomainRay is { } ray)
            {
                var origin = Project(ray.Origin);
                if (_influence)
                {
                    DrawDashedLine(origin, Project(ray.At(ray.MaxParameter)), Colors.White, 1.2f, 6);
                    if (_probe.Occupancy?.Candidate is { } hit)
                        DrawCircle(Project(ray.At(hit.Interval.Enter)), 5, _probe.Sample.Evidence.ClosestDistance.HasValue ? Sheltered : Unknown, false, 2);
                }
                DrawCircle(origin, 5, Colors.White, false, 1.8f);
            }
            DrawRect(plot, new Color("#384961"), false, 1);
        }

        private Vector2 Project(DomainPoint p) => Plot.Position + new Vector2((float)p.X, (float)p.Z) / Width * Plot.Size;
    }
}
