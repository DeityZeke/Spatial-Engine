using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Wind;
using Velocity = System.Numerics.Vector3;

internal sealed partial class ActiveFlowLab
{
    private static readonly DomainLattice Lattice = new(30, 8, 8, 8);
    private static readonly DomainBounds Bounds = new(new(0, 0, 0), new(48, 16, 16));
    private const double SliceY = .5;
    private readonly SpinBox _prevailing = Spin(-12, 12, 3, .25), _strength = Spin(.25, 24, 7, .25),
        _rate = Spin(-8, 8, -1, .25), _simulation = Spin(1, 60, 20), _publication = Spin(1, 60, 5),
        _depth = Spin(4, 8, 8), _influence = Spin(4, 8, 5), _speed = Spin(.25, 4, 1, .25);
    private readonly OptionButton _source = new();
    private readonly CheckBox _tracers = new() { Text = "Tracers", ButtonPressed = true };
    private readonly CheckBox _retained = new() { Text = "Show held observation" };
    private readonly CheckBox _move = new() { Text = "Move source 1", ButtonPressed = true };
    private readonly Button _play = new() { Text = "Resume" };
    private readonly Label _status = new(), _metrics = new();
    private readonly Plot _plot = new();
    private readonly DomainPoint[] _particles = new DomainPoint[450];
    private ActiveLocalFlow _component = null!;
    private ActiveFlowObservation _held = null!;
    private DomainPoint _target = new(6, SliceY, 6);
    private bool _playing;
    private double _simulationDue, _publicationDue, _consumerDue, _displayDue, _advanceUs, _publishUs;
    private int _moveSlot;
    private ActiveFlowStep _lastStep;
    private ActiveFlowPublication _lastPublication;

