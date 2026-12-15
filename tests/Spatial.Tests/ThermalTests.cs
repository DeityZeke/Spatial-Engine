using System.Text.Json;
using SpatialLab;
using SpatialLab.Thermal;

internal static partial class ThermalTests
{
    private static void Save(string file, object result)
    {
        if (Environment.GetEnvironmentVariable("THERMAL_EVIDENCE") is not { } dir) return;
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,file + ".json"),JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Near(double expected, double actual, double tolerance = 1e-9)
    {
        if (!(Math.Abs(expected-actual) <= tolerance)) throw new InvalidOperationException($"Expected {expected:R}, got {actual:R}");
    }

    private static void Same(double a, double b) => Check.Equal(BitConverter.DoubleToInt64Bits(a),BitConverter.DoubleToInt64Bits(b));

    // Reconstruct joules from public temperatures using independent Neumaier summation.
    private static double VerifyEnergy(ThermalView view, double expected, double? scale = null)
    {
        var g = view.Grid;
        double sum = 0, compensation = 0;
        for (int z = 0; z < g.Depth; z++)
        for (int y = 0; y < g.Height; y++)
        for (int x = 0; x < g.Width; x++)
        {
            var position = g.Center(x,y,z);
            double term = (view.Sample(position)-20)*view.CapacityAt(position);
            double next = sum+term;
            compensation += Math.Abs(sum) >= Math.Abs(term) ? (sum-next)+term : (term-next)+sum;
            sum = next;
        }
        double tolerance = 1e-5 + 1e-10 * (scale ?? Math.Abs(expected));
        var balance = view.Measure();
        Near(expected, sum+compensation, tolerance);
        Near(expected, balance.CurrentJ, tolerance);
        Near(expected, balance.ExpectedJ, tolerance);
        Near(0, balance.BoundaryJ, 0);
        return sum+compensation-expected;
    }

    public static void Analytical()
    {
        var grid = new ThermalGrid(default,2,1,1);
        var log = new List<object>();
        double last = double.PositiveInfinity;
        foreach (double dt in new[] { 1d,.5,.25,.125 })
        {
            var f = new ThermalField(grid, p => p.X < 1 ? 40 : 20);
            for (int step = 0; step <= 20/dt; step++)
            {
                if (step > 0) f.Advance(dt);
                var v = f.Publish();
                double t = v.SimulationSeconds, exact = 30+10*Math.Exp(-.2*t);
                double hot = v.Sample(grid.Center(0,0,0)), cold = v.Sample(grid.Center(1,0,0));
                Near(30+10*Math.Pow(1-.2*dt,step),hot);
                Near(60-hot,cold);
                double error = Math.Abs(hot-exact);
                double sampledError = VerifyEnergy(v,20000);
                log.Add(new { dt,t,hot,cold,exact,error,sampledError });
                if (t == 5)
                {
                    Check.Equal(true,error < last && error < .41 && (dt != .125 || error < .05));
                    last = error;
                }
            }
            for (int i = 0; i < 150; i++) f.Advance(1);
            Near(30,f.Publish().Sample(grid.Center(0,0,0)));
        }
        Save("equalization",log);
    }

    public static void Sources()
    {
        var isolated = new ThermalField(new(default,1,1,1));
        isolated.RegisterSource(4,default,1000);
        isolated.Advance(60);
        var warm = isolated.Publish();
        Near(80,warm.Sample(default));
        VerifyEnergy(warm,60000);
        isolated.RemoveSource(4);
        isolated.Advance(600);
        VerifyEnergy(isolated.Publish(),60000);
        var g = new ThermalGrid(new(-16,-4,-4),32,8,8);
        var left = new DomainPoint(-9.5,2.5,.5);
        var right = new DomainPoint(10.5,2.5,.5);
        var log = new List<object>();
        foreach (string trace in new[] { "stationary","moving","overlap" })
        {
            var f = new ThermalField(g);
            f.RegisterSource(9,left,1000);
            if (trace == "overlap") f.RegisterSource(2,left,500);
            double expected = 0;
            for (int t = 0; t <= 120; t++)
            {
                if (t > 0)
                {
                    f.Advance(1);
                    if (t <= 60) expected += trace == "overlap" ? (t <= 30 ? 1500 : 1250) : 1000;
                }
                var v = f.Publish();
                var balance = v.Measure();
                double a = v.Sample(left), b = v.Sample(right);
                double sampledError = VerifyEnergy(v,expected);
                Near(expected,v.InjectedJ,0);
                log.Add(new { trace,t,a,b,expected,sampledError,balance,v.Substeps });
                if (t == 1) Near(trace == "overlap" ? 21.5 : 21,a);
                if (t == 30 && trace == "moving") f.MoveSource(9,right);
                if (t == 31 && trace == "moving") Check.Equal(true,a > 20 && b >= 21);
                if (t == 30 && trace == "overlap") f.SetPower(2,250);
                if (t == 60)
                {
                    f.RemoveSource(9);
                    if (trace == "overlap") f.RemoveSource(2);
                }
                if (t == 120 && trace == "stationary")
                    Check.Equal(true,a > 20 && v.Sample(left with { X = -8.5 }) > 20 && balance.MaxCelsius < 21);
            }
        }
        Save("heaters",log);
    }

