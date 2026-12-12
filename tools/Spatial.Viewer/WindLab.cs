using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Wind;
using WindVector = System.Numerics.Vector3;
using WindPair = System.Numerics.Vector2;

internal sealed partial class WindLab
{
    private const int Edge = 256;
    private static readonly GridPoint Root = new(-1, 0, -1);
    private static readonly DomainLattice Lattice = new(30, 8, 4, 8);
    private static readonly DomainBounds ParticleBounds = new(new(-Edge, 0, -Edge), new(0, 16, 0));
    private static readonly int[] TextureSizes = [64, 128, 256, 512];
    private static readonly int[] DisplaySizes = [8, 16, 32, 64];
    private static readonly int[] PopulationSizes = [0, 1000, 5000, 20000];
    private static readonly int[] Rates = [10, 30, 60];
    private readonly OptionButton _source = Options(["Constant", "Procedural", "Texture"], 2);
    private readonly OptionButton _matrix = Options(["64²", "128²", "256²", "512²"], 2);
    private readonly OptionButton _interpolation = Options(["Nearest", "Bilinear"], 1);
    private readonly OptionButton _display = Options(["8²", "16²", "32²", "64²"], 2);
    private readonly OptionButton _population = Options(["0", "1,000", "5,000", "20,000"], 1);
    private readonly OptionButton _cadence = Options(["10 Hz", "30 Hz", "60 Hz"], 1);
    private readonly OptionButton _reference = Options(["Continuous", "Discrete"], 1);
    private readonly OptionButton _strategy = Options(["Discrete", "Dense", "Lazy dense", "Sparse", "Coherent"], 1);
    private readonly OptionButton _refreshRate = Options(["Exact", "30 Hz", "10 Hz", "5 Hz", "1 Hz"], 0);
    private readonly OptionButton _displayRate = Options(["10 Hz", "30 Hz", "60 Hz"], 1);
    private readonly OptionButton _capacity = Options(["1,024", "4,096", "65,536"], 1);
    private readonly OptionButton _extent = Options(["Full root", "Center quarter"], 0);
    private readonly Label _preparedStatus = new();
    private readonly Label _candidateTitle = new();
    private readonly SpinBox _depth = Spin(0, 30, 3, 1);
    private readonly SpinBox _meanX = Spin(-48, 48, 7, .5);
    private readonly SpinBox _driftX = Spin(-32, 32, 3, .5);
    private readonly SpinBox _driftZ = Spin(-32, 32, -2, .5);
    private readonly SpinBox _clock = Spin(-1e6, 1e6, 0, .01);
    private readonly SpinBox _speed = Spin(0, 8, 1, .25);
    private readonly Button _play = new() { Text = "Resume" };
    private readonly Label _metrics = new();
    private readonly Label _inspect = new();
    private readonly WindPlot[] _plots = [new(), new()];
    private readonly DomainPoint[][] _particles = [[], []];
    private WindTexture? _texture;
    private WindField _field;
    private bool _playing;
    private double _wallPending, _wallDisplay, _time, _particleMs, _prepareMs;
    private WindRefreshCadence _refresh;
    private WindSampleTime _selection;
    private WindRegionSampler? _prepared;
    private WindPreparationWork _prepareWork;
    private readonly HashSet<long> _distinct = [];
    private bool _contextChanged = true, _usingPrepared;
    private long _integrations, _refilled;
    private DomainPoint _probe = new(-173.5, 0, -94.5);

