using SpatialLab;
using SpatialLab.Thermal;
using static ThermalSlab;

internal static partial class ThermalTests
{
    private static double Reconstruct(RefinedThermalView v,double expected,double scale)
    {
        var o = v.Grid.Origin;
        var max = v.Grid.Bounds.Max;
        double total = 0, correction = 0;
        for (long z = o.Z; z < max.Z; z++)
        for (long y = o.Y; y < max.Y; y++)
        for (long x = o.X; x < max.X; x++)
        {
            var p = new DomainPoint(x+.5,y+.5,z+.5);
            int h = v.CellMetresAt(p);
            double joules = (v.Sample(p)-20)*v.CapacityAt(p)/(h*h*h);
            double next = total+joules;
            correction += Math.Abs(total)>=Math.Abs(joules) ? (total-next)+joules : (joules-next)+total;
            total = next;
        }
        double eps = 1e-5+1e-10*scale;
        Near(expected,total+correction,eps);
        Near(expected,v.Measure().CurrentJ,eps);
        Near(expected,v.Measure().ExpectedJ,eps);
        return total+correction-expected;
    }

    public static void PatchSeams()
    {
        // Oracle rasterizes every leaf onto a unit lattice and enumerates unit faces independently.
        var log = new List<object>();
        var grid = new ThermalGrid(new(-4,-4,-4),4,3,3,4);
        DomainPoint[] pins = [new(0,0,0),new(4,0,0)];
        var w = World();
        foreach (var mode in new[]{"uniform","inward","outward","tangent","insulated"})
        {
            bool insulated = mode=="insulated";
            w.StageRegion(w.Lattice.ResolveFinest(new(4,0,0),2),insulated?OccupancyAuthority.Occupied:OccupancyAuthority.Empty);
            var geo = w.Publish();
            var f = new RefinedThermalField(grid,geo,Air,insulated?RefinementFixture.Wall:Block,p=>{
                bool fine = p.X>=0 && p.X<8 && p.Y>=0 && p.Y<4 && p.Z>=0 && p.Z<4;
                return mode switch { "uniform"=>25, "inward"=>fine?20:30, "outward"=>fine?30:20,
                    _=>20+.25*p.X+.5*p.Y+p.Z };
            },pins);
            var before = f.Acquire();
            Check.Equal(36+126,before.LeafCount);
            Check.Equal(4,before.CellMetresAt(new(Math.BitDecrement(0d),0,0)));
            Check.Equal(1,before.CellMetresAt(default));
            Check.Throws<ArgumentOutOfRangeException>(()=>before.Sample(grid.Bounds.Max));
            var expected = new Dictionary<GridPoint,double>();
            double flux = 0, gross = 0, input = 0, limit = double.PositiveInfinity;
            int area = 0, volume = 0;
            var conductance = new Dictionary<GridPoint,double>();
            GridPoint Key(int x,int y,int z) => x>=0 && x<8 && y>=0 && y<4 && z>=0 && z<4
                ? new(x,y,z) : new(x&~3,y&~3,z&~3);
            for (int z = -4; z < 8; z++)
            for (int y = -4; y < 8; y++)
            for (int x = -4; x < 12; x++)
            {
                var a = Key(x,y,z);
                DomainPoint p = new(x,y,z);
                int h = before.CellMetresAt(p);
                Check.Equal(a==new GridPoint(x,y,z) && h==1,x is >=0 and <8 && y is >=0 and <4 && z is >=0 and <4);
                if (a==new GridPoint(x,y,z))
                {
                    volume += h*h*h;
                    double energy = (before.Sample(p)-20)*before.CapacityAt(p);
                    input += energy;
                    expected[a] = expected.GetValueOrDefault(a)+energy;
                }
                if (x<11) Face(x+1,y,z);
                if (y<7) Face(x,y+1,z);
                if (z<7) Face(x,y,z+1);
                void Face(int u,int v,int t)
                {
                    var b = Key(u,v,t);
                    if (b==a) return;
                    DomainPoint q = new(u,v,t);
                    int k = before.CellMetresAt(q);
                    double g = before.IsOccupied(p)||before.IsOccupied(q) ? 0 : 200d/(h+k);
                    double transfer = g*(before.Sample(p)-before.Sample(q));
                    conductance[a] = conductance.GetValueOrDefault(a)+g;
                    conductance[b] = conductance.GetValueOrDefault(b)+g;
                    expected[a] = expected.GetValueOrDefault(a)-transfer;
                    expected[b] = expected.GetValueOrDefault(b)+transfer;
                    if (k==h) return;
                    area++;
                    flux += h==4?transfer:-transfer;
                    gross += Math.Abs(transfer);
                }
            }
            Check.Equal(36*64,volume);
            Check.Equal(160,area);
            Check.Equal(area,f.SeamSubfaces);
            Check.Equal(1,f.Advance(1));
            var after = f.Publish();
            double maxError = 0;
            foreach (var (key,e) in expected)
            {
                DomainPoint p = new(key.X,key.Y,key.Z);
                maxError = Math.Max(maxError,Math.Abs(after.Sample(p)-(20+e/after.CapacityAt(p))));
                if (conductance[key]>0) limit = Math.Min(limit,before.CapacityAt(p)/conductance[key]);
            }
            Near(0,maxError); Near(limit,f.StableSeconds);
            Near(flux,f.SeamToFineJ); Near(gross,f.SeamAbsoluteJ);
            double residual = Reconstruct(after,input,Math.Abs(input));
            log.Add(new {mode,area,volume,limit,maxError,flux,gross,f.SeamToFineJ,residual,after.LeafCount,after.Substeps});
            Check.Equal(1,f.Advance(limit));
            Check.Equal(2,f.Advance(Math.BitIncrement(limit)));
            Check.Throws<ArgumentOutOfRangeException>(()=>f.Advance(limit*4097));
            Check.Throws<ArgumentOutOfRangeException>(()=>f.Advance(double.NaN));
        }
        Save("patch-seams",log);
        var pulses = new List<object>();
        foreach (double x in new[]{1.5,.5})
        {
            var scene = World().Acquire();
            var patch = new RefinedThermalField(grid,scene,Air,Block,fixedPatches:pins);
            var dense = new ThermalField(new(grid.Origin,16,12,12),scene,Air,Block);
            DomainPoint source = new(x,1.5,1.5);
            dense.RegisterSource(1,source,1000);
            patch.RegisterSource(1,source,1000);
            for (int i = 0; i < 16; i++)
            {
                patch.Advance(1);
                dense.Advance(1);
            }
            var v = patch.Publish();
            var r = dense.Publish();
            double max = 0;
            for (int y = 0; y < 4; y++)
            for (int z = 0; z < 4; z++)
            {
                DomainPoint p = new(-.5,y+.5,z+.5);
                max = Math.Max(max,Math.Abs(v.Sample(p)-r.Sample(p)));
            }
            pulses.Add(new {x,max,Source=v.Sample(source),FineSource=r.Sample(source),patch.SeamToFineJ,
                Residual=Reconstruct(v,16000,16000),AdjacentBlock=v.Sample(new(4,1,1))});
            Check.Equal(true,v.Sample(new(4,1,1))>20);
        }
        Save("patch-pulses",pulses);
    }

