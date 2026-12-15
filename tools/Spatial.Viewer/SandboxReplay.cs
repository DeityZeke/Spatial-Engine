using System.Diagnostics;
using System.IO;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using Godot;
using SpatialLab;

public partial class SandboxLab
{
    private long _constructionTicks;
    private SandboxMeshWork _initialMesh;
    private readonly List<(SandboxEditResult Edit, long WindBinding, SandboxMeshWork Mesh, string Stage, long Submitted)> _renderPending = new(4);
    private readonly List<EditSample> _edits = new(160);
    private readonly record struct RefreshSample(string Stage, double AtMs, SandboxMeshWork Work);
    private readonly List<RefreshSample> _refreshes = new(192);
    private readonly List<(long Start, long End)> _faceIntervals = [];
    private SandboxWindowsTiming.TimerPeriod? _replayTimer;
    private readonly record struct BatchSample(string Stage, double StartMs, double ConsumerMs, double SampleMs,
        double IntegrationMs, double PresentationMs, long TotalTracerRays, long Unresolved);
    private readonly List<BatchSample> _batches = [];
    private readonly List<FrameSample> _frames = new(4096);
    private readonly List<ServiceSample> _service = new(8192);
    private readonly List<HostSample> _host = new(90);
    private readonly Process _process = Process.GetCurrentProcess();
    private SandboxPauseTrace? _pauseTrace;
    private string? _run;
    private string _stage = "warmup";
    private long _runStart, _previousFrame;
    private DateTime _utcStart;
    private double _nextAction, _nextMemory, _duration = 45;
    private int _sequence;
    private bool _measuring, _retired;
    private HostSample _startSample, _steadyEnd;
    private long _initialTracerQueries;
    private object? _steadyBacking;
    private List<SandboxRayInput>? _rayInputs;
    private SandboxHostDiagnostic? _diagnostic;
    private readonly record struct SandboxRayInput(VoxelRay Ray, RayQuery Query, int? Depth, int Work, long Revision,
        RayProof Proof, QueryStop Stop, GridPoint? Cell);

    private OccupancyView RecordOccupancyRays(OccupancyView source) => new(new OccupancyRayRecording(source, AddRay));

    private void AddRay(VoxelRay ray, RayQuery query, int? depth, int work, long revision, OccupancyRayResult result)
    {
        if (_rayInputs is not { Count: < 8192 } inputs || !_measuring || query != RayQuery.Closest) return;
        inputs.Add(new(ray, query, depth, work, revision, result.Proof, result.Stop, result.Candidate?.Cell));
    }

    private readonly record struct FrameSample(string Stage, double ElapsedMs, double GodotDeltaMs, double FrameMs, double ScriptMs,
        double SelectionMs, double UpdateMs, double PublishMs, double ConsumerMs, double HudMs);
    private readonly record struct ServiceSample(string Stage, double AtMs, bool Update, double Milliseconds, int Evolved, int Retired,
        int SubmittedEdits, bool Changed);
    private readonly record struct EditSample(string Stage, double AtMs, int Changed, double MutationMs, double WindBindingMs,
        int Rebuilt, int Classifications, int Enumerations, int PointQueries, int Vertices, double ReadMs, double SurfaceMs,
        double BuildMs, double SubmitMs, double UntilSubmissionMs, double UntilPostDrawMs);
    private readonly record struct HostSample(string Stage, double ElapsedMs, long Allocated, long Managed, long LastGcHeap,
        long LastGcCommitted, long WorkingSet, long PrivateBytes, double ProcessCpuMs, int Gen0, int Gen1, int Gen2, double TotalPauseMs,
        int Active, int DynamicCells, int Owners, int Held, double OldestHeldMs, long Updates, long Publications, long SelectionRays,
        double SelectionMs, long WindSamples, long WindRays, double WindMs, long FlowSamples, double FlowMs);

