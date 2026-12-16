using System.Diagnostics;
using Godot;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Wind;
using SpatialLab.Scaling;
using Velocity = System.Numerics.Vector3;

// One-second buckets. Only populated in the headless study, never in ordinary interactive frames.
internal sealed class WindInterval
{
    public long CyanRays, AmberRays, Regions, FineReads, Visits, BeamPlanes, Splits, Merges, Neighbors, Edges, Approach;
    public double Supplied, Damped;
    public long Builds, Reuse, DirectBindings, DirectSamples, FlowSamples, FieldSamples, SolidSamples, Writes;
    public long Selection, Edits, Updates, Publishes, Changed, Frames, Batches;
    // The original periodic particles have no collision phase. HUD drawing is excluded here.
    public long Collision => 0;
    public long Hud => 0;
    public long ShadowRays, RootProbes, NodeVisits, ChildTests, TerminalLoads, LocalSteps;
    public long Eligible, Adjusted, Recovery, Exchanges, Starts, Resets, Expired, Cut, Live, Fallback, CueWrites;
    public long Candidates, GeometryRejected, Inactive, Equal, Tiny, Modified, RecoveryOnly, MixingPlanes, Scanned;
    public long[] Magnitudes = [];
    public long Scratch, InitTicks, WriteTicks;
    public List<long>? BuildTimes, HandOff, Available;
    public int PeakBeams, OutletBeams;
    public long Rays => CyanRays + AmberRays;
    public long GeometryCalls => Rays + Regions + FineReads;
    public WindTiming Prepare, Sample, Integrate, SelectionCost;

    public void Built(SweepWork work)
    {
        if (work.Classified != 131072 || work.Writes != work.Classified || work.AreaError != 0 ||
            work.Failure != null || work.Queries < work.FineReads) throw new InvalidOperationException("Incomplete field");
        Builds++;
        BuildTimes?.Add(work.PrepareTicks);
        HandOff?.Add(work.PublishTicks);
        Eligible+=work.EligibleApproach;
        Adjusted+=work.Adjusted;
        Recovery+=work.Recovery;
        CueWrites+=work.CueWrites;
        Exchanges+=work.Exchanges;
        Starts+=work.Starts;
        Resets+=work.Resets;
        Expired+=work.Expired;
        Cut+=work.Cut;
        Live+=work.Live;
        Scratch=work.ScratchBytes;
        InitTicks+=work.InitializeTicks;
        WriteTicks+=work.WriteTicks;
        Candidates+=work.Candidates;
        GeometryRejected+=work.GeometryRejected;
        Inactive+=work.Inactive;
        Equal+=work.Equal;
        Tiny+=work.Tiny;
        Modified+=work.Modified;
        RecoveryOnly+=work.RecoveryOnly;
        MixingPlanes+=work.MixingPlanes;
        Scanned+=work.Scanned;
        if(work.Magnitudes.Length>0)
        {
            if(Magnitudes.Length==0) Magnitudes=new long[6];
            for(int i=0;i<6;i++) Magnitudes[i]+=work.Magnitudes[i];
        }
        Regions += work.Queries - work.FineReads;
        FineReads += work.FineReads;
        Visits += work.Visits;
        BeamPlanes += work.BeamPlanes;
        Supplied += work.Supplied;
        Damped += work.Damped;
        Splits += work.Splits;
        Merges += work.Merges;
        Neighbors += work.NeighborChecks;
        Edges += work.Edges;
        Approach += work.Lookups;
        Writes += work.Writes;
        PeakBeams = Math.Max(PeakBeams,work.PeakBeams);
        OutletBeams = work.OutletBeams;
    }
}

internal struct WindTiming
{
    public bool WallOnly;
    public long Ticks;
    public long? Cpu100Ns;
    public ulong? Cycles;
    private long _started;
    private SandboxWindowsTiming.ThreadSample _thread;

    public void Start()
    {
        if(!WallOnly) _thread = SandboxWindowsTiming.ReadThread();
        _started = Stopwatch.GetTimestamp();
    }

    public void End()
    {
        Ticks += Stopwatch.GetTimestamp() - _started;
        if(WallOnly) return;
        var end = SandboxWindowsTiming.ReadThread();
        Cpu100Ns = (Cpu100Ns ?? 0) + (end.Cpu100Ns - _thread.Cpu100Ns);
        Cycles = (Cycles ?? 0) + (end.Cycles - _thread.Cycles);
    }
}

