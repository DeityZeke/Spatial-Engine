using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Wind;
using Velocity = System.Numerics.Vector3;

internal sealed partial class SandboxEnvironment
{
    public const int WindParticles = 320, FlowParticles = 192, StressSources = 1_024;
    public static readonly DomainPoint DemoPoint = new(-10.5, 2.5, 3.5);
    private readonly DomainLattice _lattice;
    private readonly DomainBounds _particleBounds;
    private readonly WindField _prevailing;
    private readonly Func<OccupancyView, OccupancyView>? _rayRecording;
    private readonly DomainPoint[] _wind = new DomainPoint[WindParticles], _flow = new DomainPoint[FlowParticles];
    private readonly DomainPoint[] _previousWind = new DomainPoint[WindParticles], _previousFlow = new DomainPoint[FlowParticles];
    private readonly FlowSample[] _responses = new FlowSample[FlowParticles];
    private readonly Velocity[] _velocity = new Velocity[FlowParticles];
    private readonly MultiMeshInstance3D _windDisplay, _flowDisplay;
    private readonly ActiveFlowObservation?[] _history;
    private readonly long[] _heldSince;
    private readonly List<DisturbanceEdit> _pending = [];
    private int _historyCursor;
    private bool _retain = true;
    private double _time;
    private WindDirectional _directional = null!;
    public ActiveLocalFlow Active { get; }
    public int Held { get; private set; }
    public double OldestHeldMs => Held == 0 ? 0 : Stopwatch.GetElapsedTime(_heldSince[Held < _history.Length ? 0 : _historyCursor]).TotalMilliseconds;
    public ActiveFlowStep LastStep { get; private set; }
    public ActiveFlowPublication LastPublication { get; private set; }
    public long Updates { get; private set; }
    public long Publications { get; private set; }
    public long FlowSamples { get; private set; }
    public long WindSamples { get; private set; }
    public long WindRays { get; private set; }
    public long WindTicks { get; private set; }
    public long FlowTicks { get; private set; }
    public long FlowQueries { get; private set; }
    public long Unresolved { get; private set; }
    public long LastSampleTicks, LastIntegrationTicks, LastPresentationTicks;
    public bool Responsive { get; set; }
    public ResponsiveFlow AcquireResponse() => new(_directional.Shelter.Occupancy, Active.Acquire());
    public WindDirectionalSample DoorWind { get; private set; }
    public bool WindVisible { get => _windDisplay.Visible; set => _windDisplay.Visible = value; }
    public bool FlowVisible { get => _flowDisplay.Visible; set => _flowDisplay.Visible = value; }

    public SandboxEnvironment(Node3D parent, SandboxWorld world, int predecessors, Func<OccupancyView, OccupancyView>? rayRecording = null, bool terrainOnly = false, SandboxEnvironment? reuseDisplays = null)
    {
        _lattice = world.Lattice;
        _rayRecording = rayRecording;
        _particleBounds = new(new(-20, 1.25, -14), new(20, 6, 14));
        _prevailing = new(_lattice, WindSource.Constant(new(5, 0, 0)), 4);
        Active = new(new LocalFlowField(new FlowField(FlowSource.Uniform(_lattice, new(2, 0, .4f)), 0, 4, 4), LocalFlowLayout.Compressed));
        _history = new ActiveFlowObservation?[predecessors];
        _heldSince = new long[predecessors];
        _windDisplay = reuseDisplays?._windDisplay ?? CreateParticles(parent, WindParticles, new("#74e6ed"), .09f, .17f);
        _flowDisplay = reuseDisplays?._flowDisplay ?? CreateParticles(parent, FlowParticles, new("#ffbc65"), .12f, .09f);
        WindAdvection.Initialize(_wind, _particleBounds, 713);
        WindAdvection.Initialize(_flow, _particleBounds, 291);
        if (reuseDisplays != null) return;
        if (!terrainOnly) UpdateOccupancy(world.View);
        Draw(_windDisplay, _wind, _wind);
        Draw(_flowDisplay, _flow, _flow);
    }

    public WindDirectional BuildWind(OccupancyView view) => BuildWind(view, _prevailing);
    private static WindDirectional BuildWind(OccupancyView view, WindField field) => new(
        new WindShelter(field, view, new(8, 4, 4, RayQuery.Closest), new(.25f)), new(7, 2, 4, 4), new(.8f));

    public void UpdateOccupancy(OccupancyView view)
    {
        _directional = BuildWind(_rayRecording?.Invoke(view) ?? view);
        DoorWind = _directional.Sample(SandboxWorld.DoorProbe, _time);
    }

    public void StartDemo()
    {
        Set(1, DemoPoint, 2, new(0, .3f, 1), 5, -.65);
        Set(2, new(-9.5, 2.5, 3.5), 4, new(-1, 0, 0), 3, -.5);
    }

    public void Move(long id, DomainPoint point)
    {
        if (!Active.TryGetDisturbance(id, out var source)) return;
        _pending.Add(DisturbanceEdit.Set(id, source with { Cell = _lattice.Resolve(point, source.Cell.Depth) }));
    }

    public void Place(GridPoint p) => Set(10, new(p.X + .5, p.Y + .5, p.Z + .5), 3, new(0, .65f, 1), 6, -.6);
    public void RemoveManual() => _pending.Add(DisturbanceEdit.Remove(10));