    public WindLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 10);
        var spatial = Row(page);
        Add(spatial, "Source", _source);
        Add(spatial, "Backing", _matrix);
        Add(spatial, "Interpolation", _interpolation);
        Add(spatial, "Evaluation depth", _depth);
        Add(spatial, "Display", _display);
        Add(spatial, "Particles per view", _population);
        var control = Row(page);
        Add(control, "Prevailing X", _meanX);
        Add(control, "Drift X", _driftX);
        Add(control, "Drift Z", _driftZ);
        Add(control, "Time (s)", _clock);
        Add(control, "Rate ×", _speed);
        Add(control, "Integration", _cadence);
        control.AddChild(_play);
        var processing = Row(page);
        Add(processing, "Reference", _reference);
        Add(processing, "Comparison", _strategy);
        Add(processing, "Refresh", _refreshRate);
        Add(processing, "Display rate", _displayRate);
        Add(processing, "Capacity", _capacity);
        Add(processing, "Region", _extent);
        page.AddChild(_metrics);
        page.AddChild(_preparedStatus);
        page.AddChild(_inspect);
        var panels = Row(page);
        panels.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        for (int i = 0; i < _plots.Length; i++)
        {
            var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(panel);
            if (i == 0) panel.AddChild(new Label { Text = "Reference at requested time" });
            else panel.AddChild(_candidateTitle);
            panel.AddChild(_plots[i]);
            _plots[i].ProbeChanged = point =>
            {
                _probe = point;
                UpdateProbe();
            };
        }
        page.AddChild(new Label { Text = "Heatmap  speed   ·   Arrows  velocity   ·   Pale traces  advected particles   ·   X right, Z down" });
        _source.ItemSelected += _ => ChangeSource();
        _matrix.ItemSelected += _ => ChangeSource();
        _interpolation.ItemSelected += _ => ChangeSource();
        _meanX.ValueChanged += _ => ChangeSource();
        _driftX.ValueChanged += _ => ChangeSource();
        _driftZ.ValueChanged += _ => ChangeSource();
        _depth.ValueChanged += value =>
        {
            _field = _field.WithEvaluationDepth((int)value);
            Invalidate();
            Refresh();
        };
        _strategy.ItemSelected += _ => { _prepared = null; Invalidate(); ResetParticles(); Refresh(); };
        _reference.ItemSelected += _ => { ResetParticles(); Refresh(); };
        _capacity.ItemSelected += _ => { _prepared = null; Invalidate(); Refresh(); };
        _extent.ItemSelected += _ => { Invalidate(); Refresh(); };
        _refreshRate.ItemSelected += _ => { _refresh.SetInterval(RefreshInterval()); Invalidate(); Refresh(); };
        _display.ItemSelected += _ => Refresh();
        _population.ItemSelected += _ => { ResetParticles(); Refresh(); };
        _clock.ValueChanged += value => { _time = value; Invalidate(); Refresh(); };
        _play.Pressed += () =>
        {
            _playing = !_playing;
            _play.Text = _playing ? "Pause" : "Resume";
            _wallPending = 0;
            _wallDisplay = 0;
        };
        ResetParticles();
        ChangeSource();
    }

    public void Frame(double seconds)
    {
        if (!_playing) return;
        _wallPending += seconds;
        if (_wallPending >= 1.0 / Rates[_cadence.Selected])
        {
            double step = Math.Min(_wallPending, .1) * _speed.Value;
            _wallPending = 0;
            Advance(step);
        }
        _wallDisplay += seconds;
        if (_wallDisplay >= 1.0 / Rates[_displayRate.Selected])
        {
            _wallDisplay = 0;
            Refresh();
        }
    }

    public void Show(int depth, string preset = "")
    {
        _depth.Value = depth;
        _cadence.Select(2);
        if (preset == "held")
        {
            _refreshRate.Select(2);
            _refresh.SetInterval(RefreshInterval());
        }
        if (preset == "sparse") _strategy.Select(3);
        Invalidate();
        for (int i = 0; i < (preset == "held" ? 23 : 12); i++) Advance(1.0 / 60);
        Refresh();
    }

    public bool Verify()
    {
        var held = _field;
        var original = held.SampleSource(_probe, 0);
        var coarse = held.Evaluate(_probe, 0);
        _depth.Value = 9;
        if (!ReferenceEquals(held.Source, _field.Source) || _field.Evaluate(_probe, 0) == coarse ||
            _field.SampleSource(_probe, 0) != original)
            return false;
        _depth.Value = 5;
        _depth.Value = 3;
        if (_field.Evaluate(_probe, 0) != coarse || held.EvaluationDepth != 3)
            return false;
        foreach (var source in Enum.GetValues<WindRepresentation>())
        {
            _source.Select((int)source);
            ChangeSource();
            var before = _particles[0][0];
            Advance(.25);
            if (_field.Source.Representation != source || before == _particles[0][0])
                return false;
        }
        ResetParticles();
        _reference.Select(1);
        _strategy.Select(1);
        _prepared = null;
        Invalidate();
        Advance(.0625);
        if (!_usingPrepared || !_particles[0].AsSpan().SequenceEqual(_particles[1]) || _prepareWork.Hits != _particles[1].Length)
            return false;
        _refreshRate.Select(3);
        _refresh.SetInterval(RefreshInterval());
        Invalidate();
        Advance(.0625);
        Advance(.0625);
        if (!_selection.IsHeld) return false;
        Refresh();
        return ReferenceEquals(held.Source.TextureBacking, _field.Source.TextureBacking);
    }

    private void Advance(double step)
    {
        if (step == 0) return;
        WindAdvection.Advance(_particles[0], _field, ParticleBounds, _time, step, (WindSampling)_reference.Selected);
        bool requestsPreparation = _strategy.Selected is >= 1 and <= 3;
        _usingPrepared = false;
        _prepareWork = default;
        _prepareMs = 0;
        _refilled = 0;
        _selection = new(_time, _time, false);
        _distinct.Clear();
        if (requestsPreparation)
        {
            _selection = _refresh.Select(_time, _contextChanged);
            _contextChanged = false;
            _prepared ??= new WindRegionSampler((WindPreparationMode)(_strategy.Selected - 1),
                _capacity.Selected switch { 0 => 1024, 1 => 4096, _ => 65536 },
                packHorizontal: _field.Source.Representation == WindRepresentation.Texture);
            var region = Coverage();
            bool changed = !_prepared.Matches(_field, region, _selection.SampleTime);
            long start = Stopwatch.GetTimestamp();
            _usingPrepared = _prepared.TryPrepare(_field, region, _selection.SampleTime);
            _prepareMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (_usingPrepared)
            {
                _refilled = changed ? _prepared.PreparedCount : 0;
                foreach (var point in _particles[1])
                    if (_prepared.TryGetLocalIndex(point, out long index)) _distinct.Add(index);
            }
        }
        long started = Stopwatch.GetTimestamp();
        if (_usingPrepared)
            WindAdvection.AdvancePreparedTracked(_particles[1], _prepared!, ParticleBounds, step, ref _prepareWork);
        else if (_strategy.Selected == 4)
            WindAdvection.AdvanceCoherent(_particles[1], _field, ParticleBounds, _time, step);
        else
            WindAdvection.Advance(_particles[1], _field, ParticleBounds, _selection.SampleTime, step, WindSampling.Discrete);
        _particleMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        _integrations++;
        _time += step;
        _clock.SetValueNoSignal(_time);
    }

    private void ResetParticles()
    {
        _integrations = 0;
        for (int i = 0; i < _particles.Length; i++)
        {
            _particles[i] = new DomainPoint[PopulationSizes[_population.Selected]];
            WindAdvection.Initialize(_particles[i], ParticleBounds, 57);
        }
    }

    private void ChangeSource()
    {
        var mean = new WindVector((float)_meanX.Value, 0, 2);
        WindSource source = (WindRepresentation)_source.Selected switch
        {
            WindRepresentation.Constant => WindSource.Constant(mean),
            WindRepresentation.Procedural => WindSource.Procedural(new(mean, new(8, 0, 11), 1.0 / 128, .09, 93)),
            _ => WindSource.FromTexture(Texture(), new(Edge, Edge, new((float)_driftX.Value, (float)_driftZ.Value)),
                (WindInterpolation)_interpolation.Selected)
        };
        if (_prepared is not null &&
            (_field.Source.Representation == WindRepresentation.Texture) != (source.Representation == WindRepresentation.Texture))
            _prepared = null;
        _field = new WindField(Lattice, source, (int)_depth.Value);
        Invalidate();
        bool textured = source.Representation == WindRepresentation.Texture;
        _matrix.Disabled = _interpolation.Disabled = !textured;
        _driftX.Editable = _driftZ.Editable = textured;
        Refresh();
    }

    private WindTexture Texture()
    {
        int size = TextureSizes[_matrix.Selected];
        // Keep the texture when changing evaluation, drift, interpolation or source mode.
        if (_texture is { } existing && existing.Width == size && _textureMean == _meanX.Value)
            return existing;
        var data = new WindPair[size * size];
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            double a = Math.Tau * x / size, b = Math.Tau * z / size;
            data[z * size + x] = new((float)(_meanX.Value + 11 * Math.Sin(b + .5 * Math.Cos(a)) + 4 * Math.Sin(2 * a)),
                (float)(9 * Math.Cos(a - .7 * Math.Sin(b)) + 5 * Math.Cos(2 * b)));
        }
        _textureMean = _meanX.Value;
        return _texture = new WindTexture(size, size, data);
    }

    private double _textureMean;

    private double RefreshInterval() => _refreshRate.Selected switch { 1 => 1.0 / 30, 2 => .1, 3 => .2, 4 => 1, _ => 0 };

    private WindRegion Coverage()
    {
        int depth = _field.EvaluationDepth, edge = 1 << depth;
        if (_extent.Selected == 0 || depth < 2) return WindRegion.WholeRoot(Root.X, Root.Z, depth);
        return new(Root.X, Root.Z, edge / 4, edge / 4, edge / 2, edge / 2);
    }

    private void Invalidate()
    {
        _contextChanged = true;
        _usingPrepared = false;
        _selection = new(_time, _time, false);
        _prepareWork = default;
        _distinct.Clear();
        _refilled = 0;
    }

    private void Refresh()
    {
        int size = DisplaySizes[_display.Selected];
        long start = Stopwatch.GetTimestamp();
        _plots[0].Refresh(_field, _selection.RequestedTime, size, _particles[0], (WindSampling)_reference.Selected);
        _plots[1].Refresh(_field, _selection.SampleTime, size, _particles[1], WindSampling.Discrete,
            _usingPrepared ? _prepared : null, Coverage());
        double sampleMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        string backing = _field.Source.TextureBacking is { } t ? $"{t.Width}×{t.Height}  ·  {t.PayloadBytes / 1024:N0} KiB raw" : "Parameters";
        _metrics.Text = $"{backing}  |  Eval depth {_field.EvaluationDepth}  |  {size * size:N0} display samples per view  |  " +
            $"{_particles[0].Length:N0} particles/view  |  Maps {sampleMs:0.00} ms  ·  Comparison step + counters {_particleMs:0.00} ms";
        _candidateTitle.Text = $"{_strategy.GetItemText(_strategy.Selected)} at t = {_selection.SampleTime:0.000} s"
            + (_selection.IsHeld ? $" · held time, age {_selection.Age * 1000:0.0} ms" : " · exact requested time");
        string prep = _usingPrepared
            ? $"{_prepared!.PreparedCount:N0} stored / {_distinct.Count:N0} requested  ·  {_prepared.BackingBytes / 1024.0:0.0} KiB  ·  " +
              $"{_prepareWork.Hits:N0} hits / {_prepareWork.Misses:N0} misses / {_prepareWork.Fallbacks:N0} fallbacks  ·  " +
              $"{_prepareWork.SourceEvaluations + _refilled:N0} source reads  ·  Prep {_prepareMs:0.00} ms"
            : _strategy.Selected is >= 1 and <= 3 ? "Direct fallback until a compatible region is prepared" : "Direct evaluation";
        _preparedStatus.Text = $"{prep}  |  {_refresh.RefreshCount:N0} refresh decisions / {_integrations:N0} steps";
        UpdateProbe();
    }

    private void UpdateProbe()
    {
        var address = Lattice.Resolve(_probe, _field.EvaluationDepth);
        var direct = _reference.Selected == 0 ? _field.SampleSource(_probe, _selection.RequestedTime) : _field.Evaluate(_probe, _selection.RequestedTime);
        var resolved = _field.Evaluate(_probe, _selection.SampleTime);
        _inspect.Text = $"Probe XZ ({_probe.X:0.0}, {_probe.Z:0.0})  ·  Root XZ ({address.Root.X}, {address.Root.Z}) " +
            $"cell ({address.Local.X}, {address.Local.Z})  ·  Direct ({direct.X:0.0}, {direct.Z:0.0})  ·  Evaluated ({resolved.X:0.0}, {resolved.Z:0.0})";
    }

    private static HBoxContainer Row(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        page.AddChild(row);
        return row;
    }

    private static void Add(HBoxContainer row, string label, Control control)
    {
        row.AddChild(new Label { Text = label });
        row.AddChild(control);
    }

    private static OptionButton Options(string[] names, int selected)
    {
        var button = new OptionButton();
        foreach (string name in names) button.AddItem(name);
        button.Select(selected);
        return button;
    }

    private static SpinBox Spin(double min, double max, double value, double step) =>
        new() { MinValue = min, MaxValue = max, Value = value, Step = step };

    private sealed partial class WindPlot : Control
    {
        private static readonly Color Cold = new("1a2947"), Mild = new("197c88"), Warm = new("eab877");
        private WindVector[] _velocities = [];
        private DomainPoint[] _particles = [];
        private Vector2[] _traces = [];
        private int _size;
        private bool[] _prepared = [];
        private Rect2 _coverage;
        private bool _showCoverage;
        public Action<DomainPoint>? ProbeChanged { get; set; }

        public WindPlot()
        {
            CustomMinimumSize = new(280, 260);
            SizeFlagsVertical = SizeFlags.ExpandFill;
        }

        public void Refresh(WindField field, double time, int size, DomainPoint[] particles, WindSampling sampling,
            WindRegionSampler? prepared = null, WindRegion region = default)
        {
            _size = size;
            if (_velocities.Length != size * size) _velocities = new WindVector[size * size];
            _particles = particles;
            if (_traces.Length != particles.Length * 2) _traces = new Vector2[particles.Length * 2];
            field.SampleRootSlice(Root, System.Numerics.BitOperations.Log2((uint)size), 0, 0, time, _velocities, sampling);
            _showCoverage = prepared is not null;
            if (prepared is not null)
            {
                if (_prepared.Length != _velocities.Length) _prepared = new bool[_velocities.Length];
                float logical = 1 << field.EvaluationDepth;
                _coverage = new(new Vector2(region.X / logical, region.Z / logical),
                    new Vector2(region.Width / logical, region.Height / logical));
                double cells = Edge / (double)size;
                for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                    _prepared[z * size + x] = prepared.TryGetLocalIndex(
                        new DomainPoint(-Edge + (x + .5) * cells, 0, -Edge + (z + .5) * cells), out long key)
                        && prepared.IsStored(key);
            }
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent input)
        {
            if (input is not InputEventMouseMotion motion || !Map().HasPoint(motion.Position)) return;
            var normalized = (motion.Position - Map().Position) / Map().Size;
            ProbeChanged?.Invoke(new((normalized.X - 1) * Edge, 0, (normalized.Y - 1) * Edge));
        }

        public override void _Draw()
        {
            var map = Map();
            if (_size == 0) return;
            float tile = map.Size.X / _size;
            var span = new Vector2(tile + .25f, tile + .25f);
            for (int z = 0; z < _size; z++)
            for (int x = 0; x < _size; x++)
            {
                var v = _velocities[z * _size + x];
                float t = Math.Min(v.Length() / 24, 1);
                var color = t < .55f ? Cold.Lerp(Mild, t / .55f) : Mild.Lerp(Warm, (t - .55f) / .45f);
                DrawRect(new Rect2(map.Position + new Vector2(x * tile, z * tile), span), color);
                if (_showCoverage && _prepared[z * _size + x])
                    DrawRect(new Rect2(map.Position + new Vector2(x * tile, z * tile), new Vector2(tile, tile)),
                        new Color(.78f, .95f, 1, .20f), false, 1);
            }
            if (_showCoverage)
                DrawRect(new Rect2(map.Position + map.Size * _coverage.Position, map.Size * _coverage.Size), new Color("f8d496"), false, 2);
            int stride = Math.Max(_size / 16, 1);
            for (int z = stride / 2; z < _size; z += stride)
            for (int x = stride / 2; x < _size; x += stride)
            {
                var v = _velocities[z * _size + x];
                var direction = new Vector2(v.X, v.Z);
                if (direction.LengthSquared() < .001f) continue;
                var unit = direction.Normalized();
                var line = unit * (tile * stride * (.23f + .53f * Math.Min(direction.Length() / 24, 1)));
                var from = map.Position + new Vector2((x + .5f) * tile, (z + .5f) * tile) - line / 2;
                var to = from + line;
                var head = unit * Math.Min(tile * stride * .18f, 6);
                var ink = new Color("dceefe");
                DrawLine(from, to, ink, 1.4f, true);
                DrawLine(to, to - head + new Vector2(-head.Y, head.X) * .55f, ink, 1.4f, true);
                DrawLine(to, to - head - new Vector2(-head.Y, head.X) * .55f, ink, 1.4f, true);
            }
            for (int i = 0; i < _particles.Length; i++)
            {
                var p = _particles[i];
                _traces[i * 2] = map.Position + map.Size * new Vector2((float)(1 + p.X / Edge), (float)(1 + p.Z / Edge));
                _traces[i * 2 + 1] = _traces[i * 2] + new Vector2(1.4f, .2f);
            }
            if (_traces.Length != 0) DrawMultiline(_traces, new Color(.85f, .96f, 1, .55f), 1);
        }

        private Rect2 Map()
        {
            float side = Math.Max(1, Math.Min(Size.X - 12, Size.Y - 8));
            return new((Size - new Vector2(side, side)) / 2, new Vector2(side, side));
        }
    }
}