internal sealed partial class SandboxEnvironment
{
    internal sealed class WindStudy
    {
        private readonly SandboxEnvironment _env;
        private readonly bool _adaptive, _responsive, _shared;
        private readonly bool _smooth;
        private readonly SweepOptions _options;
        private readonly int _webMode;
        private WebField? _reader;
        private DownstreamWind _wind = new();
        private readonly DomainPoint[] _points;
        private readonly Velocity[] _positions, _velocity;
        private readonly AirSample[] _air;
        private readonly FlowSample[] _amber = new FlowSample[FlowParticles];
        private readonly TreeRayTrace? _trace;
        private WindInterval _interval = null!;
        private OccupancyView _geometry;
        private WindDirectional _cyan = null!;
        private ActiveFlowObservation _uniform = null!;
        private WindBox _box;
        private int _axis, _outlet;
        private double _time;
        private static readonly int[] Directions = [1, 3, -1, -3, 1];

        public WindStudy(SandboxEnvironment env, string model, int population, bool shared, bool trace, bool detail=false)
        {
            _env = env;
            _adaptive = model is not ("0" or "2");
            _smooth = _adaptive && model is not ("4A" or "4B" or "raw");
            _shared = shared || _adaptive;
            _responsive = model == "2";
            _options = model switch
            {
                "4B" or "plane"=>new(Upstream:2,BlendOnly:true,Spread:16,Exterior:true),
                "blend" or "local" or "raw" or "internal" or "split" =>
                    new SweepOptions(model=="split"?BeamLayout.Split:BeamLayout.Merge,
                        Upstream:2,BlendOnly:true,Spread:model=="blend"?0:16,Exterior:model!="internal"){Local=true},
                _=>new()
            };
            if(model.StartsWith("scalar-"))
            {
                var parts=model.Split('-');
                _options=new SweepOptions(Upstream:2,BlendOnly:true,Spread:int.Parse(parts[2]),Exterior:true)
                    {Local=true,Filter=Enum.Parse<ScalarFilter>(parts[1]),
                        Windows=parts.Length==4?Enum.Parse<WindowMode>(parts[3]):WindowMode.FXA};
            }
            if(model.StartsWith("web-"))
            {
                var parts=model.Split('-');
                _webMode=int.Parse(parts[1]);
                _options=new SweepOptions(Upstream:2,Spread:int.Parse(parts[2]),Exterior:true,BlendOnly:true)
                    {Local=true,Filter=ScalarFilter.FXA,Windows=WindowMode.C};
            }
            _options=_options with {Detail=detail};
            if (trace && !_adaptive) _trace = new(0,0,expandUniformAny:false);
            _points = new DomainPoint[population];
            _velocity = new Velocity[population];
            _positions = new Velocity[population];
            _air = new AirSample[population];
            for (int i = 0; i < population; i += WindParticles+FlowParticles)
            {
                env._wind.CopyTo(_points,i);
                env._flow.CopyTo(_points,i+WindParticles);
            }
        }

        // Shadow evidence uses the identical Compact publication and proof request.
        // No trace query is issued in the two timing hosts.
        private void CheckRay(VoxelRay ray, RayQuery query, int? depth, int cap, long revision, OccupancyRayResult actual)
        {
            var trace = _trace!;
            var proof = TreeRayTraversal.Query((TreeSnapshot)_geometry.Backing,ray,query,depth,cap,trace);
            if (actual.Backing != proof || revision != _geometry.Revision) throw new InvalidOperationException("Trace mismatch");
            _interval.ShadowRays++;
            _interval.RootProbes += trace.RootProbes;
            _interval.NodeVisits += trace.NodeVisits;
            _interval.ChildTests += trace.ChildTests;
            _interval.TerminalLoads += trace.TerminalLoads;
            _interval.LocalSteps += trace.LocalSteps;
        }

