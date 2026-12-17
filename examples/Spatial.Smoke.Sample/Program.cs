using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{
    static readonly Process Host=Process.GetCurrentProcess();
    static readonly long start=Stamp();
    static long Stamp()=>Stopwatch.GetTimestamp();
    static string output="",task="";
    static int checks;
    static void Check(bool condition,string msg)
    {
        if(!condition) throw new InvalidOperationException(msg);
        checks++;
    }
    static void Guard()
    {
        Host.Refresh();
        Check(Host.PeakWorkingSet64<2500L<<20 && Stopwatch.GetElapsedTime(start).TotalMinutes<17,"worker budget");
    }
    static void Save(object data)
    {
        Guard();
        File.WriteAllText(Path.Combine(output,task+".json"),JsonSerializer.Serialize(
            new{task,checks,Host.PeakWorkingSet64,Stopwatch.Frequency,data},new JsonSerializerOptions{IncludeFields=true}));
    }
    static void Main(string[] args)
    {
        output=Directory.CreateDirectory(args[0]).FullName;task=args[1];
        System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        switch(task)
        {
            case "alternatives": Extended(true);break;
            case "cost1" or "cost2" or "cost3": Costs();break;
            case "ventChecks": VentChecks();break;
            case "supply": SupplyChecks();break;
            case "price1" or "price2" or "price3": PortCosts();break;
            case "live1" or "live2": PortOwners();break;
            case "deep" or "ports": VentReplays(task=="deep");break;
            case "starts": Starts();break;
            case "ventReport": VentReport();break;
            case "layerReport": LayerReport();break;
            case "shapes3" or "shapes2" or "shapes": Manufactured();break;
            case "tail": TailComparison();break;
            case "transitions" or "disturb": Disturb();break;
            case "owner1" or "owner2": Ownership();break;
            case "controls": Extended(false);break;
            case "checks": Tests();break;
            case "plume" or "room" or "features": Integrated();break;
            case "symmetry": Symmetry();break;
            case "time1" or "time2" or "time3": Timing();break;
            case "scale1" or "scale2": Scale();break;
            case "consumer": Consumer();break;
            case "report": Report();break;
            default:throw new ArgumentException(task);
        }
        Console.WriteLine($"PASS {task} {checks}");
    }
    static void Source(SmokeField f,int x=0,int z=0,double rate=2,int id=0)
    {
        for(int i=0;i<4;i++) f.Set(4*id+i,new(x-1+i%2,1,z-1+i/2),rate/4);
    }
    static void Off(SmokeField f,int id=0)
    {
        for(int i=0;i<4;i++) Check(f.Remove(4*id+i),"removed");
    }
    static double Audit(SmokeView v)
    {
        var l=v.Ledger;
        double sum=0;
        foreach(var c in v.Cells)
        {
            if(!(c.Mass>=0) || (c.Slab?(c.P.X%4!=0 || c.P.Z%4!=0):c.P.Align(c.H)!=c.P)) throw new ArithmeticException();
            sum+=c.Concentration*c.Volume;
        }
        double err=Math.Abs(l.Initial+l.Emitted+l.Imported-l.Escaped-l.Dissipated-l.Displaced-l.Retired-sum);
        Check(err<=1e-9*Math.Max(1,l.Emitted+l.Initial+l.Imported) && Math.Abs(sum-l.Current)<1e-9,"ledger");
        return err;
    }
    static void Reject(Action a)
    {
        try{a();}catch(InvalidOperationException){checks++;return;}
        throw new InvalidOperationException("accepted invalid coverage");
    }
    static double Value(SmokeView v,Site p)
    {
        Check(v.Read(p,out var c)==Coverage.Air,"point");
        return c.Concentration;
    }
    static void Tests()
    {
        List<object> rows=[];
        foreach(var mode in Enum.GetValues<SmokeMode>())
        {
            var world=new OccupancyWorld(new(4,4,4,4));
            var f=new SmokeField(mode,occupancy:world.Acquire());
            var empty=f.Publish();
            Check(empty.Read(new(16,1,0),out _)==Coverage.Outside && Value(empty,new(-1,1,0))==0,"signed");
            Source(f);f.Advance(.025);
            var held=f.Publish();Audit(held);
            double before=held.Quantity(new(-4,0,-4),new(0,4,0));
            Check(Math.Abs(before-.0125)<1e-12 && held.Ledger.Current==.05 && empty.Ledger.Current==0,"source support");
            Off(f);world.StageCell(new(-1,0,-1),true);
            f.Replace(world.Publish());
            var edited=f.Publish();
            Check(edited.Read(new(-1,1,-1),out _)==Coverage.Solid && Math.Abs(edited.Ledger.Displaced-before)<1e-12,"displacement");
            Audit(edited);
            world.StageRegion(world.Lattice.ResolveFinest(default,2),OccupancyAuthority.Unavailable);
            Reject(()=>f.Replace(world.Publish()));
            f.Advance(.5);
            Check(f.Publish().Ledger.Emitted==held.Ledger.Emitted && Value(held,new(-1,1,-1))>0,"old source");
            var w=new OccupancyWorld(new(4,4,4,4));
            for(int z=-4;z<4;z++) for(int y=0;y<8;y++) w.StageCell(new(0,y,z),true);
            var barrier=new SmokeField(mode,occupancy:w.Publish());
            Source(barrier,-4);barrier.Advance(4);
            var v=barrier.Publish();Audit(v);
            Check(v.Quantity(new(4,0,-16),new(16,32,16))==0,"sealed");
            if(mode==SmokeMode.Adaptive)
            {
                Check(v.Cells.Length<32768 && barrier.Splits>0,"adaptive");
                double area=0;
                foreach(var c in v.Cells)
                    for(int axis=0;axis<3;axis++)
                    for(int u=0;u<c.H;u++) for(int r=0;r<c.H;r++)
                        if(v.Read(c.P.Shift(axis,c.H).Shift((axis+1)%3,u).Shift((axis+2)%3,r),out var b)==Coverage.Air)
                            area+=1/16d;
                Check(area==barrier.InteriorArea,"seam area");
            }
            foreach(double dt in new[]{.025,.2})
            {
                var g=new SmokeField(mode){Decay=1};
                Source(g);
                for(int i=0;i<(int)Math.Round(2/dt);i++) g.Advance(dt);
                double on=g.Publish().Ledger.Current;
                Off(g);
                for(int i=0;i<(int)Math.Round(2/dt);i++) g.Advance(dt);
                double remaining=g.Publish().Ledger.Current;
                Check(Math.Abs(on-2*(1-Math.Exp(-2)))<1e-9 && Math.Abs(remaining-on*Math.Exp(-2))<1e-9,"decay");
                g.Advance(19);
                var final=g.Publish();
                Check(final.Ledger.Current==0 && final.Ledger.Retired>0,"retire");
                Audit(final);
                rows.Add(new{mode,dt,on,remaining,final.Ledger,g.Merges,g.Records,g.PeakRecords,
                    edited=edited.Ledger,barrier=barrier.InteriorArea});
                Save(rows);
            }
        }
        // Low, nonzero inventory crosses a split and retreats without a sink.
        var weak=new SmokeField(SmokeMode.Adaptive);
        Source(weak,rate:1e-7);weak.Advance(.1);Off(weak);
        weak.Advance(4);
        var last=weak.Publish();
        Check(weak.Merges>0 && last.Ledger.Current>0 && Math.Abs(last.Ledger.Current-1e-8)<1e-16,"nonempty merge");
        Audit(last);
        Save(new{rows,weak=new{weak.Merges,weak.Records,last.Ledger}});
    }
}