    public static void PatchTransitions()
    {
        var w = new ThermalGeometry();
        var g = new ThermalGrid(new(-4,0,0),3,1,1,4);
        var f = new RefinedThermalField(g,w.Acquire(),Air,Block,_=>24);
        var first = f.Acquire();
        f.SetRefined(default,true);
        Check.Equal(true,f.Acquire()==first);
        var split = f.Publish();
        Near(4*192000,split.Measure().CurrentJ);
        Near(0,split.ExportedJ);
        f.SetRefined(default,false);
        Near(0,f.Publish().Measure().ResidualJ);
        f.RegisterSource(7,default,1000);
        var change = w.Apply([new(new(1,1,1),true)]);
        f.BindGeometry(change);
        Check.Equal(1,f.LastWork.Classifications);
        Check.Equal(64,f.LastWork.Points);
        var wall = f.Publish();
        Near(4000,wall.ExportedJ);
        Near(20,wall.Sample(new(1,1,1)));
        f.BindGeometry(change);
        Check.Equal(true,wall==f.Publish());
        double[] sample = new double[2];
        wall.SamplePositions([default],sample);
        f.Advance(1);
        var hot = f.Publish();
        Near(25,hot.Sample(default));
        f.RemoveSource(7);
        f.BindGeometry(w.Apply([new(new(1,1,1),false)]));
        var deferred = f.Publish();
        Check.Equal(1,deferred.DeferredBlocks);
        var log = new List<object>();
        for (int n = 0; n < 2000; n++)
        {
            var v = f.Publish();
            // The block receives six 4 K transfers through G=200/3 W/K before it leaves.
            Near(4000+6*4*200d/3,v.ExportedJ);
            double residual = Reconstruct(v,763400,774600);
            log.Add(new { n,v.FineBlocks,v.DeferredBlocks,v.Substeps,v.SimulationSeconds,
                v.GeometryRevision,Local=v.Sample(default),v.InjectedJ,v.ImportedJ,v.ExportedJ,residual,
                f.SplitResidualJ,f.MergeResidualJ,f.MaxMergeChangeK,f.Deferrals,f.Splits,f.Merges });
            if (v.FineBlocks==0) break;
            f.Advance(1);
        }
        wall.SamplePositions([new(1,1,1)],sample.AsSpan(1));
        Near(24,sample[0]); Near(20,sample[1]);
        Check.Equal(0,f.FineBlocks);
        Check.Equal(true,f.MaxMergeChangeK<=.01);
        Near(24,first.Sample(default)); Near(24,split.Sample(default)); Near(25,hot.Sample(default));
        Near(20,deferred.Sample(new(1,1,1)));
        Near(24,first.Average(g.Bounds));
        Near(64000,first.CapacityAt(default)); Near(1000,split.CapacityAt(default));
        Near(4000,wall.CapacityAt(new(1,1,1)));
        Save("patch-merge",log);
    }