        private void Bind(OccupancyView geometry, int axis)
        {
            bool direction = _axis != axis;
            if (direction)
            {
                _axis = axis;
                _box = new(-32,-8,64,32,64,axis) { Inlet = -32 };
                if (_shared)
                {
                    var source = FlowSource.Uniform(_env._lattice,_box.World(new(0,0,5)));
                    _uniform = new ActiveLocalFlow(new LocalFlowField(new FlowField(source,0,4,4))).Acquire();
                }
            }
            if (!_adaptive && (direction || !_geometry.SharesPublicationWith(geometry)))
            {
                _geometry = geometry;
                var input = _trace is null ? geometry : new OccupancyView(new OccupancyRayRecording(geometry,CheckRay));
                var field = axis == 1 ? _env._prevailing : new WindField(_env._lattice, WindSource.Constant(_box.World(new(0,0,5))),4);
                _cyan = BuildWind(input,field);
                _interval.DirectBindings++;
            }
        }

        public void Consume(OccupancyView geometry, int second, WindInterval interval)
        {
            _interval = interval;
            _time += 1.0/30;
            long prior=interval.Prepare.Ticks;
            interval.Prepare.Start();
            Bind(geometry, Directions[second/9]);
            DownstreamView? field = null;
            if (_adaptive)
            {
                SweepWork? work=null;
                if(_webMode==0) field = _wind.Bind(geometry,_uniform,_box,_options,out work);
                else if(_reader==null || !_reader.Geometry.SharesPublicationWith(geometry) || _reader.Box!=_box)
                {
                    long start=Stopwatch.GetTimestamp();
                    var scene=new WebCase("replay",_box,geometry,_uniform);
                    var capture=scene.Solve(_options.Spread,_webMode!=1);
                    WebField candidate=_webMode==1?new BlockField(capture):new WindWeb(capture,_webMode!=2);
                    work=capture.Work;
                    long ready=Stopwatch.GetTimestamp();
                    Volatile.Write(ref _reader,candidate);
                    work.PrepareTicks=ready-start;
                    work.PublishTicks=Stopwatch.GetTimestamp()-ready;
                    if(_webMode==4) _wind.Bind(geometry,_uniform,_box,_options,out _);
                }
                interval.Prepare.End();
                if (work != null)
                {
                    interval.Available?.Add(interval.Prepare.Ticks-prior);
                    interval.Built(work);
                    _outlet = work.OutletBeams;
                }
                else interval.Reuse++;
                if (_reader==null && !field!.Resolved) throw new InvalidOperationException("Wind publication");
                interval.OutletBeams = _outlet;
            }
            else interval.Prepare.End();
            interval.Sample.Start();
            if (_adaptive)
            {
                for (int i=0; i<_points.Length; i++)
                {
                    var p = _points[i];
                    _positions[i] = new((float)p.X,(float)p.Y,(float)p.Z);
                }
                if(_reader==null) field!.SamplePositions(_positions,_air);
                else for(int i=0;i<_positions.Length;i++) _air[i]=_reader.Sample(_positions[i]);
                for (int i=0; i<_air.Length; i++)
                {
                    if (_air[i].State == AirState.Unresolved) throw new InvalidOperationException("Outside study volume");
                    if (_air[i].State == AirState.Solid) interval.SolidSamples++;
                    _velocity[i] = _air[i].Velocity;
                    if (_smooth)
                    {
                        bool fallback;
                        _velocity[i]=_reader==null?WindTracks.Smooth(field!,_positions[i],_velocity[i],out fallback):
                            _reader.Smooth(_positions[i],_velocity[i],out fallback);
                        if(_webMode==4)
                        {
                            var dense=_wind.Acquire()!;
                            var expected=dense.Sample(_positions[i]);
                            var smooth=WindTracks.Smooth(dense,_positions[i],expected.Velocity,out bool f);
                            if(!WebField.Equal(_air[i],expected) || f!=fallback ||
                                !WebField.Equal(new(smooth,expected.State),new(_velocity[i],expected.State)))
                                throw new System.IO.InvalidDataException("Web replay mismatch");
                        }
                        if(fallback) interval.Fallback++;
                    }
                }
                interval.FieldSamples += _points.Length;
            }
            else
            {
                WindDirectionalWork w = default;
                for (int i=0; i<WindParticles; i++) _velocity[i] = _cyan.SampleTracked(_points[i],_time,ref w).Velocity;
                interval.CyanRays += w.Rays;
                interval.DirectSamples += w.WindSamples;
                interval.FineReads += w.PointProbes;
                var flow = _shared ? _uniform : _env.Active.Acquire();
                var amber = _points.AsSpan(WindParticles);
                if (_responsive)
                {
                    var response = new ResponsiveFlow(_cyan.Shelter.Occupancy,flow);
                    interval.AmberRays += response.SamplePositions(amber,_amber);
                    for (int i=0; i<FlowParticles; i++)
                    {
                        if (!_amber[i].Resolved) throw new InvalidOperationException("Unresolved shelter");
                        _velocity[WindParticles+i] = _amber[i].Velocity;
                    }
                }
                else flow.SamplePositions(amber,_velocity.AsSpan(WindParticles));
                interval.FlowSamples += FlowParticles;
            }
            interval.Sample.End();
            interval.Integrate.Start();
            for (int i=0; i<_points.Length; i++)
                WindAdvection.AdvanceUniform(_points.AsSpan(i,1),_velocity[i],_env._particleBounds,1.0/30);
            interval.Integrate.End();
            interval.Batches++;
        }