    public static void Independent()
    {
        // Decimal gather in temperature space, independent from the paired energy scatter.
        var grid = new ThermalGrid(new(-4,-2,-2),4,3,2,2,800,60);
        var f = new ThermalField(grid,p => 21 + p.X + p.Y*.5 - p.Z);
        var original = f.Acquire();
        decimal[,,] state = new decimal[4,3,2];
        decimal energy = 0;
        for (int x = 0; x < 4; x++)
        for (int y = 0; y < 3; y++)
        for (int z = 0; z < 2; z++)
        {
            state[x,y,z] = 21 + (2*x-3) + (2*y-1)*.5m - (2*z-1);
            energy += (state[x,y,z]-20)*6400;
        }
        f.RegisterSource(7,new(-3,1,1),1200);
        var offsets = new (int X,int Y,int Z)[] { (1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1) };
        double maxPoint = 0, maxMean = 0;
        var region = new DomainBounds(new(-3.25,-1.5,-1),new(2.5,2.25,1.75));
        for (int step = 0; step < 64; step++)
        {
            f.Advance(.5);
            var next = new decimal[4,3,2];
            var view = f.Publish();
            decimal weighted = 0, volume = 0;
            for (int x = 0; x < 4; x++)
            for (int y = 0; y < 3; y++)
            for (int z = 0; z < 2; z++)
            {
                decimal power = (x,y,z) == (0,1,1) ? 1200 : 0;
                foreach (var d in offsets)
                {
                    int i=x+d.X, j=y+d.Y, k=z+d.Z;
                    if ((uint)i<4 && (uint)j<3 && (uint)k<2) power += 120*(state[i,j,k]-state[x,y,z]);
                }
                next[x,y,z] = state[x,y,z]+power*.5m/6400;
                var point = new DomainPoint(2*x-3,2*y-1,2*z-1);
                maxPoint = Math.Max(maxPoint,Math.Abs((double)next[x,y,z]-view.Sample(point)));
                // Independent clipped lengths along each axis of this box.
                decimal w = new decimal[] { 1.25m,2,2,.5m }[x] * new decimal[] { 1.5m,2,.25m }[y] * (z==0 ? 1 : 1.75m);
                weighted += next[x,y,z]*w;
                volume += w;
            }
            state = next;
            energy += 600;
            VerifyEnergy(view,(double)energy,1e6);
            maxMean = Math.Max(maxMean,Math.Abs((double)(weighted/volume)-view.Average(region)));
        }
        Near(0,maxPoint);
        Near(0,maxMean);
        Near(18.5,original.Sample(new(-4,-2,-2)));
        Save("decimal",new { maxPoint,maxMean,Steps=64,Cells=24 });
    }

