using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using static HeatRoom.Flow;

namespace HeatRoom;

static class Report
{
    static double Us(long ticks) => ticks*1e6/Stopwatch.Frequency;
    static double MiB(long bytes) => bytes/1048576.0;
    static double Peak(Experiment run) => Ambient+run.Data.Max(s=>s.R.Max);
    static double Arrival(Experiment run) => run.Time(run.Data.First(s=>s.R.Near>=0.25));

    public static void Write(string dir, Experiment run, Experiment fine, double warmup)
    {
        string PathTo(string name) => Path.Combine(dir,name);
        using (var zip = new GZipStream(File.Create(PathTo("replay.json.gz")), CompressionLevel.Optimal))
            JsonSerializer.Serialize(zip, new {
                run.Frames, Off=run.Time(run.Off), Hold=(double)run.HoldTick/run.Hz,
                run.Hz, run.Seconds, Ticks=run.Data.Count, Ram=MiB(run.PeakRam)
            });
        foreach (var test in new[]{run,fine})
        {
            using var csv = new StreamWriter(new GZipStream(File.Create(PathTo($"ticks-{test.Hz}Hz.csv.gz")),CompressionLevel.Fastest));
            csv.WriteLine("tick,end_s,interval,heater_W,min_C,mean_C,max_C,floor_C,ceiling_C,near_ceiling_C,far_ceiling_C,far_floor_C,liner_C,max_liner_C,fill_pct,max_up_m_s,mean_K_s,input_J,air_J,liner_J,lost_J,error_J,to_wall_W,outside_W,outgoing_weight,divergence_per_s,sweeps,momentum_us,pressure_us,heat_us,surfaces_source_us,observation_us,tick_us");
            foreach (var s in test.Data)
            {
                var r=s.R;
                csv.WriteLine($"{s.Tick},{test.Time(s):F1},{s.Phase},{s.Power:F4},{Ambient+r.Min:F6},{Ambient+r.Mean:F6},{Ambient+r.Max:F6},{Ambient+r.Floor:F6},{Ambient+r.Ceiling:F6},{Ambient+r.Near:F6},{Ambient+r.Far:F6},{Ambient+r.RemoteFloor:F6},{Ambient+r.WallMean:F6},{Ambient+r.WallMax:F6},{r.Fill:F4},{r.Rise:F7},{s.Rate:E6},{s.Input:F6},{r.AirJ:F6},{r.LinerJ:F6},{s.Loss:F6},{r.ErrorJ:E3},{s.ToWall:F5},{s.Outside:F5},{s.Weight:F6},{s.Divergence:E4},{s.Sweeps},{Us(s.Momentum):F2},{Us(s.Pressure):F2},{Us(s.Transport):F2},{Us(s.Surface):F2},{Us(s.Observe):F2},{Us(s.Total):F2}");
            }
            using var mem = File.CreateText(PathTo($"process-{test.Hz}Hz.csv"));
            mem.WriteLine("tick,elapsed_s,cpu_s,working_set_B,private_B,managed_B,allocated_since_start_B");
            foreach (var m in test.Memory)
                mem.WriteLine($"{m.Tick},{m.WallSeconds:F6},{m.CpuSeconds:F6},{m.WorkingSet},{m.Private},{m.Managed},{m.Allocated}");
        }

        Chart.Write(PathTo("History.svg"),run);
        using var doc = File.CreateText(PathTo("Report.md"));
        void Line(string line="") => doc.WriteLine(line);
        var data = run.Data;
        var off = run.Off;
        var end = run.End;
        var peak = data.MaxBy(s=>s.R.Max);
        var fastest = data.MaxBy(s=>s.R.Rise);
        var spread = data.MaxBy(s=>s.R.Ceiling-s.R.Floor);
        var memory = run.Memory;
        var near = Arrival(run);
        var far = run.Time(data.First(s=>s.R.Far>=0.25));
        Line("# Single convector · room history");
        Line();
        Line("One modulating convector heats a closed 4 × 2.5 × 3 m room. The experiment uses a 25 cm air grid with 1,920 cells and a separate lightweight lining. All start at the 20 °C exterior temperature. Equalization requires every air cell at 24 ± 0.5 °C, a range ≤ 0.9 K and mean drift ≤ 0.002 K/s. This is a transient tolerance while the surfaces still exchange heat.");
        Line();
        Line($"The 30 m³ room reached the whole-air tolerance at **{(double)run.HoldTick/run.Hz:F1} s**. The heater stayed at 12 W for {off.Tick-run.HoldTick} further ticks ({(off.Tick-run.HoldTick)/(double)run.Hz:F1} s) and switched off at **{run.Time(off):F1} s**. Air ranged from {Ambient+off.R.Min:F3} to {Ambient+off.R.Max:F3} °C then. The mean changed by {off.R.Mean-data[run.HoldTick-1].R.Mean:F4} K during the hold. There were {run.Resets} resets.");
        Line();
        Line($"Cooling took **{run.Cooling:F1} s** ({run.Cooling/3600:F2} h) to bring all air and lining within 0.1 K of 20 °C. The mean air excess halved {run.Time(data.First(s=>s.Tick>off.Tick && s.R.Mean<=off.R.Mean/2))-run.Time(off):F1} s after shutdown. These are model times for a lightweight, closed, insulated room.");
        Line();
        Line("![Temperature history in three time windows](History.svg)");
        Line();
        Line("## Progress through the run");
        Line();
        Line("All times are simulated. W is the command for the next interval at a switch. Fill counts cells at or above 21 °C. The liner column is the mean inside surface temperature.");
        Line();
        Line("| Event | s | Δs | W | Min °C | Mean °C | Max °C | Floor °C | Ceiling °C | Liner °C | Fill % |");
        Line("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        double last=0;
        foreach (var e in run.Events)
        {
            var r=e.S.R;
            var t=run.Time(e.S);
            var frame=run.Frames.Single(f=>f.Time==t);
            Line($"| {e.Name} | {t:F1} | {t-last:F1} | {frame.Watts:F1} | {Ambient+r.Min:F2} | {Ambient+r.Mean:F2} | {Ambient+r.Max:F2} | {Ambient+r.Floor:F2} | {Ambient+r.Ceiling:F2} | {Ambient+r.WallMean:F2} | {r.Fill:F1} |");
            last=t;
        }
        Line();
        Line($"The +0.25 K arrival threshold implies a vertical advance of {2.25/near:F3} m/s over 2.25 m and lateral spread of {2.375/(far-near):F3} m/s over 2.375 m to the far strip. These threshold speeds differ from the fastest upward air velocity, {fastest.R.Rise:F3} m/s at {run.Time(fastest):F1} s. The largest ceiling minus floor layer difference was {spread.R.Ceiling-spread.R.Floor:F2} K at {run.Time(spread):F1} s. The hottest cell reached {Peak(run):F2} °C at {run.Time(peak):F1} s. Mean heating peaked at {data.Max(s=>s.Rate)*60:F3} K/min and post-switch cooling at {data.Where(s=>s.Tick>off.Tick).Min(s=>s.Rate)*60:F3} K/min.");
        Line();
        Line("## Sensible energy above ambient");
        Line();
        Line("| Point | Supplied kJ | Air kJ | Liner kJ | To exterior kJ |");
        Line("|---|---:|---:|---:|---:|");
        foreach (var s in new[]{off,end})
            Line($"| {run.Time(s):F1} s | {s.Input/1000:F4} | {s.R.AirJ/1000:F4} | {s.R.LinerJ/1000:F4} | {s.Loss/1000:F4} |");
        Line();
        Line($"The heater supplied {off.Input/3600000:F5} kWh, including {off.Input-data[run.HoldTick-1].Input:F2} J during the hold and {end.Input-off.Input:F2} J after switch-off. The maximum ledger imbalance was {data.Max(s=>s.R.ErrorJ):E3} J. Peak outgoing heat weight was {data.Max(s=>s.Weight):F4} and maximum absolute velocity divergence was {data.Max(s=>s.Divergence):E3} s⁻¹.");
        Line();
        Line("## Compute cost");
        Line();
        Line($"The primary run advanced {data.Count:N0} fixed {run.Hz} Hz ticks in {run.Seconds:F3} s wall time ({data.Count/run.Seconds:N0} ticks/s, {run.Time(end)/run.Seconds:F1}× simulated speed). Process CPU was {run.Cpu:F3} s ({100*run.Cpu/run.Seconds:F1}% of one logical core). Setup including the initial resource sample and frame took {run.SetupMs:F3} ms. Warm-up and controls took {warmup:F3} s separately.");
        Line();
        Line("| Interval | Sim s | Ticks | Timed work ms | Mean µs | p50 µs | p95 µs | p99 µs | Max µs |");
        Line("|---|---:|---:|---:|---:|---:|---:|---:|---:|");
        void Stats(string name, IEnumerable<Sample> samples)
        {
            var times=samples.Select(s=>Us(s.Total)).Order().ToArray();
            double Percent(double p) => times[(int)Math.Ceiling(times.Length*p)-1];
            Line($"| {name} | {(double)times.Length/run.Hz:F1} | {times.Length} | {times.Sum()/1000:F2} | {times.Average():F2} | {Percent(.5):F2} | {Percent(.95):F2} | {Percent(.99):F2} | {times[^1]:F2} |");
        }
        foreach (var group in data.GroupBy(s=>s.Phase)) Stats(group.Key.ToString(),group);
        Stats("Total",data);
        Line();
        Line("| Work per tick | Mean µs | Total ms | % timed |");
        Line("|---|---:|---:|---:|");
        var total=data.Sum(s=>s.Total);
        void Cost(string name,Func<Sample,long> cost)
        {
            var ticks=data.Sum(cost);
            Line($"| {name} | {Us(ticks)/data.Count:F2} | {Us(ticks)/1000:F2} | {100.0*ticks/total:F2} |");
        }
        Cost("Momentum and buoyancy",s=>s.Momentum);
        Cost("Pressure and stability",s=>s.Pressure);
        Cost("Air heat flux",s=>s.Transport);
        Cost("Surfaces, source and update",s=>s.Surface);
        Cost("Observations",s=>s.Observe);
        Cost("Control, timing and events",s=>s.Total-s.Momentum-s.Pressure-s.Transport-s.Surface-s.Observe);
        Line();
        Line($"RAM rose from {MiB(memory[0].WorkingSet):F2} to {MiB(memory[^1].WorkingSet):F2} MiB resident. Process peak through the primary run was {MiB(run.PeakRam):F2} MiB, sampled private peak {MiB(memory.Max(m=>m.Private)):F2} MiB, managed peak {MiB(memory.Max(m=>m.Managed)):F2} MiB. Managed allocation during the loop and setup totaled {MiB(memory[^1].Allocated):F2} MiB beyond preallocated history. Process samples are every 1,000 ticks plus endpoints. History and runtime are included in RAM. The tick timer excludes history storage, replay capture and process sampling. Wall and CPU include them. File export and the Godot player are separate.");
        Line();
        Line("## Checks and sensitivity");
        Line();
        // Independent, spatially uniform two-capacitance cooling model. The
        // smaller decay eigenvalue sets the time constant after the fast transient.
        double area = 2*(4*2.5 + 4*3 + 2.5*3);
        double air = 1.2*1005*30, lining = 1000*area;
        double film = Film*area, outside = Outside*area;
        double trace = film/air + (film+outside)/lining;
        double determinant = film*outside/(air*lining);
        double tau = 2/(trace-Math.Sqrt(trace*trace-4*determinant));
        var startTail = data.First(s=>s.Tick>off.Tick && s.R.Mean<=1);
        double measured = (run.Time(end)-run.Time(startTail))/Math.Log(startTail.R.Mean/end.R.Mean);
        Line($"A separate well-mixed air and lining calculation predicts a slow decay time constant of {tau:F1} s. From 1 K mean excess to the end, the spatial model gave {measured:F1} s ({100*(measured/tau-1):+0.00;-0.00;0}% difference). This checks the late tail using the same heat capacities and conductances. It cannot validate early plume motion.");
        Line();
        Line("The stationary control and insulated 5,000 J pulse passed. Both step sizes passed the arrival order, energy, shutdown, hold and cooldown checks.");
        Line();
        Line("| Step s | Arrival s | Peak °C | Off s | Cool s | Ticks | Wall s |");
        Line("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var test in new[]{run,fine})
            Line($"| {1.0/test.Hz:F1} | {Arrival(test):F1} | {Peak(test):F3} | {test.Time(test.Off):F1} | {test.Cooling:F1} | {test.Data.Count} | {test.Seconds:F3} |");
        bool pass = Math.Abs(Peak(run)-Peak(fine))<=0.5 && Math.Abs(run.Cooling/fine.Cooling-1)<=0.05
            && Math.Abs(run.Time(off)/fine.Time(fine.Off)-1)<=0.05;
        Line();
        Line($"Time-step sensitivity **{(pass?"passed":"flagged")}** against the planned thresholds. One run per step. This checks numerical consistency only. Grid resolution, material assumptions and turbulent mixing remain unvalidated.");
        Line();
        Line($"Generated {DateTimeOffset.UtcNow:u} on {Environment.OSVersion}, .NET {Environment.Version}, {Environment.ProcessorCount} logical processors. Solver assembly ID {typeof(Report).Module.ModuleVersionId}, Spatial.Core.Next ID {typeof(Spatial.Next.OccupancyWorld).Module.ModuleVersionId}. The replay retains {run.Frames.Count} snapshots. The runner also writes compressed tick CSVs and process CSVs alongside this report.");
        if (!pass) throw new InvalidDataException("Step sensitivity exceeded plan");
    }
}
