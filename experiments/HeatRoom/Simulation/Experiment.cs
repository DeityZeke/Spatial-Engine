using System.Diagnostics;
using static HeatRoom.Room;
using static HeatRoom.Flow;
using static System.Diagnostics.Stopwatch;

namespace HeatRoom;

readonly record struct Reading(double Min, double Mean, double Max, double Floor, double Ceiling,
    double Near, double Far, double RemoteFloor, double WallMean, double WallMax, double Fill,
    double Rise, double AirJ, double LinerJ, double ErrorJ)
{
    public static Reading Observe(Room room, Flow f)
    {
        double sum = 0, min = double.MaxValue, max = 0, rise = 0, low = 0, high = 0, far = 0, remoteFloor = 0;
        int warm = 0;
        foreach (int i in room.Air)
        {
            double t = f.T[i];
            sum += t;
            min = Math.Min(min,t);
            max = Math.Max(max,t);
            if (t >= 1) warm++;
            rise = Math.Max(rise, f.V[i]);
        }
        for (int z = 0; z < Z; z++)
        for (int x = 0; x < X; x++)
        {
            low += f.T[At(x,0,z)];
            high += f.T[At(x,Y-1,z)];
            if (x >= X-2)
            {
                far += f.T[At(x,Y-1,z)];
                remoteFloor += f.T[At(x,0,z)];
            }
        }
        double wall = 0, wallMax = 0;
        foreach (double t in f.Wall)
        {
            wall += t;
            wallMax = Math.Max(wallMax,t);
        }
        double airJ = sum*Capacity, linerJ = wall*LinerCapacity;
        double error = Math.Abs(f.InputJ - f.LostJ - airJ - linerJ);
        if (!(error < 0.01 && min >= -1e-8))
            throw new InvalidDataException($"Energy error {error} J, minimum {min} K above ambient");
        return new(min, sum/Count, max, low/(X*Z), high/(X*Z), f.T[At(5,Y-1,5)],
            far/(2*Z), remoteFloor/(2*Z), wall/f.Wall.Length, wallMax, 100.0*warm/Count, rise,
            airJ, linerJ, error);
    }

    public bool Equal(double rate) => Min >= TargetRise-0.5 && Max <= TargetRise+0.5
        && Max-Min <= 0.9 && Math.Abs(rate) <= 0.002;
}

enum Phase { Rise, Spread, Fill, Accumulate, Settle, Hold, Cool }
readonly record struct Sample(int Tick, Phase Phase, double Power, Reading R, double Rate,
    double Input, double Loss, double ToWall, double Outside, double Weight, double Divergence,
    int Sweeps, long Momentum, long Pressure, long Transport, long Surface, long Observe, long Total);
record Milestone(string Name, Sample S);
record Frame(double Time, string Phase, double Watts, double Mean, double Min, double Max, double Wall,
    double Fill, double Rise, int[] Front, int[] Across, int[] Up, int[] Top);
record Resources(int Tick, double WallSeconds, double CpuSeconds, long WorkingSet, long Private,
    long Managed, long Allocated);

sealed class Experiment(int hz)
{
    public readonly int Hz = hz;
    public readonly List<Sample> Data = new(hz*16000);
    public readonly List<Milestone> Events = [];
    public readonly List<Frame> Frames = [];
    public readonly List<Resources> Memory = [];
    public double SetupMs, Seconds, Cpu;
    public long PeakRam;
    public int OffTick, HoldTick, Resets;
    public Sample Off => Data[OffTick-1];
    public Sample End => Data[^1];
    public double Time(Sample s) => (double)s.Tick/Hz;
    public double Cooling => (double)(End.Tick-OffTick)/Hz;

