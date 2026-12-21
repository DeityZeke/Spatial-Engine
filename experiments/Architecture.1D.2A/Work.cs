global using SpatialLab;
global using SpatialLab.Thermal;
global using SpatialLab.Smoke;
global using N=Spatial.Next;
using static System.BitConverter;

// One delegate call per operation in both lanes. No callback inside a traversal.
public static partial class Work
{
    const long Edge=N.GridPoint.Limit;
    static void Check(bool ok,string text)
    {
        if(!ok)throw new InvalidOperationException(text);
    }

    static long Step(VoxelRay ray)
    {
        GridBounds box=new(new(-32,-32,-32),new(32,32,32));
        if(!CellRayStepper.Clip(ray,box,out var range))return -1;
        var it=new CellRayStepper(ray,box,0,range);
        long value=1;
        while(it.MoveNext(out var cell,out var t))
            value=31*value+cell.X+cell.Y+cell.Z+DoubleToInt64Bits(t.Exit);
        return value;
    }

    static long Read(OccupancyRayResult a,long center)
    {
        long code=(int)a.Proof+8*(int)a.Stop+64*(int)a.EarlierGap;
        return a.Candidate is {} h ? code+1024*(h.Cell.X-center)+DoubleToInt64Bits(h.Interval.Enter):code;
    }
    static long Read(N.RayResult a,long center)
    {
        long code=(int)a.Proof+8*(int)a.Stop+64*(int)a.EarlierGap;
        return a.Candidate is {} h ? code+1024*(h.Cell.X-center)+DoubleToInt64Bits(h.Interval.Enter):code;
    }

    // A held publication after a second local edit. Next consumes the envelope directly.
    static void Rays(Dictionary<string,Func<long>> ops,string name,bool diagnose,long center=0,
        long radius=64,int remote=0,int length=48)
    {
        bool gap=name=="gap",dense=name=="dense",empty=name=="empty";
        int cap=name=="budget"?1:int.MaxValue;
        var lattice=new DomainLattice(4,4,4,4);
        var cw=new OccupancyWorld(lattice);
        var nw=new N.OccupancyWorld();
        N.GridBounds bounds=new(new(center-radius,-64,-64),new(center+radius,64,64));
        void Set(int x,int y,int z)
        {
            cw.StageCell(new(center+x,y,z),true);
            nw.Set(new(center+x,y,z),N.PointOccupancy.Occupied);
        }
        if(gap)
        {
            cw.StageRegion(lattice.ResolveFinest(new(center,0,0),2),OccupancyAuthority.Unavailable);
            nw.Replace(new(center,0,0),4,N.PointOccupancy.Nonresident);
        }
        int end=length-2;
        Set(-1,1,1);Set(end,empty?2:0,0);
        if(name=="boundary")Set(end,0,-1);
        if(name=="tie")Set(9,9,9);
        if(dense)
            for(int x=0;x<16;x++)for(int y=0;y<16;y++)for(int z=0;z<16;z++)Set(x,y,z);
        for(int j=0;j<remote;j++)Set(1000000+32*j,5000,5000);
        var a=cw.Publish();var b=nw.Publish();
        Set(-2,0,0);cw.Publish();nw.Publish();
        VoxelRay r=name switch
        {
            "boundary"=>new(new(center-4,.5,-1e-9),new(1,0,0),length+6),
            "miss"=>new(new(center+end+.5,1.5,.5),new(0,0,-1),1),
            "short"=>new(new(center+end+.5,.5,.5),new(0,0,-1),1),
            "tie"=>new(new(center-8,-8,-8),new(1,1,1),20),
            "mixed"=>new(new(center-5,.01,.1),new(1,.017,.009),length+6),
            _=>new(new(center-4,.5,.5),new(1,-0d,0),length+6)
        };
        N.VoxelRay nr=new(new(r.Origin.X,r.Origin.Y,r.Origin.Z),
            new(r.Direction.X,r.Direction.Y,r.Direction.Z),r.MaxParameter);
        long Core()=>Read(a.Cast(r,RayQuery.Closest,maxWork:cap),center);
        long Next()=>Read(b.Cast(bounds,nr,budget:cap),center);
        ops["Core."+name]=Core;ops["Next."+name]=Next;
        if(!diagnose)return;

        var trace=new TreeRayTrace(30000,30000);
        var tree=(TreeSnapshot)a.Backing;
        var hit=TreeRayTraversal.Query(tree,r,RayQuery.Closest,maxRegions:cap,trace:trace);
        var nh=b.Cast(bounds,nr,budget:cap);
        Check(hit==a.Cast(r,RayQuery.Closest,maxWork:cap).Backing && !trace.Truncated,name);
        Check(a.GetCell(new(center-2,0,0))==PointOccupancy.Empty &&
              b.GetCell(new(center-2,0,0))==N.PointOccupancy.Empty,"history");
        if(cap!=1 && name!="tie")
        {
            long? expected=(empty||name=="miss")?null:dense?0:end;
            Check(hit.Candidate?.Cell.X-center==expected && nh.Candidate?.Cell.X-center==expected,name);
        }
        int lo=0,hi=1;
        while(b.Cast(bounds,nr,budget:hi).Stop==N.QueryStop.WorkBudget) hi=checked(hi*2);
        while(lo<hi)
        {
            int mid=(lo+hi)/2;
            if(b.Cast(bounds,nr,budget:mid).Stop==N.QueryStop.WorkBudget) lo=mid+1;
            else hi=mid;
        }
        var m=tree.Memory;var q=b.Measure();
        Console.WriteLine($"{name} {Core()} {Next()} {hit.Proof}/{hit.Stop} {nh.Proof}/{nh.Stop} "+
            $"{trace.RootProbes} {trace.NodeVisits} {trace.ChildTests} {trace.Terminals} {trace.LocalSteps} "+
            $"{Math.Min(cap,lo)} {m.Roots} {m.NodeBytes+m.TerminalBytes} {q.Regions} {q.DirectoryBytes+q.Payload+q.Coverage}");
    }