    public static void PatchLocality()
    {
        var w = new ThermalGeometry();
        var g = new ThermalGrid(new(-8,0,0),5,1,1,4);
        var f = new RefinedThermalField(g,w.Acquire(),Air,Block,p=>25+p.X);
        var full = new RefinedThermalField(g,w.Acquire(),Air,Block,p=>25+p.X);
        var updates = w.Apply([new(new(-1,0,0),true),new(new(-1,0,0),false),new(new(5,0,0),true),new(new(-7,0,0),true)]);
        f.BindGeometry(updates);
        Check.Equal(2,f.LastWork.Replacements);
        Check.Equal(3,f.LastWork.Classifications);
        full.BindGeometry(updates.After);
        Check.Equal(5,full.LastWork.Classifications);
        f.Advance(1); full.Advance(1);
        var a = f.Publish(); var b = full.Publish();
        Near(a.Measure().CurrentJ,b.Measure().CurrentJ);
        Check.Equal(2,a.FineBlocks);
        foreach (var (lo,hi) in new[]{(-8d,12d),(-7.25,-4.5),(-1.5,2.5),(-6.75,5.25)})
        {
            double sum = 0;
            for (int z = 0; z < 4; z++)
            for (int y = 0; y < 4; y++)
            for (int x = -8; x < 12; x++)
            {
                var p = new DomainPoint(x+.5,y+.5,z+.5);
                Same(b.Sample(p),a.Sample(p));
                sum += a.Sample(p)*Math.Max(0,Math.Min(x+1,hi)-Math.Max(x,lo));
            }
            Near(sum/((hi-lo)*16),a.Average(new(new(lo,0,0),new(hi,4,4))));
        }
        w.Apply([new(default,true)]);
        f.BindGeometry(w.Apply([new(new(7,3,0),true)]));
        Check.Equal(1,f.LastWork.FullFallbacks);
        Check.Equal(true,f.Publish().IsOccupied(default));
        var unknown = World();
        unknown.StageRegion(unknown.Lattice.ResolveFinest(new(8,0,0),2),OccupancyAuthority.Unavailable);
        var held = f.Acquire();
        Check.Throws<InvalidOperationException>(()=>f.BindGeometry(unknown.Publish()));
        Check.Equal(true,held==f.Publish());
        var other = new ThermalGeometry();
        f.BindGeometry(other.Apply([new(new(-3,0,0),true)]));
        Check.Equal(1,f.LastWork.FullFallbacks);
        Check.Equal(false,f.Publish().IsOccupied(default));
        Check.Equal(true,held.IsOccupied(default));
    }

