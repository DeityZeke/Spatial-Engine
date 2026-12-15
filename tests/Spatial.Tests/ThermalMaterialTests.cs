using SpatialLab;
using SpatialLab.Thermal;
using static ThermalSlab;

internal static partial class ThermalTests
{
    private static OccupancyWorld World() => new(new(4,4,4,4));

    public static void Mapping()
    {
        var log = new List<object>();
        foreach (int h in new[] { 1,2,4 })
        {
            var w = World();
            var g = new ThermalGrid(new(-4,0,0),8/h,4/h,4/h,h);
            var f = new ThermalField(g,w.Acquire(),Air,Block,p=>p.X < 0 ? 30 : 20);
            var control = new ThermalField(g,p=>p.X < 0 ? 30 : 20);
            for (int n = 0; n < 48; n++) { f.Advance(1); control.Advance(1); }
            var v = f.Publish();
            var c = control.Publish();
            double error = 0;
            for (int i = 0; i < g.Width; i++)
            {
                var p = g.Center(i,0,0);
                error = Math.Max(error,Math.Abs(c.Sample(p)-v.Sample(p)));
            }
            Near(0,error);
            VerifyEnergy(v,640000);
            w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Occupied);
            f.BindGeometry(w.Publish());
            var slab = f.Publish();
            Near(4000*h*h*h,slab.CapacityAt(default));
            Near(1000*h*h*h,slab.CapacityAt(new(-1,0,0)));
            w.StageCell(new(1,1,1),false);
            TryMixed();
            w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Empty);
            w.Publish();
            for (int z = 0; z < 4; z++)
            for (int y = 0; y < 4; y++) w.StageCell(new(1,y,z),true);
            TryMixed();
            var before = f.Publish();
            w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Unavailable);
            Check.Throws<InvalidOperationException>(()=>f.BindGeometry(w.Publish()));
            Check.Equal(true,ReferenceEquals(before,f.Publish()));
            log.Add(new { h,error,Control=v.Measure(),Aligned=slab.Measure(),NarrowDoorAndThinWall=h==1?"resolved":"rejected",Unavailable="rejected" });

            void TryMixed()
            {
                var view = w.Publish();
                if (h == 1) f.BindGeometry(view);
                else
                {
                    Check.Throws<InvalidOperationException>(()=>f.BindGeometry(view));
                    Check.Equal(true,ReferenceEquals(slab,f.Publish()));
                }
            }
        }
        Check.Throws<ArgumentException>(()=>new ThermalField(new(default,1,1,1),new OccupancyWorld(new(4,3,4,4)).Acquire(),Air,Block));
        Check.Throws<ArgumentOutOfRangeException>(()=>new ThermalField(new(default,1,1,1),World().Acquire(),Air,new(0,1)));
        Check.Throws<ArgumentException>(()=>new ThermalField(new(default,2,1,1,2),World().Acquire(),Air,Block,partition:new(1)));
        // Revision 1 in each world refers to unrelated immutable publications.
        var first = World();
        var second = World();
        first.StageCell(default,true);
        second.StageCell(new(1,0,0),true);
        var one = first.Publish();
        var two = second.Publish();
        Check.Equal(one.Revision,two.Revision);
        var mapped = new ThermalField(new(default,2,1,1),one,Air,Block,_=>21);
        mapped.BindGeometry(two);
        Near(5000,mapped.Publish().ExportedJ);
        Near(4000,mapped.Acquire().CapacityAt(new(1,0,0)));
        Save("mapping",log);
    }

    public static void Pair()
    {
        var w = World();
        w.StageCell(new(1,0,0),true);
        var geo = w.Publish();
        var g = new ThermalGrid(default,2,1,1);
        var right = g.Center(1,0,0);
        var log = new List<object>();
        ThermalField PairField(ThermalMaterial a,ThermalMaterial b) => new(g,geo,a,b,p=>p.X<1?40:20);
        double last = double.PositiveInfinity;
        foreach (double dt in new[]{1d,.5,.25,.125})
        {
            var f = PairField(Air,Block);
            Near(15,f.StableSeconds);
            for (int i = 0; i <= 24/dt; i++)
            {
                if (i>0) f.Advance(dt);
                var v = f.Publish();
                double t = i*dt, hot = v.Sample(default), cold = v.Sample(right);
                double exact = 24+16*Math.Exp(-t/12);
                double error = Math.Abs(hot-exact);
                Near(24+16*Math.Pow(1-dt/12,i),hot);
                Near(24-(hot-24)/4,cold);
                Near((hot+cold)/2,v.Average(g.Bounds));
                double sampled = VerifyEnergy(v,20000);
                log.Add(new { dt,t,hot,cold,exact,error,sampled,Balance=v.Measure(),v.Substeps });
                if (t == 12)
                {
                    Check.Equal(true,error < last && error < .27 && (dt != .125 || error < .032));
                    last = error;
                }
            }
            for (int i = 0; i < 320; i++) f.Advance(1);
            Near(24,f.Publish().Sample(default));
        }
        Save("pair",log);
        var limit = PairField(Air,Block);
        double bound = limit.StableSeconds;
        Check.Equal(1,limit.Advance(bound));
        Near(20,limit.Publish().Sample(default));
        Check.Equal(2,limit.Advance(Math.BitIncrement(bound)));
        Check.Throws<ArgumentOutOfRangeException>(()=>limit.Advance(bound*4097));
        var isolated = PairField(Air,new(4000,0));
        Check.Equal(true,double.IsPositiveInfinity(isolated.StableSeconds));
        isolated.Advance(10000);
        Near(40,isolated.Publish().Sample(default));
        w.StageCell(new(1,0,0),false);
        isolated.BindGeometry(w.Publish());
        Near(10,isolated.StableSeconds);
        var center = World();
        center.StageCell(new(1,1,1),true);
        var cube = new ThermalField(new(default,3,3,3),center.Publish(),Air,new(500,300),p=>p==new DomainPoint(1.5,1.5,1.5)?30:20);
        Near(500d/(6*150),cube.StableSeconds);
        cube.Advance(cube.StableSeconds);
        Near(20,cube.Publish().Sample(new(1,1,1)));
        VerifyEnergy(cube.Acquire(),5000);
        center.StageCell(new(1,1,1),false);
        cube.BindGeometry(center.Publish());
        Near(1000d/600,cube.StableSeconds);
        var comparison = new List<object>();
        foreach (var (name,a,b,dt) in new[]{("synthetic",Air,Block,1d),("physical",Atmospheric,Concrete,600d)})
        {
            var f = PairField(a,b);
            double ca = a.VolumetricCapacity, cb = b.VolumetricCapacity;
            double conductance = 2*a.Conductivity*b.Conductivity/(a.Conductivity+b.Conductivity);
            double eq = (ca*40+cb*20)/(ca+cb);
            double rate = conductance*(1/ca+1/cb);
            for (int i = 0; i <= 288; i++)
            {
                if (i>0) f.Advance(dt);
                var v = f.Publish();
                double hot = v.Sample(default), cold = v.Sample(right);
                Near(eq+(40-eq)*Math.Pow(1-rate*dt,i),hot);
                double exact = eq+(40-eq)*Math.Exp(-rate*i*dt);
                double sampled = VerifyEnergy(v,ca*20);
                comparison.Add(new { name,a,b,conductance,eq,rate,dt,v.SimulationSeconds,v.Substeps,f.StableSeconds,hot,cold,exact,sampled,Balance=v.Measure() });
            }
        }
        Save("materials",comparison);
    }

    public static void Doors()
    {
        var g = new ThermalGrid(new(-3,0,0),6,3,5);
        var geo = World().Acquire();
        var log = new List<object>();
        var right = new DomainBounds(default,g.Bounds.Max);
        var left = new DomainBounds(g.Bounds.Min,new(0,3,5));
        foreach (var (name,opening,faces) in new (string,ThermalPartition?,int)[]{
            ("closed",new(0),0),("full",null,15),("single",new(0,1,2,2,3),1),
            ("wide",new(0,1,2,1,4),3),("offset",new(0,0,1,4,5),1) })
        {
            var f = new ThermalField(g,geo,Air,Block,p=>p.X < 0 ? 40 : 20, new(0));
            double previous = 20;
            for (int t = 0; t <= 60; t++)
            {
                bool open = t is > 10 and <= 20 or > 35 and <= 45;
                if (t > 0)
                {
                    f.BindGeometry(geo,open ? opening : new(0));
                    f.Advance(1);
                }
                var v = f.Publish();
                double hot = v.Average(left), cold = v.Average(right);
                if (!open || faces == 0) Near(previous,cold);
                else Check.Equal(true,cold>previous);
                if (t == 11) Near(20+2d*faces/45,cold);
                Near(60,hot+cold);
                Near(0,v.ImportedJ); Near(0,v.ExportedJ);
                double sampled = VerifyEnergy(v,900000);
                log.Add(new { name,t,open,faces,hot,cold,sampled,v.Substeps,Balance=v.Measure() });
                previous = cold;
            }
        }
        Save("doors",log);
    }

    public static void Binding()
    {
        var g = new ThermalGrid(default,2,1,1);
        var w = World();
        var a = w.Acquire();
        var right = g.Center(1,0,0);
        var f = new ThermalField(g,a,new(1000,100,19),new(4000,50,22),p=>p.X<1?30:15,new(1));
        f.RegisterSource(9,default,1000);
        f.Advance(1);
        var first = f.Publish();
        double[] batch = new double[2];
        first.SamplePositions([default],batch);
        w.StageCell(default,true);
        w.StageCell(new(1,0,0),true);
        f.BindGeometry(w.Acquire(),new(1));
        Check.Equal(true,ReferenceEquals(first,f.Publish()));
        var b = w.Publish();
        Check.Equal(true,first.GeometryRevision==a.Revision && f.Acquire()==first);
        f.BindGeometry(b,new(1));
        f.Advance(1);
        Check.Equal(true,first==f.Acquire());
        var second = f.Publish();
        first.SamplePositions([right],batch.AsSpan(1));
        Near(31,batch[0]); Near(15,batch[1]);
        Check.Equal(true,second.GeometryRevision==b.Revision);
        Near(16000,second.ImportedJ); Near(6000,second.ExportedJ);
        Near(22.25,second.Sample(default)); Near(22,second.Sample(right));
        VerifyEnergy(second,17000);
        f.BindGeometry(b,new(1));
        Check.Equal(true,f.Publish()==second);
        w.StageCell(default,false); w.StageCell(default,true);
        w.StageCell(new(8,0,0),true);
        f.BindGeometry(w.Publish(),new(1));
        var canceled = f.Publish();
        Check.Equal(second.Measure(),canceled.Measure());
        w.StageCell(default,false); w.StageCell(new(1,0,0),false);
        var restored = w.Publish();
        f.BindGeometry(restored,new(1));
        Check.Equal(true,f.Acquire()==canceled);
        var paused = f.Publish();
        Near(2,paused.SimulationSeconds); Near(19,paused.Sample(default));
        Near(14000,paused.ImportedJ); Near(23000,paused.ExportedJ);
        VerifyEnergy(paused,-2000);
        f.BindGeometry(restored,new(1));
        Check.Equal(true,paused==f.Publish());
        f.Advance(1);
        Check.Equal(true,f.Acquire()==paused);
        var final = f.Publish();
        VerifyEnergy(final,-1000);
        Near(31,first.Sample(default)); Near(22.25,second.Sample(default));
        Near(1000,first.CapacityAt(default)); Near(4000,second.CapacityAt(default));
        Near(3000,final.InjectedJ);
        var same = new ThermalField(g,a,Air,new(4000,50,25),_=>25);
        same.BindGeometry(b);
        var constant = same.Publish();
        Near(25,constant.Average(g.Bounds));
        Near(2*(4000-1000)*5,constant.ImportedJ-constant.ExportedJ);
        Save("binding",new[]{first,second,canceled,paused,final,constant}.Select(v=>new {
            v.Revision,v.GeometryRevision,v.SimulationSeconds,v.Substeps,Left=v.Sample(default),Right=v.Sample(right),
            Capacity=v.CapacityAt(default),Balance=v.Measure() }));
    }

    public static void Transfers()
    {
        var g = new ThermalGrid(default,4,2,2);
        var w = World();
        var f = new ThermalField(g,w.Acquire(),new(1000,100,19),new(4000,50,23));
        var log = new List<object>();
        double input = 0, imported = 0, exported = 0, scale = 0, maxResidual = 0;
        var flags = new bool[4];
        f.RegisterSource(4,default,500);
        for (int i = 0; i < 10000; i++)
        {
            if (i%50 == 0)
            {
                int x = i/50%4;
                var p = g.Center(x,0,0);
                double removed = (f.Acquire().Sample(p)-20)*(flags[x]?4000:1000);
                exported += removed;
                flags[x] = !flags[x];
                double added = flags[x]?12000:-1000;
                imported += added;
                scale += Math.Abs(removed)+Math.Abs(added);
                w.StageCell(new(x,0,0),flags[x]);
                f.BindGeometry(w.Publish());
                f.MoveSource(4,p);
                f.SetPower(4,x*100+500);
            }
            f.Advance(1);
            input += i/50%4*100+500;
            var v = f.Publish();
            Near(input,v.InjectedJ); Near(imported,v.ImportedJ); Near(exported,v.ExportedJ,1e-5);
            double sampled = VerifyEnergy(v,input+imported-exported,input+scale);
            maxResidual = Math.Max(maxResidual,Math.Abs(sampled));
            if (i%50 == 49) log.Add(new { v.SimulationSeconds,v.Substeps,input,imported,exported,sampled,maxResidual,Balance=v.Measure() });
        }
        f.RemoveSource(4);
        f.Advance(1);
        VerifyEnergy(f.Publish(),input+imported-exported,input+scale);
        Save("transfers",log);
    }

    public static void Localized()
    {
        var log = new List<object>();
        ThermalView? reference = null;
        foreach (int h in new[]{1,2,4})
        {
            var slab = new ThermalSlab(h,"static");
            var f = slab.Create();
            for (int i = 1; i <= 24; i++)
            {
                f.Advance(2);
                if (i%2 == 0) f.Publish();
            }
            var v = f.Acquire();
            reference ??= v;
            double sampled = VerifyEnergy(v,307200);
            double error = 0, secondMoment = 0;
            for (int z = -32; z < 32; z++)
            for (int y = -8; y < 24; y++)
            for (int x = -32; x < 32; x++)
            {
                var p = new DomainPoint(x+.5,y+.5,z+.5);
                double t = v.Sample(p), diff = t-reference.Sample(p);
                error += diff*diff;
                double d2 = Math.Pow(p.X+2,2)+Math.Pow(p.Y-2,2)+Math.Pow(p.Z-2,2);
                secondMoment += d2*(t-20)*(x is >= 0 and < 4 ? 4000 : 1000);
            }
            log.Add(new { h,v.Substeps,v.SimulationSeconds,Dt=48d/v.Substeps,f.StableSeconds,v.Revision,
                Local=v.Sample(Probe),Mean=v.Average(Source),RmsRadius=Math.Sqrt(secondMoment/307200),
                RmsK=Math.Sqrt(error/131072),sampled,Balance=v.Measure() });
        }
        Save("localized",log);
    }
}