    private void StartAutomation()
    {
        if (Option("--sandbox-wind-study") is { } study)
        {
            // This deterministic replay owns its ticks, including the frame pending after Quit.
            SetProcess(false);
            Callable.From(() => RunWindStudy(study)).CallDeferred();
            return;
        }
        if (Arguments.Contains("--verify-sandbox") || Arguments.Contains("--verify-sandbox-rendered"))
        {
            Callable.From(VerifyAutomation).CallDeferred();
            return;
        }
        _run = Option("--sandbox-run");
        if (_run is null) return;
        if (DisplayServer.GetName() == "headless" || _run is not ("ordinary" or "expanded" or "movement" or "stress-current" or "stress-held"))
        {
            GD.PushError("Sandbox performance evidence requires a graphical host and ordinary, movement, stress-current or stress-held.");
            GetTree().Quit(1);
            return;
        }
        if ((_run == "expanded") != _expanded || _terrainOnly && !_expanded)
            throw new ArgumentException("Match the expanded replay to the expanded fixture.");
        if (!double.TryParse(Option("--sandbox-seconds") ?? "45", System.Globalization.CultureInfo.InvariantCulture, out _duration) ||
            !double.IsFinite(_duration) || _duration is < 5 or > 180)
        {
            GD.PushError("Use --sandbox-seconds with a duration between 5 and 180 seconds.");
            GetTree().Quit(1);
            return;
        }
        Engine.MaxFps = 60;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (!Arguments.Contains("--sandbox-clean")) _pauseTrace = new();
        if (Arguments.Contains("--sandbox-overlap"))
            _terrain.ReportSurface = sample =>
            {
                if (_measuring && !_retired) _faceIntervals.Add((sample.Started, sample.Finished));
            };
        if (_expanded && _pauseTrace is not null) _runtime = new(false,true);
        _replayTimer = new(Arguments.Contains("--sandbox-timer1") ? 1u : 0u);
        if (Option("--sandbox-diagnostic") is { } mode)
        {
            if ((_run == "ordinary" && mode is not ("surface" or "surface-timer1")) ||
                (_run != "ordinary" && mode != "allocation"))
            {
                GD.PushError("Use surface diagnostics with ordinary, or allocation diagnostics with stress.");
                GetTree().Quit(1);
                return;
            }
            _diagnostic = new(mode);
            if (_diagnostic.ObserveSurface) _terrain.ReportSurface = sample => _diagnostic.RecordSurface(sample, _stage);
        }
        if (_run is "stress-current" or "stress-held")
        {
            _advanceHz = _publishHz = 60;
            _environment.StartStress();
        }
        var delay = GetTree().CreateTimer(5);
        delay.Timeout += BeginRun;
    }

    private void BeginRun()
    {
        _measuring = true;
        if (Option("--sandbox-ray-capture") is not null) _rayInputs = new(8192);
        _runStart = Stopwatch.GetTimestamp();
        _utcStart = DateTime.UtcNow;
        _diagnostic?.Begin(_runStart, _utcStart);
        _runtime?.Begin(_utcStart);
        if (_run == "ordinary") _batches.EnsureCapacity((int)(_duration * ConsumerHz) + 128);
        _stage = _run switch { "expanded" => "stationary", "ordinary" => "A-navigation", "movement" => "movement", _ => "stress" };
        _initialTracerQueries = _environment.FlowQueries;
        _startSample = SampleHost(0);
        _host.Add(_startSample);
        _nextMemory = 1;
        _nextAction = _run switch { "ordinary" => _duration / 5, "movement" => 0, _ => 2 };
    }