    public static void Stability()
    {
        var log = new List<object>();
        foreach (int h in new[] { 1,2,4 })
        {
            var g = new ThermalGrid(default,5,5,5,h);
            double limit = h*h/.6;
            Near(limit,g.StableSeconds);
            var uniform = new ThermalField(g,_ => 17);
            Check.Equal(1,uniform.Advance(g.StableSeconds));
            Check.Equal(2,uniform.Advance(Math.BitIncrement(g.StableSeconds)));
            Near(17,uniform.Publish().Measure().MinCelsius,0);
            Near(17,uniform.Acquire().Measure().MaxCelsius,0);
            var pulse = new ThermalField(g,p => p == g.Center(2,2,2) ? 30 : 20);
            pulse.Advance(g.StableSeconds);
            var after = pulse.Publish();
            Near(20,after.Sample(g.Center(2,2,2)));
            Near(20+10d/6,after.Sample(g.Center(1,2,2)));
            Near(20,after.Sample(g.Center(1,1,2)));
            VerifyEnergy(after,10*g.Capacity);
            log.Add(new { h,g.StableSeconds,AtLimit=1,Above=2,after.Substeps });
        }
        Save("limits",log);
        var grid = new ThermalGrid(new(-3,-3,-3),7,7,7);
        var field = new ThermalField(grid,p => p == grid.Center(3,3,3) ? 120 : 20);
        var sustained = new List<object>();
        var prior = field.Acquire().Measure();
        for (int i = 1; i <= 10000; i++)
        {
            field.Advance(1);
            var v = field.Publish();
            var balance = v.Measure();
            Check.Equal(true,balance.MinCelsius >= prior.MinCelsius-1e-9 && balance.MaxCelsius <= prior.MaxCelsius+1e-9);
            Near(v.Sample(grid.Center(2,3,3)),v.Sample(grid.Center(3,4,3)));
            Near(v.Sample(grid.Center(1,3,3)),v.Sample(grid.Center(3,3,5)));
            double sampledError = VerifyEnergy(v,100000);
            if (i < 10 || i % 100 == 0) sustained.Add(new { i,balance,sampledError });
            prior = balance;
        }
        Near(20+100d/343,prior.MaxCelsius);
        Save("sustained",sustained);
    }

    public static void Resolution()
    {
        var profiles = new List<object>();
        var summary = new List<object>();
        double q = Math.PI/8;
        foreach (int h in new[] { 1,2,4 })
        {
            var grid = new ThermalGrid(new(-32,-8,-32),64/h,32/h,64/h,h);
            double Exact(double x, double time) => 30 + 10*Math.Exp(-.1*q*q*time) *
                (Math.Sin(q*(x+h*.5))-Math.Sin(q*(x-h*.5)))/(q*h);
            var f = new ThermalField(grid,p => Exact(p.X,0));
            for (int i = 0; i <= 128; i++)
            {
                if (i != 0) f.Advance(.5);
                if (i is not (0 or 32 or 128)) continue;
                var v = f.Publish();
                double t = v.SimulationSeconds, squared = 0, contrast = 0;
                for (int x = 0; x < grid.Width; x++)
                {
                    var p = grid.Center(x,0,0);
                    double exact = Exact(p.X,t), temperature = v.Sample(p);
                    squared += Math.Pow(temperature-exact,2);
                    contrast += Math.Pow(temperature-30,2);
                    double discrete = 30 + (Exact(p.X,0)-30)*Math.Pow(1-.2/(h*h)*Math.Pow(Math.Sin(q*h/2),2),i);
                    Near(discrete,temperature);
                    profiles.Add(new { h,t,p.X,temperature,exact });
                }
                double sampledError = VerifyEnergy(v,1310720000);
                double region = v.Average(new(new(0,-8,-32),new(4,24,32)));
                double regionalExact = 30+10*Math.Exp(-.1*q*q*t)*Math.Sin(4*q)/(4*q);
                Near(30,v.Average(grid.Bounds));
                summary.Add(new { h,t,region,regionalExact,sampledError, RmsError=Math.Sqrt(squared/grid.Width),
                    RmsContrast=Math.Sqrt(contrast/grid.Width), Balance=v.Measure() });
            }
        }
        Save("profiles",profiles);
        Save("resolution",summary);
    }