        public void BeginMeasurement()
        {
            // Keep warmed positions but charge a first binding and construction in every case.
            _wind = new();
            _reader=null;
            _axis = 0;
        }

        public void VerifyControl(OccupancyView geometry)
        {
            if (!_env._directional.Shelter.Occupancy.SharesPublicationWith(geometry)) _env.UpdateOccupancy(geometry);
            _env.Responsive = _responsive;
            _env.Consume(1.0/30);
            if (!_points.AsSpan(0,WindParticles).SequenceEqual(_env._wind) ||
                !_points.AsSpan(WindParticles).SequenceEqual(_env._flow))
                throw new InvalidOperationException("Particle mismatch with original sandbox consumer");
        }

        public double Checksum()
        {
            double sum = 0;
            for (int i=0; i<_points.Length; i++)
            {
                if (_points[i] != _points[i%512]) throw new InvalidOperationException("Population reuse mismatch");
                sum += _points[i].X + 3*_points[i].Y + 7*_points[i].Z;
            }
            return sum;
        }
    }
}

public partial class SandboxLab
{
    private bool _studyActive;
    private int _studyEdits;

    private void RunWindStudy(string mode)
    {
        try
        {
            if (DisplayServer.GetName() != "headless" || _expanded || _terrainOnly || _backend != "compact" ||
                _size != new SandboxSize(64,32,64) || !mode.StartsWith("scalar-") && mode is not ("directional1" or "directional2" or "directional3" or "authority1" or "authority2" or "authority3" or "weather1" or "weather2" or "weather3" or "web" or "windows1" or "windows2" or "windows3" or "forward" or "reverse" or "trace" or "check" or "local-check" or "matrix" or "round1" or "round2" or "round3"))
                throw new ArgumentException("Use headless original Compact world and forward, reverse, trace or check.");
            var rows = new List<object>();
            if(mode.StartsWith("directional")) DirectionalReplay(mode[^1]-'0',rows);
            else if(mode.StartsWith("authority")) WeatherReplay(mode[^1]-'0',rows,true);
            else if(mode.StartsWith("weather")) WeatherReplay(mode[^1]-'0',rows);
            else if(mode.StartsWith("scalar-")) ScalarReplay(mode,rows);
            else if (mode.StartsWith("windows")) WindowReplay(mode[^1]-'1',rows);
            else if (mode == "local-check") rows.Add(CheckLocalWorld());
            else if(mode=="web")
            {
                foreach(int d in new[]{16,3}) foreach(string condition in new[]{"A","B"})
                {
                    double? expected=null;
                    foreach(int id in new[]{0,1,2,3,4})
                    {
                        string name=id==0?$"scalar-FXA-{d}-C":$"web-{id}-{d}";
                        var trial=(LocalTrial)StudyCase(condition,name,512,true,false,timing:true);
                        expected??=trial.Checksum;
                        if(trial.Checksum!=expected) throw new System.IO.InvalidDataException("Replay checksum");
                        rows.Add(new{condition,d,id,trial});
                        GD.Print($"WEB {condition} {name} {trial.Builds.Length} builds");
                    }
                }
            }
            else if (mode=="matrix")
            {
                foreach(string condition in new[]{"A","B","C"})
                foreach(string model in new[]{"0","2","a3","blend","plane","local"})
                    rows.Add(StudyCase(condition,model,512,true,false,detail:true));
                foreach(string model in new[]{"0","2","raw","internal","split"})
                    rows.Add(StudyCase("B",model,512,model is not ("0" or "2"),false,detail:true));
                foreach(int size in new[]{2048,8192}) rows.Add(StudyCase("B","local",size,true,false,detail:true));
            }
            else if (mode.StartsWith("round")) LocalRound(mode,rows);
            else if (mode == "check") CheckWindVolume();
            else if (mode == "trace")
            {
                foreach (string control in new[]{"0","2"}) rows.Add(StudyCase("B",control,512,false,true));
            }
            else
            {
                string[] order = mode == "forward" ? ["0","2","4A","4B"] : ["4B","4A","2","0"];
                foreach (string condition in new[]{"A","B","C"})
                foreach (string model in order)
                    rows.Add(StudyCase(condition,model,512,condition=="C",false));
                rows.Add(StudyCase("B","2",512,true,false));
                if (mode == "forward")
                    foreach (int size in new[]{2048,8192}) rows.Add(StudyCase("B","4B",size,true,false));
            }
            var output = Option("--sandbox-output") ?? throw new ArgumentException("Specify --sandbox-output");
            var report = new {mode,Stopwatch.Frequency,process=System.Environment.ProcessId,
                godot=Engine.GetVersionInfo()["string"].AsString(),cpu=OS.GetProcessorName(),
                runtime=System.Environment.Version.ToString(),server=System.Runtime.GCSettings.IsServerGC,rows};
            System.IO.File.WriteAllText(output,System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{IncludeFields=true}));
            GD.Print($"WIND STUDY PASS {mode}");
            GetTree().Quit();
        }
        catch(Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
        }
    }

    private void CheckWindVolume()
    {
        var writer = new DownstreamWind();
        foreach (int axis in new[]{1,3,-1,-3})
        {
            var box = new WindBox(-32,-8,64,32,64,axis){ Inlet = -32 };
            var flow = new ActiveLocalFlow(new LocalFlowField(new FlowField(
                FlowSource.Uniform(_world.Lattice,box.World(new(0,0,5))),0,4,4))).Acquire();
            foreach (var options in new SweepOptions[]{new(),new(Upstream:2,BlendOnly:true,Spread:16,Exterior:true)})
            {
                var v = writer.Bind(_world.View,flow,box,options,out var work);
                new WindInterval().Built(work!);
                if (v != writer.Bind(_world.View,flow,box,options,out var repeat) || repeat != null)
                    throw new InvalidOperationException("Rebuilt unchanged field");
                for(int y=-8;y<24;y++)
                for(int x=-32;x<32;x++)
                for(int z=-32;z<32;z++)
                {
                    var sample = v.Sample(new(x+.5f,y+.5f,z+.5f));
                    if (sample.State == AirState.Unresolved || (sample.State == AirState.Solid) !=
                        (_world.View.GetCell(new(x,y,z)) == PointOccupancy.Occupied) ||
                        !(sample.Velocity.Length() <= 20.00001))
                        throw new InvalidOperationException($"World mismatch {axis} {x} {y} {z}");
                }
                if (v.Sample(box.World(new(0,0,32))).State != AirState.Unresolved ||
                    v.Sample(box.World(new(0,0,-32))).State == AirState.Unresolved)
                    throw new InvalidOperationException("Inlet boundary");
            }
            try
            {
                writer.Bind(_world.View,flow,box with { Inlet=-31 },new(),out _);
                throw new InvalidOperationException("Unaligned classification");
            }
            catch (ArgumentException) { }
        }
        GD.Print("Full signed volume PASS 1048576 cells, reuse and alignment");
        _studyActive = true;
        _stage = "A-navigation";
        _nextAction = 9;
        for(int frame=0;frame<2700;frame++) OrdinaryFrame(frame/60.0);
        if (_studyEdits != 60) throw new InvalidOperationException($"Edit schedule {_studyEdits}");
        GD.Print("Original edit schedule PASS 60 edits");
    }

    private object StudyCase(string condition,string model,int population,bool shared,bool trace,bool detail=false,bool timing=false)
    {
        if(timing || detail)
        {
            _world=new SandboxWorld(_size);
            _environment=new(_effects,_world,0,reuseDisplays:_environment);
            _environment.StartDemo();
            _environment.Advance(0);
            _environment.Publish();
            UpdateDoor(6);
        }
        else
        {
            _studyActive = false;
            ResetWorld();
        }
        _studyActive = true;
        _studyEdits = 0;
        _stage = "A-navigation";
        _nextAction = 9;
        var study = new SandboxEnvironment.WindStudy(_environment,model,population,shared,trace,detail);
        var windows = Enumerable.Range(0,45).Select(_ => new WindInterval()).ToArray();
        var warm = new WindInterval();
        if(timing || detail)
            foreach(var w in windows)
            {
                w.BuildTimes=new(3);
                w.HandOff=new(3);
                w.Available=new(3);
                w.Prepare.WallOnly=w.Sample.WallOnly=w.Integrate.WallOnly=w.SelectionCost.WallOnly=timing;
            }

        void Step(int frame,WindInterval w,bool measuring)
        {
            int second = frame/60;
            if (measuring)
            {
                long before = _queries;
                int edits = _studyEdits;
                w.SelectionCost.Start();
                if (condition == "B" || frame < 540) OrdinaryFrame(frame/60.0);
                RefreshPick();
                w.SelectionCost.End();
                w.Selection += _queries-before;
                w.Edits += _studyEdits-edits;
                w.Frames++;
            }
            if ((frame+1)%3 == 0)
            {
                _environment.Advance(.05);
                w.Updates++;
            }
            if ((frame+1)%5 == 0)
            {
                _environment.Publish();
                w.Publishes++;
                if (_environment.LastPublication.Changed) w.Changed++;
            }
            if ((frame+1)%2 == 0)
            {
                study.Consume(_world.View,condition=="C" ? second : 0,w);
                if (trace) study.VerifyControl(_world.View);
            }
        }

        for(int frame=0;frame<300;frame++) Step(frame,warm,false);
        study.BeginMeasurement();
        long cpu = _process.TotalProcessorTime.Ticks;
        int[] gc = [GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2)];
        long pause = GC.GetTotalPauseDuration().Ticks;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for(int frame=0;frame<2700;frame++) Step(frame,windows[frame/60],true);
        long elapsed = Stopwatch.GetTimestamp()-start;
        allocated = GC.GetAllocatedBytesForCurrentThread()-allocated;
        pause = GC.GetTotalPauseDuration().Ticks-pause;
        for(int i=0;i<3;i++) gc[i] = GC.CollectionCount(i)-gc[i];
        cpu = _process.TotalProcessorTime.Ticks-cpu;
        long edits = condition=="B" ? 60 : 0;
        long builds = model is "0" or "2" ? 0 : 1+edits+(condition=="C"?4:0);
        if (_studyEdits!=edits || windows.Sum(w=>w.Builds)!=builds ||
            windows.Sum(w=>w.DirectSamples+w.FlowSamples+w.FieldSamples)!=1350L*population ||
            windows.Sum(w=>w.Reuse)!=(builds>0?1350-builds:0) ||
            windows.Any(w=>w.Frames!=60 || w.Batches!=30 || w.Updates!=20 || w.Publishes!=12 ||
                trace && w.ShadowRays!=w.Rays)) throw new InvalidOperationException(
                    $"Invalid schedule {condition} {model} edits {_studyEdits} builds {windows.Sum(w=>w.Builds)}");
        if(timing) return new LocalTrial(windows.Sum(w=>w.BuildTimes!.Sum()),windows.Sum(w=>w.Prepare.Ticks),
            windows.Sum(w=>w.Sample.Ticks),elapsed,cpu,allocated,pause,gc,GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes,
            windows.SelectMany(w=>w.BuildTimes!).ToArray(),windows.SelectMany(w=>w.Available!).ToArray(),
            windows.Sum(w=>w.HandOff!.Sum()),study.Checksum());
        GD.Print($"{condition} {model} {population} rays {windows.Sum(w=>w.Rays)} calls {windows.Sum(w=>w.GeometryCalls)}");
        return new {condition,model,population,shared=shared || builds>0,elapsed,cpu,allocated,pause,gc,
            checksum=study.Checksum(),windows};
    }
}