    static void Profiles(Dictionary<string,Func<long>> ops)
    {
        foreach(int k in new[]{0,1,2})
        {
            var cw=new OccupancyWorld(new(4,4,4,4),(OccupancyProfile)k);
            var nw=new N.OccupancyWorld((N.Travel)k);
            foreach(int x in new[]{-5,45})
            {
                cw.StageCell(new(x,0,0),true);
                nw.Set(new(x,0,0),N.PointOccupancy.Occupied);
            }
            cw.Publish();nw.Publish();
            cw.StageCell(new(20,0,0),true);
            nw.Set(new(20,0,0),N.PointOccupancy.Occupied);
            var a=cw.Publish();var b=nw.Publish();
            N.GridBounds world=new(new(-64,-64,-64),new(64,64,64));
            foreach(bool mixed in new[]{false,true})
            {
                VoxelRay r=new(new(-4,.25,.25),mixed?new(1,.01,.005):new(1,0,0),54);
                N.VoxelRay nr=new(new(-4,.25,.25),new(1,r.Direction.Y,r.Direction.Z),54);
                Check(a.Cast(r,RayQuery.Closest).Candidate?.Cell.X==20&&b.Cast(world,nr).Candidate?.Cell.X==20,"current");
                string suffix=mixed?".mixed":".axis";
                ops[(OccupancyProfile)k+suffix]=()=>Read(a.Cast(r,RayQuery.Closest),0);
                ops[(N.Travel)k+suffix]=()=>Read(b.Cast(world,nr),0);
            }
        }
    }

    public static Dictionary<string,Func<long>> Build(bool audit)
    {
        Dictionary<string,Func<long>> ops=new();
        ops["Step.axis"]=()=>Step(new(new(-24,.5,0),new(1,0,0),28));
        ops["Step.mixed"]=()=>Step(new(new(1.5,-12.25,4),new(.31,1,-.5),50));
        if(audit)Console.WriteLine("name core next resultC resultN rootsProbed nodes childTests terminals fine nextBudget roots coreNodeTerminalB regions nextDirectoryPayloadB");
        foreach(var name in new[]{"short","miss","boundary","axis","tie","mixed","dense","gap","budget"})Rays(ops,name,audit);
        Rays(ops,"empty",audit,radius:8192,length:4096);
        Rays(ops,"late",audit,radius:8192,length:4096);
        Rays(ops,"double",audit,radius:128);
        Rays(ops,"extent",audit,radius:1<<24);
        Rays(ops,"east",audit,Edge-64);
        Rays(ops,"west",audit,-Edge+64);
        Rays(ops,"remote",audit,remote:4096);
        Rays(ops,"longer",audit,radius:256,length:192);
        foreach(var lane in new[]{"Core.","Next."})
            foreach(var id in new[]{"double","extent","east","west","remote"})
                Check(ops[lane+"axis"]()==ops[lane+id](),"local answer "+lane+id);
        Consumers(ops,audit);
        foreach(string id in ops.Keys.Where(k=>k.StartsWith("Smoke.")||k.StartsWith("Heat.")&&k!="Heat.views").ToArray())
            ops.Remove(id);
        Profiles(ops);
        ops["Init.axis"]=()=>CellRayStepper.Initial(-32,32,.5,0,4,0);
        ops["Init.moving"]=()=>CellRayStepper.Initial(-32,32,1.25,-1,4,2);
        ops["Defect.subnormal"]=()=>CellRayStepper.Initial(-32,32,-double.Epsilon,0,4,0);
        ops["Defect.local"]=()=>BlockRayTraversal.InitialCell(Math.BitDecrement(-1d),0,0,-4);
        return ops;
    }
}