    private void ReplayFrame()
    {
        if (!_measuring) return;
        double seconds = Stopwatch.GetElapsedTime(_runStart).TotalSeconds;
        if (seconds >= _duration && !_retired)
        {
            _steadyEnd = SampleHost(seconds * 1000);
            _host.Add(_steadyEnd);
            if (_run == "ordinary") _steadyBacking = _environment.DiagnosticBacking();
            _runtime?.End(DateTime.UtcNow);
            _diagnostic?.End(_environment);
            _stage = "retirement";
            _retired = true;
            if (_run is "stress-current" or "stress-held") _environment.RetireStress();
            _environment.RemoveManual();
            _environment.ClearHistory();
        }
        if (_retired && seconds >= _duration + 12)
        {
            FinishRun(seconds);
            return;
        }
        if (seconds >= _nextMemory)
        {
            _nextMemory = Math.Floor(seconds) + 1;
            _host.Add(SampleHost(seconds * 1000));
        }
        if (_retired) return;
        if (_run == "expanded") ExpandedFrame(seconds);
        else if (_run == "movement")
        {
            if (seconds < _nextAction) return;
            _nextAction += .5;
            int index = _sequence++ % 6;
            _stage = index < 3 ? "movement" : "teleport";
            Vector3 destination = index switch
            {
                0 => new(31, 20, 29), 1 => new(32, 20, 29), 2 => new(40, 20, 40),
                3 => new(-40, 20, -40), 4 => new(2048, 20, 2048), _ => new(24, 20, 29)
            };
            ViewFrom(destination, new(-4, 0, -1));
        }
        else if (_run == "ordinary") OrdinaryFrame(seconds);
        else if (seconds >= _nextAction)
        {
            _nextAction += 2;
            AimBlock(SandboxWorld.LocalEdit, (_sequence++ & 1) == 0);
        }
    }

    private void OrdinaryFrame(double seconds)
    {
        string stage = (seconds / _duration) switch
        {
            < .2 => "A-navigation", < .4 => "B-local", < .6 => "C-seams", < .8 => "D-door", _ => "E-environment"
        };
        if (_stage != stage)
        {
            _stage = stage;
            _sequence = 0;
            _nextAction = seconds;
        }
        if (stage == "A-navigation")
            ViewFrom(new(20 + 4 * Mathf.Cos((float)seconds * .6f), 18, 21 + (float)seconds * .8f), new(-4, 0, -1));
        else if (seconds >= _nextAction)
            OrdinaryAction(seconds);
    }

    private void OrdinaryAction(double seconds)
    {
        _nextAction = seconds + .62;
        int n = _sequence++;
        switch (_stage)
        {
            case "B-local": AimBlock(SandboxWorld.LocalEdit, (n & 1) == 0); break;
            case "C-seams":
                var p = (n & 2) == 0 ? SandboxWorld.RenderSeamEdit : SandboxWorld.SeamEdit;
                AimBlock(p, (n & 1) == 0);
                break;
            case "D-door":
                ViewFrom(new(-22, 3.6f, -1.5f), new(-13, 2.4f, -1.5f));
                ChangeDoor(!DoorClosed);
                break;
            case "E-environment":
                if (n == 0) _environment.StartDemo();
                if (n == 2) _environment.Move(1, new(-5.5, 2.5, 3.5));
                AimBlock(SandboxWorld.LocalEdit, _world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Empty);
                ViewFrom(new(-21, 7, 14), new(-8, 1, -1));
                break;
        }
    }

    private void AimBlock(GridPoint cell, bool occupy)
    {
        Vector3 center = SandboxTerrain.Position(cell) + Vector3.One * .5f;
        ViewFrom(center + new Vector3(0, 7, 0), center - new Vector3(0, .5f, .001f));
        EditFromAim(occupy);
    }

    private void RecordFrame(long start, double elapsed, long ray, long update, long publish, long consumer, long hud)
    {
        if (!_measuring) return;
        double frame = _previousFrame == 0 ? elapsed * 1000 : Ms(start - _previousFrame);
        _previousFrame = start;
        _frames.Add(new(_stage, Ms(start - _runStart), elapsed * 1000, frame, Ms(Stopwatch.GetTimestamp() - start),
            Ms(ray), Ms(update), Ms(publish), Ms(consumer), Ms(hud)));
    }