    public static void PatchWall()
    {
        var fixture = new RefinementFixture("wall");
        Check.Throws<InvalidOperationException>(()=>fixture.Dense(4));
        var fine = fixture.Dense(1);
        var local = fixture.Refined(0);
        var rows = new List<object>();
        double actual = 0, reference = 0, worst = 0;
        var east = new DomainBounds(new(2,-8,-32),new(32,24,32));
        for (int t = 0; t < 48; t++)
        {
            if (t%8==0)
            {
                var change = fixture.Edit(t/2)!;
                local.BindGeometry(change);
                fine.BindGeometry(change.After);
                Check.Equal(128,local.FineBlocks);
                var mapped = local.Publish();
                fine.Publish();
                for (int z = -32; z < 32; z++)
                for (int y = -8; y < 24; y++)
                for (int x = -32; x < 32; x++)
                {
                    var p = new DomainPoint(x,y,z);
                    Check.Equal(x is >=0 and <4 ? 1:4,mapped.CellMetresAt(p));
                    Check.Equal(change.After.GetCell(new(x,y,z))==PointOccupancy.Occupied,mapped.IsOccupied(p));
                    Near(fine.Acquire().CapacityAt(p),mapped.CapacityAt(p)/(x is >=0 and <4 ? 1:64));
                }
            }
            var before = local.Acquire();
            var baseline = fine.Acquire();
            double previous = actual;
            for (int z = -32; z < 32; z++)
            for (int y = -8; y < 24; y++)
            {
                DomainPoint a = new(1,y,z), b = new(2,y,z);
                if (before.IsOccupied(a)) continue;
                actual += 100*(before.Sample(a)-before.Sample(b));
                reference += 100*(baseline.Sample(a)-baseline.Sample(b));
            }
            local.Advance(1); fine.Advance(1);
            var v = local.Publish();
            var r = fine.Publish();
            double gain = (v.Average(east)-20)*61440000;
            Near(actual,gain,.0001);
            Near(reference,(r.Average(east)-20)*61440000,.0001);
            if (t<8) Near(20,v.Average(east));
            if (t/8%2==0) Near(previous,actual);
            if (t==23) Check.Equal(true,actual>0);
            int y0=t<40?2:5, z0=t<40?1:5;
            var west = new DomainPoint(.5,y0+.5,z0+.5);
            var right = new DomainPoint(2.5,y0+.5,z0+.5);
            worst = Math.Max(worst,Math.Max(Math.Abs(r.Sample(west)-v.Sample(west)),Math.Abs(r.Sample(right)-v.Sample(right))));
            double sampled = Reconstruct(v,675840000-v.ExportedJ,675840000+Math.Abs(v.ExportedJ));
            rows.Add(new { Seconds=t+1,West=v.Sample(west),East=v.Sample(right),FineWest=r.Sample(west),FineEast=r.Sample(right),
                actual,reference,gain,worst,TransferError=reference==0?0:Math.Abs(actual-reference)/reference,
                sampled,v.FineBlocks,v.LeafCount,v.Substeps,local.SeamSubfaces,local.SeamToFineJ,Balance=v.Measure(),FineBalance=r.Measure() });
        }
        var end = fixture.Geometry.Apply(RefinementFixture.Removed);
        local.BindGeometry(end);
        fine.BindGeometry(end.After);
        var removed = local.Publish();
        Reconstruct(removed,675840000-removed.ExportedJ,675840000+Math.Abs(removed.ExportedJ));
        Save("patch-wall",rows);
        Save("patch-removed",new {removed.FineBlocks,removed.DeferredBlocks,local.Merges,Balance=removed.Measure()});
    }