    public ActiveFlowLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 9);
        var rates = Row(page);
        Add(rates, "Simulation (Hz)", _simulation);
        Add(rates, "Publication (Hz)", _publication);
        Add(rates, "Time scale", _speed);
        Add(rates, "Sampling depth", _depth);
        rates.AddChild(_play);
        Button(rates, "Step simulation", () => { Simulate(); Refresh(); });
        Button(rates, "Publish now", () => { Publish(); Refresh(); });
        _play.Pressed += () => SetPlaying(!_playing);

        var edits = Row(page);
        Add(edits, "Prevailing X", _prevailing);
        _source.AddItem("Source 1");
        _source.AddItem("Source 2");
        Add(edits, "Select source", _source);
        Add(edits, "Influence depth", _influence);
        Add(edits, "Strength", _strength);
        Add(edits, "Strength / s", _rate);
        Button(edits, "Set at cursor", SetSource);
        Button(edits, "Remove source", () => { _component.Advance(0, [DisturbanceEdit.Remove(_source.Selected + 1)]); Refresh(); });
        Button(edits, "Reset demo", Reset);

        var view = Row(page);
        view.AddChild(_move);
        view.AddChild(_tracers);
        view.AddChild(_retained);
        Button(view, "Hold current", () => { _held = _component.Acquire(); Refresh(); });
        view.AddChild(new Label { Text = "Click the field to place the cursor. Gold indicates transient influence." });
        page.AddChild(_status);
        page.AddChild(_metrics);
        page.AddChild(_plot);
        _plot.Lab = this;
        _plot.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _plot.CustomMinimumSize = new(420, 220);
        _retained.Toggled += _ => Refresh();
        _tracers.Toggled += _ => Refresh();
        _depth.ValueChanged += _ => Refresh();
        Reset();
    }

    public void Frame(double wall)
    {
        if (!_playing) return;
        double delta = Math.Min(wall, .2);
        _simulationDue += delta;
        _publicationDue += delta;
        _consumerDue += delta;
        _displayDue += delta;
        double h = 1 / _simulation.Value, publication = 1 / _publication.Value;
        while (_simulationDue >= h) { _simulationDue -= h; Simulate(); }
        if (_publicationDue >= publication) { _publicationDue %= publication; Publish(); }
        const double consumer = 1d / 30;
        while (_consumerDue >= consumer) { _consumerDue -= consumer; Advect(consumer); }
        if (_displayDue >= consumer) { _displayDue %= consumer; Refresh(); }
    }

    public void Show(string preset)
    {
        Reset();
        if (preset == "held") _retained.ButtonPressed = true;
        if (preset is "moving" or "held")
        {
            for (int i = 0; i < 33; i++) { Simulate(); if (i % 4 == 0) Publish(); Advect(1d / 20); }
            Publish();
        }
        Refresh();
    }

    public bool Verify()
    {
        Reset();
        var before = _component.Acquire();
        var oldPoint = new DomainPoint(6.5, SliceY, 6.5);
        var newPoint = new DomainPoint(22.5, SliceY, 6.5);
        var first = before.Sample(oldPoint);
        int revision = (int)before.Revision;
        if (_component.ActiveCount != 2 || first == before.Authored.Sample(oldPoint)) return false;
        Frame(.2);
        if (_component.SimulationSeconds != 0) return false;
        for (int i = 0; i < 31; i++) Simulate();
        if (_component.Acquire().Revision != revision) return false;
        Publish();
        var current = _component.Acquire();
        if (current.Revision != revision + 1 || current.Sample(newPoint) == current.Authored.Sample(newPoint) ||
            before.Sample(oldPoint) != first) return false;
        var oldTracer = _particles[0];
        Advect(.1);
        return oldTracer != _particles[0] && _held.Revision == revision && current.SimulationSeconds > 1;
    }

    private void Reset()
    {
        SetPlaying(false);
        var source = FlowSource.Uniform(Lattice, new((float)_prevailing.Value, 0, .25f), new CellAddress(default, default, 0));
        var authored = new LocalFlowField(new(source, 4, 8, 8), LocalFlowLayout.Compressed)
            .SetAbsolute(Lattice.Resolve(new DomainPoint(6, SliceY, 6), 6), Velocity.Zero);
        _component = new(authored);
        const double strength = 7;
        _component.Advance(0, [DisturbanceEdit.Set(1, new(Lattice.Resolve(new DomainPoint(6, SliceY, 6), 5), new(0, 0, 1), strength, -1)),
            DisturbanceEdit.Set(2, new(Lattice.Resolve(new DomainPoint(6, SliceY, 6), 6), new(-1, 0, 0), 4, -.75))]);
        Publish();
        _held = _component.Acquire();
        _lastStep = default;
        _moveSlot = 0;
        _retained.ButtonPressed = false;
        WindAdvection.Initialize(_particles, Bounds, 981);
        for (int i = 0; i < _particles.Length; i++) _particles[i] = _particles[i] with { Y = SliceY };
        Refresh();
    }

    private void SetPlaying(bool playing)
    {
        _playing = playing;
        _play.Text = playing ? "Pause" : "Resume";
        _simulationDue = _publicationDue = _consumerDue = _displayDue = 0;
    }

    private void SetSource()
    {
        long id = _source.Selected + 1;
        var cell = Lattice.Resolve(_target, (int)_influence.Value);
        var direction = id == 1 ? new Velocity(0, 0, 1) : new Velocity(-1, 0, .25f);
        _component.Advance(0, [DisturbanceEdit.Set(id, new(cell, direction, _strength.Value, _rate.Value))]);
        Refresh();
    }

    private void Simulate()
    {
        double seconds = _speed.Value / _simulation.Value;
        long start = Stopwatch.GetTimestamp();
        int slot = (int)((_component.SimulationSeconds + seconds) / 1.4) % 3;
        if (_move.ButtonPressed && slot != _moveSlot && _component.TryGetDisturbance(1, out var moving))
        {
            var center = Lattice.GetCenter(moving.Cell);
            var target = center with { X = center.X % 16 + 16 * slot };
            _lastStep = _component.Advance(seconds, [DisturbanceEdit.Set(1, moving with { Cell = Lattice.Resolve(target, moving.Cell.Depth) })]);
        }
        else _lastStep = _component.Advance(seconds);
        _moveSlot = slot;
        _advanceUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }

    private void Publish()
    {
        long start = Stopwatch.GetTimestamp();
        var publication = _component.Publish();
        if (publication.Changed)
        {
            _lastPublication = publication;
            _publishUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }
    }

    private ActiveFlowObservation Shown => _retained.ButtonPressed ? _held : _component.Acquire();

    private void Advect(double seconds)
    {
        if (!_tracers.ButtonPressed) return;
        var observation = Shown;
        for (int i = 0; i < _particles.Length; i++)
        {
            var velocity = observation.Evaluate(_particles[i], (int)_depth.Value);
            WindAdvection.AdvanceUniform(_particles.AsSpan(i, 1), velocity, Bounds, seconds);
        }
    }

    private long _measuredRevision = -1;
    private ActiveFlowObservation? _measured;
    private long _backing;

    private void Refresh()
    {
        var current = _component.Acquire();
        var shown = Shown;
        if (!ReferenceEquals(_measured, current) || _measuredRevision != _held.Revision)
        {
            _measured = current;
            _measuredRevision = _held.Revision;
            _backing = ActiveFlowObservation.MeasureStorage([current, _held]).PayloadBytes;
        }
        var velocity = shown.Evaluate(_target, (int)_depth.Value);
        _status.Text = $"Simulated {_component.SimulationSeconds:F2} s   •   Current r{current.Revision} at {current.SimulationSeconds:F2} s   •   Shown r{shown.Revision} at {shown.SimulationSeconds:F2} s   •   Cursor ({_target.X:F1}, {_target.Z:F1})   •   Velocity ({velocity.X:F2}, {velocity.Y:F2}, {velocity.Z:F2})";
        _metrics.Text = $"{_component.ActiveCount} active / {_component.DisturbanceCount} sources   •   {_component.RepresentedCells} staged cells   •   {current.DynamicOwners} published owners   •   {_lastStep.Evolved} evolved   •   {_lastPublication.SubmittedEdits} edits / {_lastPublication.AffectedOwners} owners   •   {_backing} B shared payload   •   {_advanceUs:F0} µs step / {_publishUs:F0} µs publish";
        _plot.QueueRedraw();
    }

    private static SpinBox Spin(double min, double max, double value, double step = 1)
        => new() { MinValue = min, MaxValue = max, Step = step, Value = value };

    private static HBoxContainer Row(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        page.AddChild(row);
        return row;
    }

    private static void Add(HBoxContainer row, string label, Control control)
    {
        var pair = new VBoxContainer();
        pair.AddChild(new Label { Text = label });
        pair.AddChild(control);
        row.AddChild(pair);
    }

    private static void Button(HBoxContainer row, string text, Action action)
    {
        var button = new Button { Text = text };
        button.Pressed += action;
        row.AddChild(button);
    }

    private sealed partial class Plot : Control
    {
        public ActiveFlowLab Lab = null!;
        private static readonly Color Implicit = new("#1e293c"), Influence = new("#c48439"), Grid = new("#49647e"),
            Arrow = new("#b4c9d8"), Tracer = new("#8df3da"), CursorColor = new("#ffffff");

        public override void _GuiInput(InputEvent @event)
        {
            if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse) return;
            var area = PlotArea();
            if (!area.HasPoint(mouse.Position)) return;
            var ratio = (mouse.Position - area.Position) / area.Size;
            Lab._target = new(ratio.X * Bounds.Max.X, SliceY, ratio.Y * Bounds.Max.Z);
            Lab.Refresh();
        }

        public override void _Draw()
        {
            var field = Lab.Shown;
            var area = PlotArea();
            const int width = 48, height = 16;
            Vector2 cell = area.Size / new Vector2(width, height);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                var position = new DomainPoint(x + .5, SliceY, z + .5);
                var v = field.Sample(position);
                float influence = (v - field.Authored.Sample(position)).Length();
                Vector2 corner = area.Position + new Vector2(x, z) * cell;
                DrawRect(new(corner, cell + Vector2.One * .1f), Implicit.Lerp(Influence, Math.Clamp(influence / 7, 0, 1)));
                if ((x & 3) == 2 && (z & 3) == 2)
                {
                    var at = corner + cell / 2;
                    var arrow = new Vector2(v.X, v.Z) * Math.Min(cell.X, cell.Y) * .28f;
                    DrawLine(at, at + arrow, Arrow, 1.4f, true);
                    if (arrow.LengthSquared() > 4)
                    {
                        var tip = at + arrow;
                        DrawLine(tip, tip - arrow.Normalized().Rotated(.48f) * 4, Arrow, 1.4f, true);
                        DrawLine(tip, tip - arrow.Normalized().Rotated(-.48f) * 4, Arrow, 1.4f, true);
                    }
                }
            }
            for (int i = 0; i <= 3; i++) DrawLine(area.Position + new Vector2(i * area.Size.X / 3, 0),
                area.Position + new Vector2(i * area.Size.X / 3, area.Size.Y), Grid, 2);
            DrawRect(area, Grid, false, 2);
            if (Lab._tracers.ButtonPressed)
                foreach (var p in Lab._particles) DrawCircle(Project(area, p), 1.5f, Tracer);
            var cursor = Project(area, Lab._target);
            DrawArc(cursor, 7, 0, Mathf.Tau, 24, CursorColor, 1.5f, true);
        }

        private Rect2 PlotArea()
        {
            float width = Math.Max(1, Math.Min(Size.X - 16, (Size.Y - 16) * 3));
            var extent = new Vector2(width, width / 3);
            return new((Size - extent) / 2, extent);
        }

        private static Vector2 Project(Rect2 area, DomainPoint p)
            => area.Position + new Vector2((float)(p.X / Bounds.Max.X), (float)(p.Z / Bounds.Max.Z)) * area.Size;
    }
}