    public static void Publication()
    {
        var g = new ThermalGrid(new(-2,-2,-2),4,4,4);
        var fast = new ThermalField(g);
        var slow = new ThermalField(g);
        var cells = Enumerable.Range(0,64).Select(i => g.Center(i%4,(i/4)%4,i/16)).ToArray();
        var log = new List<object>();
        var old = slow.Acquire();
        fast.RegisterSource(1,default,1000);
        slow.RegisterSource(1,default,1000);
        var split = new double[64];
        old.SamplePositions(cells.AsSpan(0,32),split);
        ThermalView? held = null;
        for (int i = 1; i <= 60; i++)
        {
            fast.Advance(2);
            var current = fast.Publish();
            var before = slow.Acquire();
            slow.Advance(2);
            Check.Equal(true,ReferenceEquals(before,slow.Acquire()));
            if (i % 5 == 0)
            {
                var later = slow.Publish();
                held ??= later;
                foreach (var p in cells) Same(current.Sample(p),later.Sample(p));
                Same(current.Average(g.Bounds),later.Average(g.Bounds));
                VerifyEnergy(later,i*2000);
                Check.Equal(true,ReferenceEquals(later,slow.Publish()));
            }
            log.Add(new { i,fast.SimulationSeconds, Fast=current.Revision, Slow=slow.Acquire().Revision,
                VisibleSeconds=slow.Acquire().SimulationSeconds, Reading=slow.Acquire().Sample(default) });
        }
        old.SamplePositions(cells.AsSpan(32),split.AsSpan(32));
        foreach (double result in split) Same(20,result);
        Near(0,old.SimulationSeconds,0);
        Near(10,held!.SimulationSeconds,0);
        VerifyEnergy(held,10000);
        Save("publication",log);
    }

    public static void Invalid()
    {
        var g = new ThermalGrid(new(-2,-2,-2),2,2,2,2);
        var f = new ThermalField(g,p => p.X < 0 ? 20 : 30);
        var v = f.Acquire();
        Near(20,v.Sample(g.Bounds.Min));
        Near(20,v.Sample(new(Math.BitDecrement(0),0,0)));
        Near(30,v.Sample(default));
        Near(30,v.Sample(new(Math.BitDecrement(2),0,0)));
        Near(25,v.Average(g.Bounds));
        Near(20,v.Average(new(g.Bounds.Min,default)));
        Check.Throws<ArgumentOutOfRangeException>(() => v.Average(default));
        Check.Throws<ArgumentOutOfRangeException>(() => v.Average(new(default,new(3,1,1))));
        Check.Throws<ArgumentException>(() => v.SamplePositions([default],[]));
        Check.Throws<ArgumentOutOfRangeException>(() => v.Sample(g.Bounds.Max));
        Check.Throws<ArgumentOutOfRangeException>(() => v.Sample(new(double.NaN,0,0)));
        Check.Throws<ArgumentOutOfRangeException>(() => new ThermalGrid(default,0,1,1));
        Check.Throws<ArgumentOutOfRangeException>(() => new ThermalGrid(default,1,1,1,conductivity:0));
        Check.Throws<ArgumentOutOfRangeException>(() => new ThermalGrid(default,1,1,1,volumetricCapacity:double.NaN));
        Check.Throws<ArgumentOutOfRangeException>(() => new ThermalField(g,_ => double.NaN));
        f.RegisterSource(8,default,10);
        Check.Throws<ArgumentException>(() => f.RegisterSource(8,default,10));
        Check.Throws<KeyNotFoundException>(() => f.RemoveSource(7));
        Check.Throws<KeyNotFoundException>(() => f.MoveSource(7,default));
        Check.Throws<KeyNotFoundException>(() => f.SetPower(7,10));
        Check.Throws<ArgumentOutOfRangeException>(() => f.MoveSource(8,g.Bounds.Max));
        foreach (double invalid in new[] { double.NaN,double.PositiveInfinity,-1 })
        {
            Check.Throws<ArgumentOutOfRangeException>(() => f.SetPower(8,invalid));
            Check.Throws<ArgumentOutOfRangeException>(() => f.Advance(invalid));
        }
        Check.Equal(0,f.Advance(0));
        Check.Throws<ArgumentOutOfRangeException>(() => f.Advance(g.StableSeconds*4097));
        f.RegisterSource(4,default,double.MaxValue);
        Check.Throws<OverflowException>(() => f.Advance(2));
        f.RemoveSource(4);
        Check.Equal(true,ReferenceEquals(v,f.Publish()));
        Same(0,f.SimulationSeconds);
        f.Advance(2);
        Near(20,f.Publish().InjectedJ,0);
        f.SetPower(8,0);
        f.Advance(2);
        Near(20,f.Publish().InjectedJ,0);
    }
}
