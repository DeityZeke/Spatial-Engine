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
    private double _wallPending, _time, _particleMs;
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
        Add(control, "Cadence", _cadence);
        control.AddChild(_play);
        page.AddChild(_metrics);
        page.AddChild(_inspect);
        var panels = Row(page);
        panels.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        for (int i = 0; i < _plots.Length; i++)
        {
            var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(panel);
            panel.AddChild(new Label { Text = i == 0 ? "Continuous source" : "Configured cell-center evaluation" });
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
            Refresh();
        };
        _display.ItemSelected += _ => Refresh();
        _population.ItemSelected += _ => { ResetParticles(); Refresh(); };
        _clock.ValueChanged += value => { _time = value; Refresh(); };
        _play.Pressed += () =>
        {
            _playing = !_playing;
            _play.Text = _playing ? "Pause" : "Resume";
            _wallPending = 0;
        };
        ResetParticles();
        ChangeSource();
    }

    public void Frame(double seconds)
    {
        if (!_playing) return;
        _wallPending += seconds;
        if (_wallPending < 1.0 / Rates[_cadence.Selected]) return;
        double step = Math.Min(_wallPending, .1) * _speed.Value;
        _wallPending = 0;
        Advance(step);
        Refresh();
    }

    public void Show(int depth)
    {
        _depth.Value = depth;
        for (int i = 0; i < 8; i++) Advance(.25);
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
        Refresh();
        return ReferenceEquals(held.Source.TextureBacking, _field.Source.TextureBacking);
    }

    private void Advance(double step)
    {
        long started = Stopwatch.GetTimestamp();
        WindAdvection.Advance(_particles[0], _field, ParticleBounds, _time, step);
        WindAdvection.Advance(_particles[1], _field, ParticleBounds, _time, step, WindSampling.Discrete);
        _particleMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        _time += step;
        _clock.SetValueNoSignal(_time);
    }

    private void ResetParticles()
    {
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
        _field = new WindField(Lattice, source, (int)_depth.Value);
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

    private void Refresh()
    {
        int size = DisplaySizes[_display.Selected];
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < _plots.Length; i++)
            _plots[i].Refresh(_field, _time, size, _particles[i], (WindSampling)i);
        double sampleMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        string backing = _field.Source.TextureBacking is { } t ? $"{t.Width}×{t.Height}  ·  {t.PayloadBytes / 1024:N0} KiB raw" : "Parameters";
        _metrics.Text = $"{backing}  |  Eval depth {_field.EvaluationDepth}  |  {size * size:N0} display samples per view  |  " +
            $"{_particles[0].Length:N0} particles per view  |  Maps {sampleMs:0.00} ms  ·  Advection {_particleMs:0.00} ms";
        UpdateProbe();
    }

    private void UpdateProbe()
    {
        var address = Lattice.Resolve(_probe, _field.EvaluationDepth);
        var direct = _field.SampleSource(_probe, _time);
        var resolved = _field.Evaluate(_probe, _time);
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
        public Action<DomainPoint>? ProbeChanged { get; set; }

        public WindPlot()
        {
            CustomMinimumSize = new(280, 260);
            SizeFlagsVertical = SizeFlags.ExpandFill;
        }

        public void Refresh(WindField field, double time, int size, DomainPoint[] particles, WindSampling sampling)
        {
            _size = size;
            if (_velocities.Length != size * size) _velocities = new WindVector[size * size];
            _particles = particles;
            if (_traces.Length != particles.Length * 2) _traces = new Vector2[particles.Length * 2];
            field.SampleRootSlice(Root, System.Numerics.BitOperations.Log2((uint)size), 0, 0, time, _velocities, sampling);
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
            }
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
