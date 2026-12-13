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
    private readonly OptionButton _scene = Choices(["Opening", "Finite wall", "Enclosure", "Unavailable", "Roof and floor", "Blocked route", "Courtyard"], 0);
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
    private readonly SpinBox _rate = Spin(0, 8, 1, .25);
    private readonly Button _stage = new() { Text = "Stage open" }, _publish = new() { Text = "Publish" }, _play = new() { Text = "Play" };
    private readonly Label _metrics = new(), _context = new(), _probeText = new();
    private readonly ShelterPlot _base = new(), _influenced = new();
    private readonly ShelterPlot _corrected = new();
    private readonly CheckButton _steering = new() { Text = "Local correction" }, _vertical = new() { Text = "Vertical" };
    private readonly SpinBox _directionDepth = Spin(0, 9, 8, 1), _radius = Spin(1, 64, 24, 1), _offset = Spin(1, 32, 8, 1), _strength = Spin(0, 1, .65, .05);
    private readonly OptionButton _directionProcessing = Choices(["Direct", "Single evidence", "Single correction", "Single final", "Per-cell evidence", "Per-cell final"], 1);
    private readonly CheckButton _mixedHeights = new() { Text = "Mixed heights" };
    private readonly Label _directionMetrics = new();
    private readonly HBoxContainer _directionControls;
    private readonly VBoxContainer _correctionPanel;
    private OccupancyWorld _world = null!;
    private OccupancyView _closed, _current, _held;
    private WindField _field;
    private WindShelter? _shelter;
    private WindShelterLayer? _layer;
    private WindDirectional? _directional;
    private WindDirectionalRegion? _directionRegion;
    private WindRefreshCadence _cadence = new(.1);
    private WindShelterWork _work;
    private WindDirectionalWork _directionWork;
    private DomainPoint[] _baseParticles = [], _particles = [];
    private DomainPoint[] _correctedParticles = [];
    private DomainPoint _probe = new(40, 2.5, 32);
    private bool _isOpen, _staged, _playing;
    private double _elapsed, _pending, _drawPending, _particleMs, _prepareMs, _sampleTime, _geometryTime;
    private double _directionMs;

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
        Add(row, "Rate", _rate);
        row.AddChild(_play); row.AddChild(_stage); row.AddChild(_publish); row.AddChild(_steering);
        _directionControls = Row(page);
        Add(_directionControls, "Correction depth", _directionDepth); Add(_directionControls, "Radius", _radius);
        Add(_directionControls, "Offset", _offset); Add(_directionControls, "Strength", _strength);
        Add(_directionControls, "Preparation", _directionProcessing); _directionControls.AddChild(_vertical);
        _directionControls.AddChild(_mixedHeights);
        page.AddChild(_context); page.AddChild(_metrics); page.AddChild(_directionMetrics); page.AddChild(_probeText);
        row = Row(page);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        Panel(row, "Base wind", _base);
        Panel(row, "Upstream shelter", _influenced);
        _correctionPanel = Panel(row, "Local directional correction", _corrected);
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

        _base.Pick = _influenced.Pick = _corrected.Pick = location => { _probe = location; Redraw(); };
        _scene.ItemSelected += _ => { RebuildGeometry(); if (_source.Selected == 2) SetSource(); Redraw(); };
        _source.ItemSelected += _ => { SetSource(); Redraw(); };
        _backing.ItemSelected += _ => { SetSource(); Redraw(); };
        _angle.ValueChanged += _ => { SetSource(); Redraw(); };
        _speed.ValueChanged += _ => { SetSource(); Redraw(); };
        _depth.ValueChanged += value => { _field = _field.WithEvaluationDepth((int)value); Invalidate(); Redraw(); };
        foreach (var spin in new[] { _shelterDepth, _inspection, _distance, _multiplier }) spin.ValueChanged += _ => { Invalidate(); Redraw(); };
        _falloff.ItemSelected += _ => { _layer = null; Invalidate(); Redraw(); };
        _processing.ItemSelected += _ => { _layer = null; Redraw(); };
        _height.ValueChanged += _ => { if (!_mixedHeights.ButtonPressed) ResetParticles(); Redraw(); };
        _density.ItemSelected += _ => Redraw();
        _population.ItemSelected += _ => { ResetParticles(); Redraw(); };
        _time.ValueChanged += value =>
        {
            _elapsed = _geometryTime = value;
            _held = _current;
            _cadence.Select(value, true);
            Invalidate();
            Redraw();
        };
        _refresh.ItemSelected += _ => { _held = _current; _geometryTime = _elapsed; _cadence.Select(_elapsed, true); Invalidate(); Redraw(); };
        _stage.Pressed += StageDoor;
        _publish.Pressed += PublishDoor;
        _play.Pressed += () => { _playing = !_playing; _play.Text = _playing ? "Pause" : "Play"; };
        _steering.Toggled += _ => { ResetParticles(); Redraw(); };
        _vertical.Toggled += _ => { _directional = null; Redraw(); };
        _mixedHeights.Toggled += _ => { ResetParticles(); Redraw(); };
        foreach (var spin in new[] { _directionDepth, _radius, _offset, _strength })
            spin.ValueChanged += _ => { _directional = null; Redraw(); };
        _directionProcessing.ItemSelected += _ => { _directionRegion = null; Redraw(); };
        SetSource(); RebuildGeometry(); ResetParticles(); Redraw();
    }

    public void Frame(double seconds)
    {
        if (!_playing) return;
        _pending += seconds;
        if (_pending >= 1.0 / 60)
        {
            double step = Math.Min(_pending, .075) * _rate.Value;
            if (step > 0) Advance(step);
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

    public void ShowDirectional(string preset)
    {
        _steering.SetPressedNoSignal(true);
        _vertical.SetPressedNoSignal(preset == "vertical");
        _scene.Select(preset switch { "vertical" => 4, "blocked" => 5, "opening" or "held" => 0, "unavailable" => 3, _ => 1 });
        _height.SetValueNoSignal(preset == "vertical" ? 6.5 : 2.5);
        _probe = new(preset == "unavailable" ? 20.5 : 40.5, _height.Value,
            preset is "opening" or "blocked" or "held" or "unavailable" ? 23.5 : 13.5);
        _population.Select(1);
        _density.Select(1);
        _refresh.Select(0);
        RebuildGeometry();
        if (preset is "opening" or "held") { StageDoor(); PublishDoor(); }
        if (preset == "held") { _held = _closed; _refresh.Select(1); Invalidate(); }
        ResetParticles();
        for (int i = 0; i < 8; i++) Advance(1d / 60);
        _time.SetValueNoSignal(_elapsed);
        Redraw();
    }

    public bool VerifyDirectional()
    {
        ShowDirectional("opening");
        var opened = Directional(Active()).Sample(_probe, _elapsed);
        bool history = _directionRegion is { PreparedCount: > 0 } && _directionWork.Hits > 0 && opened.Correction.Z < 0;
        ShowDirectional("held");
        var held = Directional(Active()).Sample(_probe, _elapsed);
        ShowDirectional("blocked");
        var blocked = Directional(Active()).Sample(_probe, _elapsed);
        ShowDirectional("vertical");
        var above = Directional(Active()).Sample(_probe, _elapsed);
        return history && held.Correction.Z == 0 && blocked.Correction.Z == 0 && (blocked.Blocked & WindCandidate.Right) != 0 && above.Correction.Y < 0;
    }

    public void ShowIntegrated(string preset)
    {
        _steering.SetPressedNoSignal(true);
        _vertical.SetPressedNoSignal(true);
        _mixedHeights.SetPressedNoSignal(preset == "mixed");
        _scene.Select(6);
        _source.Select(2);
        _backing.Select(0);
        _directionProcessing.Select(preset == "single" ? 1 : 5);
        _depth.SetValueNoSignal(6);
        _height.SetValueNoSignal(2.5);
        _probe = new(40.5, 2.5, 23.5);
        _population.Select(2);
        _density.Select(1);
        _refresh.Select(0);
        _elapsed = 0;
        SetSource();
        RebuildGeometry();
        if (preset == "held")
        {
            StageDoor();
            PublishDoor();
            _held = _closed;
            _refresh.Select(1);
            Invalidate();
        }
        ResetParticles();
        for (int i = 0; i < 8; i++) Advance(1d / 60);
        _time.SetValueNoSignal(_elapsed);
        Redraw();
    }

    public bool VerifyIntegrated()
    {
        ShowIntegrated("single");
        bool misses = _directionWork.DirectionMismatches > 0;
        ShowIntegrated("mixed");
        var model = Directional(Active());
        var position = _probe with { Y = _height.Value };
        return misses && _directionRegion is { DirectionBinding: WindDirectionBinding.PerCell, PreparedCount: > 0 } &&
            _directionWork.FinalHits > 0 && _directionWork.CoverageMismatches == 0 &&
            _directionRegion.SampleVelocity(model, position, _elapsed) == model.SampleVelocity(position, _elapsed);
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
        {
            if (_scene.Selected == 6)
            {
                double turn = Math.Sin((x + z / 3d) * Math.Tau / size) * 1.3;
                float s = (float)Math.Sin(turn), c = (float)Math.Cos(turn);
                float magnitude = .75f + .25f * (float)Math.Sin(z * Math.Tau / size);
                values[i] = new((prevailing.X * c - prevailing.Z * s) * magnitude, (prevailing.X * s + prevailing.Z * c) * magnitude);
            }
            else values[i] = new(prevailing.X + (float)Math.Sin(x * Math.Tau / size) * 2,
                prevailing.Z + (float)Math.Cos(z * Math.Tau / size));
        }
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
        if (_scene.Selected == 4)
        {
            for (int x = 0; x < Width; x++)
            for (int z = 0; z < Width; z++) _world.StageCell(new(x, 0, z), true);
            for (int x = 30; x < 47; x++)
            for (int z = 18; z < 45; z++) _world.StageCell(new(x, 10, z), true);
        }
        if (_scene.Selected == 5)
        {
            for (int y = 0; y < 4; y++)
            {
                for (int z = 26; z < 38; z++) _world.StageCell(new(27, y, z), false);
                for (int x = 38; x < 44; x++) _world.StageCell(new(x, y, 26), true);
            }
        }
        if (_scene.Selected == 6)
        {
            for (int y = 0; y < 7; y++)
            for (int z = 11; z < 32; z++)
                if (z is < 18 or >= 22 || y < 3) _world.StageCell(new(48, y, z), true);
            for (int x = 44; x < 51; x++)
            for (int z = 11; z < 32; z++) _world.StageCell(new(x, 7, z), true);
            for (int x = 15; x < 24; x++)
            for (int y = 0; y < 5; y++) _world.StageCell(new(x, y, 46), true);
        }
        _held = _closed = _current = _world.Publish();
        _geometryTime = _elapsed;
        _isOpen = _staged = false;
        UpdateDoor();
        Invalidate();
    }

    private void StageDoor()
    {
        if (_scene.Selected is not (0 or 6) || _staged) return;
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
        _stage.Disabled = _scene.Selected is not (0 or 6) || _staged;
        _stage.Text = _isOpen ? "Stage closed" : "Stage open";
        _publish.Disabled = !_staged;
    }

    private void Invalidate()
    {
        _shelter = null;
        _directional = null;
    }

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

    private DomainBounds ParticleBounds => _mixedHeights.ButtonPressed ? new(default, new(Width, 12, Width)) :
        new(new(0, _height.Value, 0), new(Width, _height.Value + .03125, Width));

    private WindDirectional Directional(WindShelter shelter) => _directional ??= new(shelter,
        new(_radius.Value, Math.Min(_offset.Value, _radius.Value), (int)_directionDepth.Value, (int)_inspection.Value, _vertical.ButtonPressed),
        new((float)_strength.Value));

    private void ResetParticles()
    {
        _baseParticles = new DomainPoint[new[] { 0, 400, 1200, 4000 }[_population.Selected]];
        WindAdvection.Initialize(_baseParticles, ParticleBounds, 245);
        _particles = _baseParticles.ToArray();
        _correctedParticles = _baseParticles.ToArray();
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
        if (_steering.ButtonPressed)
        {
            long directionStart = Stopwatch.GetTimestamp();
            var model = Directional(shelter);
            _directionWork = default;
            WindDirectionalRegion? cache = null;
            int depth = Math.Max(3, Math.Max((int)_shelterDepth.Value, (int)_directionDepth.Value));
            if (_directionProcessing.Selected is 3 or 5) depth = Math.Max(depth, _field.EvaluationDepth);
            if (_directionProcessing.Selected > 0)
            {
                int edge = 1 << (depth - 3);
                var mode = _directionProcessing.Selected switch
                {
                    2 => WindDirectionalPreparation.Correction,
                    3 or 5 => WindDirectionalPreparation.FinalVelocity,
                    _ => WindDirectionalPreparation.Evidence
                };
                bool mixed = _mixedHeights.ButtonPressed;
                int heights = mixed ? Math.Max(1, (int)Math.Ceiling(12 / Lattice.GetCellSize(depth).Y)) : 1;
                int capacity = edge * edge * heights;
                var binding = _directionProcessing.Selected >= 4 ? WindDirectionBinding.PerCell : WindDirectionBinding.Single;
                if (_directionRegion is null || _directionRegion.Mode != mode || _directionRegion.Capacity != capacity || _directionRegion.DirectionBinding != binding)
                    _directionRegion = new(mode, capacity, binding);
                long y = mixed ? 0 : Lattice.PrepareQuantization(depth).GetCellIndices(new(0, _height.Value, 0)).Y;
                var coverage = new WindDirectionalCoverage(new(0, y, 0), edge, heights, edge);
                bool bound = binding == WindDirectionBinding.PerCell
                    ? _directionRegion.TryBind(model, coverage, depth, _sampleTime, out _directionWork)
                    : _directionRegion.TryBind(model, coverage, depth, _field.Evaluate(new(32, _height.Value, 32), _sampleTime), _sampleTime, out _directionWork);
                if (bound) cache = _directionRegion;
            }
            WindAdvection.AdvanceDirectionalTracked(_correctedParticles, model, ParticleBounds, _sampleTime, step, cache, ref _directionWork);
            _directionMs = Stopwatch.GetElapsedTime(directionStart).TotalMilliseconds;
        }
        _elapsed += step;
    }

    private void Redraw()
    {
        var shelter = Active();
        bool steer = _steering.ButtonPressed;
        _directionControls.Visible = _correctionPanel.Visible = _directionMetrics.Visible = steer;
        var directional = steer ? Directional(shelter) : null;
        double time = _refresh.Selected is 2 or 3 ? _cadence.Select(_elapsed).SampleTime : _elapsed;
        int edge = new[] { 8, 16, 24, 32 }[_density.Selected];
        var samples = new WindShelterSample[edge * edge];
        var baseWinds = new Velocity[samples.Length];
        var corrected = steer ? new WindDirectionalSample[samples.Length] : [];
        for (int z = 0, i = 0; z < edge; z++)
        for (int x = 0; x < edge; x++, i++)
        {
            var p = new DomainPoint((x + .5) * Width / edge, _height.Value, (z + .5) * Width / edge);
            samples[i] = shelter.Sample(p, time);
            baseWinds[i] = _field.Evaluate(p, _elapsed);
            if (directional is not null) corrected[i] = directional.Sample(p, time);
        }
        var slice = new PointOccupancy[Width * Width];
        for (int z = 0; z < Width; z++)
        for (int x = 0; x < Width; x++) slice[z * Width + x] = _current.GetCell(new(x, (int)_height.Value, z));
        var probe = shelter.Inspect(_probe with { Y = _height.Value }, time);
        _base.Set(slice, edge, samples, baseWinds, _baseParticles, probe, false);
        _influenced.Set(slice, edge, samples, baseWinds, _particles, probe, true);
        string stage = _staged ? " · door edit staged" : "";
        string policy = _refresh.Selected switch { 1 => "held geometry", 2 => "held wind", 3 => "held wind and geometry", _ => "exact current" };
        _context.Text = $"{policy}  ·  geometry r{_current.Revision}  ·  sampled r{shelter.Occupancy.Revision}{stage}  ·  wind age {(_elapsed - time) * 1000:F0} ms";
        _metrics.Text = $"Last step  wind {_work.WindSamples:N0}  ·  rays {_work.RayQueries:N0}  ·  hits {_work.Obstacles:N0}  ·  closest {_work.Closest:N0}  ·  misses {_work.KnownMisses:N0}  ·  unresolved {_work.Unresolved:N0}\n"
            + $"Layer  {_layer?.PreparedCount ?? 0:N0} cells  ·  {_work.Hits:N0} reused  ·  {_work.Invalidated:N0} invalidated  ·  {_work.Fallbacks:N0} fallbacks  ·  {_layer?.BackingBytes ?? 0:N0} B  ·  prep {_prepareMs:F2} / total {_particleMs:F2} ms";
        var evidence = probe.Sample.Evidence;
        string closest = evidence.ClosestDistance is { } distance ? $" · closest {distance:F2}" : "";
        string state = probe.Sample.State == WindShelterState.Queried ? $"{evidence.Proof} / {evidence.Stop}{closest}" : probe.Sample.State.ToString();
        _probeText.Text = $"Probe ({_probe.X:F1}, {_height.Value:F1}, {_probe.Z:F1})   ·   {probe.Sample.BaseVelocity.Length():F2} → {probe.Sample.Velocity.Length():F2} units/s   ·   multiplier {probe.Sample.Multiplier:F2}   ·   {state}";
        if (directional is not null)
        {
            var rays = new WindDirectionalProbe[WindDirectional.MaxDirectionalRays];
            var local = directional.Inspect(_probe with { Y = _height.Value }, time, rays, out int written);
            _corrected.Set(slice, edge, samples, baseWinds, _correctedParticles, probe, true);
            _corrected.SetCorrection(corrected, rays, written, local);
            var correction = local.Correction;
            _probeText.Text += $"\n{local.Barrier}  ·  clear {local.Clear}  ·  blocked {local.Blocked}  ·  unresolved {local.Unresolved}  ·  correction ({correction.X:F2}, {correction.Y:F2}, {correction.Z:F2})";
            _directionMetrics.Text = $"Local step  rays {_directionWork.Rays:N0}  ·  points {_directionWork.PointProbes:N0}  ·  unresolved {_directionWork.Unresolved:N0}  ·  hits {_directionWork.Hits:N0}  ·  final hits {_directionWork.FinalHits:N0}  ·  mismatches direction {_directionWork.DirectionMismatches:N0} / coverage {_directionWork.CoverageMismatches:N0}\n"
                + $"Local preparation  {_directionRegion?.PreparedCount ?? 0:N0} / {_directionRegion?.Capacity ?? 0:N0} cells  ·  {_directionRegion?.BackingBytes ?? 0:N0} B  ·  {_directionWork.Invalidated:N0} invalidated  ·  {_directionMs:F2} ms including integration";
        }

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

    private static VBoxContainer Panel(HBoxContainer row, string label, ShelterPlot plot)
    {
        var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(panel);
        panel.AddChild(new Label { Text = label });
        panel.AddChild(plot);
        return panel;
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
        private WindDirectionalProbe[] _rays = [];
        private WindDirectionalSample[] _directionSamples = [];
        private WindDirectionalSample _correction;
        private int _rayCount;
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

        public void SetCorrection(WindDirectionalSample[] samples, WindDirectionalProbe[] rays, int count, WindDirectionalSample correction)
        {
            _directionSamples = samples;
            _rays = rays;
            _rayCount = count;
            _correction = correction;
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
                var local = _directionSamples.Length == 0 ? default : _directionSamples[i];
                var wind = _directionSamples.Length > 0 ? local.Velocity : _influence ? sample.Velocity : _base[i];
                var direction = new Vector2(wind.X, wind.Z);
                float intensity = Math.Clamp(direction.Length() / 15, 0, 1);
                bool unresolved = local.Barrier == WindBarrier.Unresolved || local.Unresolved != WindCandidate.None || sample.Evidence.HasUnresolvedGeometry;
                bool influenced = local.Correction != Velocity.Zero || sample.Multiplier < 1;
                var color = _influence && unresolved ? Unknown : _influence && influenced ? Sheltered : Clear;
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
            for (int i = 0; i < _rayCount; i++)
            {
                var step = _rays[i];
                var color = step.DomainLimited ? Unknown : step.Evidence?.Proof switch { RayProof.Hit => Sheltered, RayProof.Miss => Clear, _ => Unknown };
                var a = Project(step.Ray.Origin);
                var b = Project(step.Ray.At(step.Ray.MaxParameter));
                if (a.DistanceSquaredTo(b) < 1) DrawCircle(a, 6 + i % 3 * 2, color, false, 1.5f);
                else DrawDashedLine(a, b, color, 1.6f, 5);
            }
            if (_rayCount > 0)
            {
                var correction = _correction.Correction;
                var origin = Project(_rays[0].Ray.Origin);
                Vector2 vector = new(correction.X, correction.Z);
                if (vector.LengthSquared() > 0) DrawLine(origin, origin + vector * 7, Colors.White, 2.5f, true);
                if (correction.Y != 0) DrawCircle(origin, 11, correction.Y > 0 ? Clear : Unknown, false, 2.3f);
            }
            DrawRect(plot, new Color("#384961"), false, 1);
        }

        private Vector2 Project(DomainPoint p) => Plot.Position + new Vector2((float)p.X, (float)p.Z) / Width * Plot.Size;
    }
}