    public void Run()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        var allocated = GC.GetTotalAllocatedBytes();
        long start = GetTimestamp();
        void Snapshot(int tick)
        {
            process.Refresh();
            Memory.Add(new(tick, GetElapsedTime(start).TotalSeconds,
                (process.TotalProcessorTime-cpuStart).TotalSeconds, process.WorkingSet64,
                process.PrivateMemorySize64, GC.GetTotalMemory(false), GC.GetTotalAllocatedBytes()-allocated));
        }
        Snapshot(0);
        var room = new Room();
        var f = new Flow(room, 1.0/Hz);
        var previous = Reading.Observe(room, f);
        var phase = Phase.Rise;
        Events.Add(new("Heater on", new Sample { Power = MaximumPower }));
        Capture(f, 0, phase, MaximumPower, previous);
        SetupMs = GetElapsedTime(start).TotalMilliseconds;
        int nextFill = 0;
        int[] fillMarks = [10, 50, 90, 100];
        bool floor = false, half = false, nearAmbient = false;
        for (int tick = 1; tick <= 21600*Hz; tick++)
        {
            long t0 = GetTimestamp();
            var interval = phase;
            double watts = phase switch
            {
                Phase.Cool => 0,
                Phase.Settle or Phase.Hold => 12,
                _ => Math.Clamp(f.ToWallW + 600*(TargetRise+0.3-previous.Mean), 12, MaximumPower)
            };
            f.Step(watts);
            long physics = GetTimestamp();
            var r = Reading.Observe(room,f);
            double rate = (r.Mean-previous.Mean)*Hz;
            previous = r;
            var s = new Sample(tick, interval, watts, r, rate, f.InputJ, f.LostJ, f.ToWallW, f.OutsideW,
                f.MaxWeight, f.MaxDivergence, f.Sweeps, f.MomentumTime, f.ProjectionTime,
                f.TransportTime, f.SurfaceTime, GetTimestamp()-physics, 0);

            int before = Events.Count;
            if (phase == Phase.Rise && r.Near >= 0.25)
            {
                Events.Add(new("Plume at ceiling", s));
                phase = Phase.Spread;
            }
            if (phase == Phase.Spread && r.Far >= 0.25)
            {
                Events.Add(new("Far ceiling warmed", s));
                phase = Phase.Fill;
            }
            if (!floor && r.RemoteFloor >= 0.25)
            {
                Events.Add(new("Far floor warmed", s));
                floor = true;
            }
            while (nextFill < fillMarks.Length && r.Fill >= fillMarks[nextFill])
            {
                Events.Add(new($"{fillMarks[nextFill++]}% at 21 °C", s));
                if (r.Fill == 100) phase = Phase.Accumulate;
            }
            if (phase == Phase.Accumulate && r.WallMean >= 3.3)
            {
                Events.Add(new("Trim to 12 W", s));
                phase = Phase.Settle;
            }
            if (phase is Phase.Settle or Phase.Hold)
            {
                if (!r.Equal(rate))
                {
                    if (phase == Phase.Hold) { Resets++; Events.Add(new("Hold reset", s)); }
                    phase = Phase.Settle;
                }
                else if (phase == Phase.Settle)
                {
                    HoldTick = tick;
                    Events.Add(new("All cells in balance", s));
                    phase = Phase.Hold;
                }
                else if (tick-HoldTick == 2*Hz)
                {
                    OffTick = tick;
                    Events.Add(new("Heater off", s));
                    phase = Phase.Cool;
                }
            }
            if (interval == Phase.Cool && !half && r.Mean <= Off.R.Mean*0.5)
            {
                Events.Add(new("Mean excess halved", s));
                half = true;
            }
            if (phase == Phase.Cool && !nearAmbient && r.Max <= 1)
            {
                Events.Add(new("All air below 21 °C", s));
                nearAmbient = true;
            }
            bool done = phase == Phase.Cool && Math.Max(r.Max,r.WallMax) <= 0.1;
            if (done) Events.Add(new("Ambient tolerance", s));
            Data.Add(s with { Total = GetTimestamp()-t0 });

            // Store actual fields at dense early times and sparsely during the long tail.
            int stride = phase switch
            {
                Phase.Hold => 1,
                Phase.Cool => tick-OffTick <= Hz*30 ? Hz : 40*Hz,
                Phase.Settle => Hz,
                _ => tick <= 30*Hz ? 1 : tick <= 120*Hz ? Hz : 10*Hz
            };
            if (tick%stride == 0 || Events.Count != before)
                Capture(f, (double)tick/Hz, phase, phase == Phase.Cool ? 0 : phase == Phase.Settle ? 12 : watts, r);
            if (tick%1000 == 0 || done) Snapshot(tick);
            if (done)
            {
                Seconds = GetElapsedTime(start).TotalSeconds;
                Cpu = Memory[^1].CpuSeconds;
                PeakRam = process.PeakWorkingSet64;
                Check();
                return;
            }
        }
        throw new InvalidDataException($"Timeout in {phase}");
    }

    void Check()
    {
        int First(Func<Sample,bool> test) => Data.First(test).Tick;
        if (First(s=>s.R.Near>=0.25) >= First(s=>s.R.Far>=0.25)
            || First(s=>s.R.Far>=0.25) >= First(s=>s.R.RemoteFloor>=0.25)
            || OffTick-HoldTick != 2*Hz || Data.Any(s=>s.Tick >= HoldTick && s.Tick <= OffTick
                && !s.R.Equal(s.Rate)) || Data.Any(s=>(s.Tick<=OffTick) != (s.Power>0))
            || Data.Any(s=>s.Tick>OffTick && s.Input!=Off.Input))
            throw new InvalidDataException("Arrival, hold or shutdown failed");
    }

    void Capture(Flow f, double time, Phase phase, double watts, Reading r)
    {
        int[] front = new int[X*Y], u = new int[X*Y], v = new int[X*Y], top = new int[X*Z];
        for (int y = 0; y < Y; y++)
        for (int x = 0; x < X; x++)
        {
            int i = At(x,y,5), j = x+y*X;
            front[j] = (int)Math.Round(f.T[i]*1000);
            u[j] = (int)Math.Round(500*(f.U[i]+f.U[i-1]));
            v[j] = (int)Math.Round(500*(f.V[i]+f.V[i-Row]));
        }
        for (int z = 0; z < Z; z++)
        for (int x = 0; x < X; x++)
            top[x+z*X] = (int)Math.Round(f.T[At(x,Y-1,z)]*1000);
        Frames.Add(new(time,phase.ToString(),watts,Ambient+r.Mean,Ambient+r.Min,Ambient+r.Max,
            Ambient+r.WallMean,r.Fill,r.Rise,front,u,v,top));
    }
}

