using System.Reflection;
using System.Runtime.CompilerServices;
using SpatialLab;
using SpatialLab.Thermal;

static class Materials
{
    static readonly DomainLattice Grid=new(5,5,5,5);
    static readonly RoomPoint End=new(32,32,32);
    static readonly Func<RoomHeat,OccupancyView,RoomPoint,ulong> Read=
        typeof(RoomHeat).GetMethod("MaterialMask",BindingFlags.Instance|BindingFlags.NonPublic)!
            .CreateDelegate<Func<RoomHeat,OccupancyView,RoomPoint,ulong>>();
    static void Need(bool ok,string reason="material mismatch")
    {
        if(!ok)throw new InvalidDataException(reason);
    }
    static void Reject<T>(Action op) where T:Exception
    {
        try{op();}catch(T){return;}
        throw new InvalidDataException($"Expected {typeof(T)}");
    }
    static OccupancyView Wrap(OccupancyView view)=>new(new OccupancyRayRecording(view,
        (_,_,_,_,_,_)=>throw new Exception("Unexpected cast")));
    static RoomHeat Room(OccupancyView view)=>new(4,default,End,view,finest:4,start:23);
    static RoomHeat Reader()=>Room(new OccupancyWorld(Grid).Acquire());
    static GridPoint Cell(RoomPoint p,int i)=>new(p.X/4+i%4,p.Y/4+i/4%4,p.Z/4+i/16);

    static ulong Oracle(OccupancyView view,RoomPoint p)
    {
        ulong mask=0,bit=1;
        for(long z=p.Z/4;z<p.Z/4+4;z++)
        for(long y=p.Y/4;y<p.Y/4+4;y++)
        for(long x=p.X/4;x<p.X/4+4;x++,bit<<=1)
            switch(view.GetCell(new(x,y,z)))
            {
                case PointOccupancy.Occupied:mask|=bit;break;
                case PointOccupancy.Empty:break;
                default:throw new InvalidOperationException("unavailable oracle");
            }
        return mask;
    }