    private void RecordService(bool update, long start, long ticks)
    {
        if (!_measuring) return;
        _service.Add(new(_stage, Ms(start + ticks - _runStart), update, Ms(ticks), update ? _environment.LastStep.Evolved : 0,
            update ? _environment.LastStep.Retired : 0, update ? 0 : _environment.LastPublication.SubmittedEdits,
            !update && _environment.LastPublication.Changed));
    }

    private void RecordEdit(SandboxEditResult edit, long windBinding)
    {
        if (DisplayServer.GetName() != "headless")
            _renderPending.Add((edit, windBinding, _meshWork, _stage, Stopwatch.GetTimestamp()));
    }

    private void Presented()
    {
        if (_renderPending.Count == 0) return;
        long present = Stopwatch.GetTimestamp();
        foreach (var (edit, wind, mesh, stage, submitted) in _renderPending)
        {
            _editLatency = present - edit.Started;
            if (!_measuring) continue;
            _edits.Add(new(stage, Ms(edit.Started - _runStart), edit.Changed, Ms(edit.MutationTicks), Ms(wind), mesh.Regions,
                mesh.Classifications, mesh.Enumerations, mesh.PointQueries, mesh.UploadedVertices,
                Ms(mesh.OccupancyTicks), Ms(mesh.SurfaceTicks), Ms(mesh.BuildTicks), Ms(mesh.SubmitTicks),
                Ms(submitted - edit.Started), Ms(_editLatency)));
        }
        _renderPending.Clear();
    }

    private HostSample SampleHost(double elapsedMs)
    {
        _process.Refresh();
        var memory = GC.GetGCMemoryInfo();
        var env = _environment;
        var active = env.Active;
        return new(_stage, elapsedMs, GC.GetTotalAllocatedBytes(true), GC.GetTotalMemory(false), memory.HeapSizeBytes,
            memory.TotalCommittedBytes, _process.WorkingSet64, _process.PrivateMemorySize64, _process.TotalProcessorTime.TotalMilliseconds,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalPauseDuration().TotalMilliseconds,
            active.ActiveCount, active.RepresentedCells, active.Acquire().DynamicOwners, env.Held, env.OldestHeldMs,
            env.Updates, env.Publications, _queries, Ms(_selectionTicks), env.WindSamples, env.WindRays, Ms(env.WindTicks),
            env.FlowSamples, Ms(env.FlowTicks));
    }