    public void StartStress()
    {
        // 64 finest addresses in each of 16 signed 16 m owners.
        for (int oz = -2; oz < 2; oz++)
        for (int ox = -2; ox < 2; ox++)
        for (int i = 0; i < 64; i++)
        {
            int id = ((oz + 2) * 4 + ox + 2) * 64 + i;
            Set(100 + id, new(ox * 16 + (i & 7) + .5, 2.5, oz * 16 + (i >> 3) + .5), 4,
                new(.1f, 0, 1), 2 + (i & 3), .25);
        }
    }

    public void RetireStress()
    {
        for (int i = 0; i < StressSources; i++) _pending.Add(DisturbanceEdit.Remove(100 + i));
    }

    public void ClearHistory()
    {
        _retain = false;
        Array.Clear(_history);
        _historyCursor = Held = 0;
    }

    public void Advance(double seconds, ActiveFlowWork? work = null)
    {
        var edits = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_pending);
        LastStep = work is null ? Active.Advance(seconds, edits) : Active.Advance(seconds, edits, work);
        _pending.Clear();
        Updates++;
    }

    public void Publish(ActiveFlowWork? work = null)
    {
        var before = Active.Acquire();
        LastPublication = work is null ? Active.Publish() : Active.Publish(work);
        if (!LastPublication.Changed) return;
        Publications++;
        if (!_retain || _history.Length == 0) return;
        _history[_historyCursor] = before;
        _heldSince[_historyCursor] = Stopwatch.GetTimestamp();
        _historyCursor = (_historyCursor + 1) % _history.Length;
        Held = Math.Min(Held + 1, _history.Length);
    }

    public object DiagnosticBacking()
    {
        var current = Active.Acquire();
        var views = new List<ActiveFlowObservation> { current };
        foreach (var held in _history) if (held is not null) views.Add(held);
        return new { Current = ActiveFlowObservation.MeasureStorage([current]),
            IncludingHeld = ActiveFlowObservation.MeasureStorage(views.ToArray()), Held };
    }

    public void Consume(double seconds)
    {
        LastSampleTicks = LastIntegrationTicks = LastPresentationTicks = 0;
        _time += seconds;
        if (WindVisible)
        {
            _wind.CopyTo(_previousWind, 0);
            long start = Stopwatch.GetTimestamp();
            var work = new WindDirectionalWork();
            WindAdvection.AdvanceDirectionalTracked(_wind, _directional, _particleBounds, _time, seconds, null, ref work);
            WindTicks += Stopwatch.GetTimestamp() - start;
            WindSamples += work.WindSamples;
            WindRays += work.Rays;
            Draw(_windDisplay, _wind, _previousWind);
        }
        if (FlowVisible)
        {
            _flow.CopyTo(_previousFlow, 0);
            long start = Stopwatch.GetTimestamp();
            if (Responsive)
            {
                FlowQueries += AcquireResponse().SamplePositions(_flow, _responses);
                for (int i = 0; i < _responses.Length; i++)
                {
                    if (!_responses[i].Resolved) Unresolved++;
                    _velocity[i] = _responses[i].Velocity;
                }
            }
            else Active.Acquire().SamplePositions(_flow, _velocity);
            long sampled = Stopwatch.GetTimestamp();
            LastSampleTicks = sampled - start;
            for (int i = 0; i < _flow.Length; i++)
                WindAdvection.AdvanceUniform(_flow.AsSpan(i, 1), _velocity[i], _particleBounds, seconds);
            long integrated = Stopwatch.GetTimestamp();
            LastIntegrationTicks = integrated - sampled;
            FlowTicks += integrated - start;
            FlowSamples += _flow.Length;
            Draw(_flowDisplay, _flow, _previousFlow);
            LastPresentationTicks = Stopwatch.GetTimestamp() - integrated;
        }
    }

    public void Clear()
    {
        _windDisplay.QueueFree();
        _flowDisplay.QueueFree();
    }

    private void Set(long id, DomainPoint p, int depth, Velocity direction, double strength, double rate) =>
        _pending.Add(DisturbanceEdit.Set(id, new(_lattice.Resolve(p, depth), direction, strength, rate)));

    private static MultiMeshInstance3D CreateParticles(Node3D parent, int count, Color color, float radius, float length)
    {
        var material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = color };
        var mesh = new BoxMesh { Size = new(length * 3, radius * 2, radius * 2), Material = material };
        var instances = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = count };
        var node = new MultiMeshInstance3D { Multimesh = instances, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(node);
        return node;
    }

    private static void Draw(MultiMeshInstance3D display, ReadOnlySpan<DomainPoint> positions, ReadOnlySpan<DomainPoint> previous)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            var p = positions[i];
            var before = previous[i];
            var drift = new Vector3((float)(p.X - before.X), (float)(p.Y - before.Y), (float)(p.Z - before.Z));
            var rotation = drift.LengthSquared() is > 1e-8f and < 1 ? new Basis(new Quaternion(Vector3.Right, drift.Normalized())) : Basis.Identity;
            display.Multimesh.SetInstanceTransform(i, new(rotation, new((float)p.X, (float)p.Y, (float)p.Z)));
        }
    }
}