    public static void PatchSource()
    {
        var results = new List<object>();
        foreach (var trace in new[]{"source","physical"})
        {
            var scene = new RefinementFixture(trace);
            var local = scene.Refined(1);
            var fine = scene.Dense(1);
            var coarse = scene.Dense(4);
            for (int i = 0; i < 48; i++)
            {
                local.Advance(1); fine.Advance(1); coarse.Advance(1);
                if (i%4==3) { local.Publish(); fine.Publish(); coarse.Publish(); }
            }
            var v = local.Acquire();
            var r = fine.Acquire();
            var c = coarse.Acquire();
            double sampled = Reconstruct(v,307200,307200);
            var line = new List<object>();
            double rms=0, near=0, max=0, far=0, coarseRms=0, profile=0;
            for (int z=-32; z<32; z++)
            for (int y=-8; y<24; y++)
            for (int x=-32; x<32; x++)
            {
                var p = new DomainPoint(x+.5,y+.5,z+.5);
                double a = v.Sample(p), b = r.Sample(p), d = c.Sample(p);
                double error = Math.Abs(a-b);
                rms += error*error;
                coarseRms += (d-b)*(d-b);
                far = Math.Max(far,error);
                if (x>=-8 && x<4 && y>=-4 && y<8 && z>=-4 && z<8)
                {
                    near += error*error;
                    max = Math.Max(max,error);
                }
                if (x>=-12 && x<12 && y==1 && z==1)
                {
                    line.Add(new { p.X,Refined=a,Fine=b,Coarse=d });
                    profile = Math.Max(profile,error);
                }
            }
            double mean = v.Average(Source), target = r.Average(Source), low = c.Average(Source);
            double energy = (mean-20)*64*scene.Empty.VolumetricCapacity;
            Near(energy-307200,local.SeamToFineJ,1e-5);
            results.Add(new { trace,mean,target,low,Recovery=1-Math.Abs(mean-target)/Math.Abs(low-target),
                Local=v.Sample(Probe),Fine=r.Sample(Probe),Coarse=c.Sample(Probe),ProfileMax=profile,LocalMax=max,GlobalMax=far,
                LocalRms=Math.Sqrt(near/1728),GlobalRms=Math.Sqrt(rms/131072),CoarseRms=Math.Sqrt(coarseRms/131072),
                line,sampled,local.SeamSubfaces,local.SeamToFineJ,local.SeamAbsoluteJ,local.StableSeconds,
                v.Substeps,v.SimulationSeconds,Balance=v.Measure(),FineBalance=r.Measure(),CoarseBalance=c.Measure() });
        }
        Save("patch-source",results);
    }

    public static void PatchHistory()
    {
        var g = new ThermalGrid(new(-4,0,0),3,1,1,4);
        var w = new ThermalGeometry();
        var f = new RefinedThermalField(g,w.Acquire(),new(1000,100,19),new(4000,50,21));
        var sparse = new RefinedThermalField(g,w.Acquire(),new(1000,100,19),new(4000,50,21));
        var log = new List<object>();
        double input=0, import=0, export=0, scale=0, max=0;
        foreach (var field in new[]{f,sparse})
        {
            field.RegisterSource(1,new(-.5,1,1),100);
            field.RegisterSource(2,default,100);
        }
        for (int n = 0; n < 1024; n++)
        {
            if (n%16==0)
            {
                bool place = n%32==0;
                var v = f.Acquire();
                var p = new DomainPoint(1,1,1);
                double displaced = (v.Sample(p)-20)*(place?1000:4000);
                export += displaced;
                import += place?4000:-1000;
                scale += Math.Abs(displaced)+(place?4000:1000);
                var change = w.Apply([new(new(1,1,1),place)]);
                foreach (var field in new[]{f,sparse})
                {
                    field.BindGeometry(change);
                    // A coarse, previously unpinned block can split and immediately condense losslessly.
                    field.SetRefined(new(5,1,1),true);
                    field.SetRefined(new(5,1,1),false);
                    field.SetRefined(new(-1,1,1),place);
                    field.MoveSource(1,new(place?-2.5:-.5,1.5,1.5));
                    field.SetPower(1,place?100:200);
                }
            }
            f.Advance(1); sparse.Advance(1);
            input += n%32<16?200:300;
            var a = f.Publish();
            double residual = Reconstruct(a,input+import-export,input+scale);
            max = Math.Max(max,Math.Abs(residual));
            Near(export,a.ExportedJ,1e-5); Near(import,a.ImportedJ); Near(input,a.InjectedJ);
            if (n%8==7)
            {
                var b = sparse.Publish();
                Check.Equal(a.Measure(),b.Measure());
                Same(a.Sample(default),b.Sample(default));
                log.Add(new { a.SimulationSeconds,a.Substeps,a.FineBlocks,a.DeferredBlocks,f.Splits,f.Merges,f.Deferrals,
                    f.SplitResidualJ,f.MergeResidualJ,f.SeamToFineJ,f.MaxMergeChangeK,max,residual,Balance=a.Measure() });
            }
        }
        Check.Equal(64L,f.Merges);
        Save("patch-sustained",log);
        foreach (int count in new[]{1,8,64,256})
        {
            var scene = new RefinementFixture("distributed");
            var fixedField = scene.Refined(count);
            fixedField.BindGeometry(scene.Edit(0)!);
            Check.Equal(2048+63*count,fixedField.LeafCount);
            Check.Equal(1,fixedField.LastWork.Classifications);
            Check.Equal(64,fixedField.LastWork.Points);
        }
    }
}