    private void FinishRun(double seconds)
    {
        _measuring = false;
        _host.Add(SampleHost(seconds * 1000));
        var end = DateTime.UtcNow;
        var activeFrames = _frames.Where(f => f.Stage != "retirement").ToArray();
        var activeService = _service.Where(s => s.Stage != "retirement").ToArray();
        _replayTimer!.Dispose();
        var report = new
        {
            Implementation = Option("--sandbox-revision"), Responsive = _environment.Responsive,
            Batches = _batches, FlowBacking = _steadyBacking, InitialTracerQueries = _initialTracerQueries,
            WindSeed = 713, FlowSeed = 291, SandboxEnvironment.FlowParticles, SandboxEnvironment.WindParticles,
            VSync = DisplayServer.WindowGetVsyncMode().ToString(),
            Settings = new { Backend = _backend, Expanded = _expanded, TerrainOnly = _terrainOnly, _world.Bounds,
                Seed = _expanded ? SandboxExpanded.SeedId : 0, _world.Occupied, Ownership = _backend == "mutable" ? "mutable" : "published",
                PauseTrace = _pauseTrace is not null, FaceTrace = _terrain.ReportSurface is not null, Seconds = _duration, Arguments },
            RuntimeEvents = _runtime?.Summary(), Native = _native,
            Workload = _run, Size = _expanded ? new SandboxSize(1024000,256000,1024000) : _size, StartedUtc = _utcStart, EndedUtc = end,
            Godot = Engine.GetVersionInfo()["string"].AsString(), Device = RenderingServer.GetVideoAdapterName(),
            Renderer = RenderingServer.GetCurrentRenderingMethod(), Processor = OS.GetProcessorName(),
            Os = RuntimeInformation.OSDescription, Runtime = RuntimeInformation.FrameworkDescription,
            ManagedDebugging = typeof(SandboxLab).Assembly.GetCustomAttributes(typeof(DebuggableAttribute), false)
                .Cast<DebuggableAttribute>().Select(x => x.DebuggingFlags.ToString()).ToArray(),
            ServerGc = GCSettings.IsServerGC, GcLatency = GCSettings.LatencyMode.ToString(),
            RuntimeOverrides = new[] { "DOTNET_TieredCompilation", "DOTNET_TieredPGO", "DOTNET_gcConcurrent", "DOTNET_gcServer" }
                .ToDictionary(x => x, System.Environment.GetEnvironmentVariable),
            FrameCap = Engine.MaxFps, Viewport = GetViewport().GetVisibleRect().Size.ToString(), _advanceHz, _publishHz, ConsumerHz,
            ConstructionMs = Ms(_constructionTicks), InitialMesh = _initialMesh, TickFrequency = Stopwatch.Frequency,
            Refreshes = _refreshes, Timer = new { Scoped = Arguments.Contains("--sandbox-timer1"),
                _replayTimer.Before, _replayTimer.During, _replayTimer.After },
            FaceIntervals = _faceIntervals.Select(x => new { AtMs = Ms(x.Start - _runStart), DurationMs = Ms(x.End - x.Start) }).ToArray(),
            Summary = new
            {
                ActiveScript = Stats(activeFrames.Select(f => f.ScriptMs)), DeadlineMisses = activeFrames.Count(f => f.FrameMs > 1000d/60),
                ScriptOverruns = activeFrames.Count(f => f.ScriptMs > 1000d/60),
                Start = _startSample, SteadyEnd = _steadyEnd, Final = _host[^1],
                Frame = Stats(activeFrames.Select(f => f.FrameMs)), Update = Stats(activeService.Where(s => s.Update).Select(s => s.Milliseconds)),
                Publish = Stats(activeService.Where(s => !s.Update).Select(s => s.Milliseconds)), EditToPostDraw = Stats(_edits.Select(e => e.UntilPostDrawMs))
            },
            Stages = _frames.GroupBy(f => f.Stage).Select(g => new
            {
                g.Key, Frame = Stats(g.Select(f => f.FrameMs)), Script = Stats(g.Select(f => f.ScriptMs)),
                SelectionMs = g.Sum(f => f.SelectionMs), UpdateMs = g.Sum(f => f.UpdateMs), PublishMs = g.Sum(f => f.PublishMs),
                ConsumerMs = g.Sum(f => f.ConsumerMs), HudMs = g.Sum(f => f.HudMs)
            }).ToArray(),
            Pauses = _pauseTrace?.Summary(_utcStart, end), Hosts = _host, Frames = _frames, Services = _service, Edits = _edits,
            Diagnostics = _diagnostic?.Finish()
        };
        WriteJson(Option("--sandbox-output") ?? $"sandbox-{_run}.json", report);
        if (Option("--sandbox-ray-capture") is { } rayPath && _rayInputs is not null)
            WriteJson(rayPath, _rayInputs);
        _pauseTrace?.Dispose();
        _run = null;
        GD.Print($"PASS sandbox rendered workload {report.Workload} ({activeFrames.Length} frames)");
        GetTree().Quit();
    }

    private static object Stats(IEnumerable<double> values)
    {
        var ordered = values.Order().ToArray();
        return new { Count = ordered.Length, Median = Quantile(.5), P95 = Quantile(.95), P99 = Quantile(.99), Maximum = Quantile(1) };
        double Quantile(double p) => ordered.Length == 0 ? 0 : ordered[(int)Math.Ceiling(p * ordered.Length) - 1];
    }

    private static void WriteJson(string output, object report)
    {
        string file = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(report));
    }
}