    static void Words(OccupancyProfile profile,bool original)
    {
        var w=new OccupancyWorld(Grid,profile);
        var heat=Reader();
        var rng=new Random(91213);
        var blocks=new List<(RoomPoint P,ulong Mask)>();
        for(int i=0;i<4166;i++)
        {
            RoomPoint p=new((i%32-16)*16,(i/32%16-8)*16,(i/512-4)*16);
            ulong mask=i switch {
                <64=>1UL<<i,64=>0,65=>ulong.MaxValue,66=>1,67=>~1UL,
                68=>0xffff,69=>0xaaaaaaaaaaaaaaaaUL,_=>0};
            for(int j=0;j<64;j++)
            {
                if(i>=70 && rng.Next(64)<1+i%63)mask|=1UL<<j;
                if((mask&(1UL<<j))!=0)w.StageCell(Cell(p,j),true);
            }
            blocks.Add((p,mask));
        }
        var published=w.Publish();
        var recording=Wrap(published);
        foreach(var (p,expected) in blocks)
        {
            Need(Oracle(published,p)==expected);
            foreach(var view in new[]{published,recording})
            {
                long reads=heat.Reads,classes=heat.Classes;
                Need(Read(heat,view,p)==expected);
                long points=(original||profile==OccupancyProfile.Lean)&&expected!=0&&expected!=ulong.MaxValue?64:0;
                Need(heat.Reads==reads+points&&heat.Classes==classes+1,"diagnostic counter");
            }
        }
        var first=blocks[0].P;
        var a=Grid.ResolveFinest(Cell(first,0),3);
        if(profile==OccupancyProfile.Lean)
            Reject<NotSupportedException>(()=>recording.CopyOccupied(a,new GridPoint[64]));
        else
        {
            var shortRead=recording.CopyOccupied(a,[]);
            Need(!shortRead.IsExact&&shortRead.Stop==OccupancyRegionStop.OutputCapacity);
            var limited=recording.CopyOccupied(a,new GridPoint[64],0);
            Need(!limited.IsExact&&limited.Stop==OccupancyRegionStop.WorkBudget);
        }
        w.StageRegion(a,OccupancyAuthority.Unavailable);
        var unknown=w.Publish();
        foreach(var v in new[]{unknown,Wrap(unknown)})
        {
            Reject<InvalidOperationException>(()=>Read(heat,v,first));
            Need(Read(heat,v,new(400000000,0,0))==0);
        }
        Parallel.For(0,4,k=>{
            var r=Reader();
            foreach(var (p,expected) in blocks)Need(Read(r,k%2==0?recording:published,p)==expected);
        });
        foreach(int t in new[]{int.MinValue,-400000000,-16,0,16,400000000,int.MaxValue-15})
        {
            var p=new RoomPoint(t,t,t);
            var far=new OccupancyWorld(Grid,profile);
            far.StageCell(Cell(p,63),true);
            var v=far.Publish();
            Need(Oracle(v,p)==1UL<<63 && Read(heat,v,p)==1UL<<63);
        }
        for(int i=0;i<100;i++)Need(Read(heat,published,first)==1);
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++)Need(Read(heat,published,first)==1);
        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Console.WriteLine($"{profile} {blocks.Count} words, bare + recorded, four concurrent historical readers, mixed allocation {bytes} B");
        Need(bytes==0,"mixed allocations");
    }

    static void Edits(OccupancyProfile profile)
    {
        OccupancyWorld Shell()
        {
            var owner=new OccupancyWorld(Grid,profile);
            owner.StageCell(new(7,7,7),true);
            return owner;
        }
        var w=Shell();
        var a=w.Publish();
        var h=Room(a);
        h.Heater(1,new(5,5,5),80);
        h.Advance(.125);
        RoomFlow Bind(OccupancyView v)=>new(v,4,[new(new(1,1,1),new(5,1,1),.05),
            new(new(5,1,1),new(1,1,1),.05)]) {Bounds=(default,End)};
        var other=Shell().Publish();
        Need(a.Revision==other.Revision&&!a.SharesPublicationWith(other));
        Reject<InvalidOperationException>(()=>h.Bind(Bind(other),1));
        h.Bind(Bind(a),1);
        var held=h.Publish();
        var cells=held.Cells.ToArray();
        var before=(h.Input,h.Energy,h.Exported,h.Imported,h.Stable,h.Steps,h.Rebuilds,h.Bindings);
        w.StageCell(new(1,1,1),true);
        var last=Grid.ResolveFinest(new(4,4,4),3);
        w.StageRegion(last,OccupancyAuthority.Unavailable);
        var gap=w.Publish();
        Reject<InvalidOperationException>(()=>h.Replace(gap));
        Reject<InvalidOperationException>(()=>Room(gap));
        Need(h.Publish().Cells.SequenceEqual(cells)&&h.Streams==2&&
            before==(h.Input,h.Energy,h.Exported,h.Imported,h.Stable,h.Steps,h.Rebuilds,h.Bindings));
        Reject<InvalidOperationException>(()=>h.Bind(Bind(gap),1));
        h.Bind(Bind(a),1);
        h.Advance(.125);
        w.StageRegion(last,OccupancyAuthority.Empty);
        var valid=w.Publish();
        h.Replace(valid);
        Need(h.Streams==0&&h.Exported!=0);
        Reject<InvalidOperationException>(()=>h.Bind(Bind(a),1));
        h.Bind(Bind(valid),1);
        w.StageCell(new(3,1,0),true);
        w.StageCell(new(3,1,0),false);
        var cancel=w.Publish();
        h.Replace(cancel);
        Need(h.Streams==0);
        if(!cancel.SharesPublicationWith(valid))Reject<InvalidOperationException>(()=>h.Bind(Bind(valid),1));
        h.Bind(Bind(cancel),1);
        w.StageCell(new(10000,0,0),true);
        var remote=w.Publish();
        Need(!cancel.SharesPublicationWith(remote));
        h.Replace(remote);
        Reject<InvalidOperationException>(()=>h.Bind(Bind(cancel),1));
        h.Bind(Bind(remote),1);
        h.Advance(.125);h.VerifyConnections();
        Need(h.Input==30&&h.Streams==2&&Math.Abs(h.Residual)<=h.Tolerance&&held.Cells.SequenceEqual(cells));
        Need(a.GetCell(new(7,7,7))==PointOccupancy.Occupied&&Read(h,a,default)==0);
        Console.WriteLine($"{profile} reject, repair, cancellation, remote rebinding and progress passed");
    }

    static void Main(string[] args)
    {
        if(args.SequenceEqual(["inventory"]))
        {
            Console.WriteLine($"GridPoint bytes {Unsafe.SizeOf<GridPoint>()}");
            var library=typeof(RoomHeat).Assembly;
            Console.WriteLine(library.FullName);
            foreach(var r in library.GetReferencedAssemblies().OrderBy(r=>r.Name))
                Console.WriteLine($"requires {r.FullName}");
            foreach(var f in library.GetCustomAttributes<InternalsVisibleToAttribute>().OrderBy(f=>f.AssemblyName))
                Console.WriteLine($"friend {f.AssemblyName}");
            foreach(var t in library.GetExportedTypes().OrderBy(t=>t.FullName))
            {
                Console.WriteLine($"type {t.FullName} : {t.BaseType}");
                foreach(var m in t.GetMembers(BindingFlags.DeclaredOnly|BindingFlags.Public|
                        BindingFlags.Instance|BindingFlags.Static).OrderBy(m=>m.ToString()))
                    Console.WriteLine($"{m.MemberType} {m}");
            }
            return;
        }
        bool original=args.Contains("original");
        Need(Unsafe.SizeOf<GridPoint>()==24);
        foreach(var profile in Enum.GetValues<OccupancyProfile>())
        {
            Words(profile,original);
            Edits(profile);
        }
        var reader=Reader();
        var big=new DomainLattice(12,12,12,12);
        var uniform=new OccupancyWorld(big,OccupancyProfile.Uniform);
        uniform.StageRegion(big.ResolveFinest(default,0),OccupancyAuthority.Occupied);
        var full=uniform.Publish();
        uniform.StageCell(new(3,3,3),false);
        Need(Read(reader,full,default)==ulong.MaxValue);
        Need(Read(reader,Wrap(uniform.Publish()),default)==~(1UL<<63));
        for(int i=0;i<64;i++)
        {
            var w=new OccupancyWorld(Grid,OccupancyProfile.Uniform);
            w.StageCell(new(4,0,0),true);
            w.StageRegion(Grid.ResolveFinest(Cell(default,i),5),OccupancyAuthority.Unavailable);
            var hole=w.Publish();
            Need(hole.GetCell(Cell(default,i))==PointOccupancy.Nonresident);
            Reject<InvalidOperationException>(()=>Read(reader,hole,default));
            Reject<InvalidOperationException>(()=>Read(reader,Wrap(hole),default));
            Need(Read(reader,hole,new(16,0,0))==1);
        }
        var wide=new WsvtWorld(new(6,6,6,6),WsvtLayout.Paged);
        wide.StageCell(new(2,0,0),true);
        Need(Read(reader,Wrap(new OccupancyView(wide.Publish())),default)==4);
        Reject<ArgumentException>(()=>new RoomHeat(4,new(-1,0,0),End,full));
        Reject<ArgumentException>(()=>new RoomHeat(4,default,new(32,31,32),full));
        Reject<ArgumentOutOfRangeException>(()=>new OccupancyWorld(new(1,1,1,1)));
        Reject<ArgumentOutOfRangeException>(()=>Grid.ResolveFinest(default,6));
        Reject<InvalidOperationException>(()=>Room(default));
        // Historical RoomHeat uses finest indices even on non-metre input. Preserve
        // index behaviour without certifying a physical rescale.
        var scaled=new OccupancyWorld(new(4,3,5,4));
        scaled.StageCell(new(1,2,3),true);
        Need(Read(reader,scaled.Publish(),default)==1UL<<57);
        Console.WriteLine("PASS inherited 4096 m, 64 fine gaps, WSVT recording, bounds and index semantics");
    }
}
