global using static SpatialLab.PointOccupancy;
using ChunkLab;
using Tuned;
namespace Baseline;

internal readonly struct Observation(SandboxRead existing,ChunkView? chunks,View? path=null,Pair<Nested>.Snapshot? nested=null,Pair<Ranked>.Snapshot? ranked=null,bool fast=false)
{
    internal static BrickRayResult Adapt(CastResult a)=>new(a.Proof,a.Stop,a.Candidate,a.EarlierGap);
    internal readonly bool Fast=fast;
    internal readonly View? Path=path;
    internal bool SharesPublicationWith(OccupancyView other)=>Path==null&&N==null&&R==null&&Chunks==null&&Existing.Core.SharesPublicationWith(other);
    internal readonly Pair<Nested>.Snapshot? N=nested;
    internal readonly Pair<Ranked>.Snapshot? R=ranked;
    internal readonly SandboxRead Existing=existing;
    internal readonly ChunkView? Chunks=chunks;
    internal DomainLattice Lattice => Program.Grid;
    internal long Revision => N?.Revision??R?.Revision??Path?.Revision ?? Chunks?.Revision ?? Existing.Revision;
    internal PointOccupancy GetCell(GridPoint p)=>N!=null?N.GetCell(p):R!=null?R.GetCell(p):Path!=null?(Fast?Path.ReadDense(p):Path.GetCell(p)):Chunks==null ? Existing.GetCell(p) : Chunks.GetCell(p);
    internal RegionResult Classify(CellAddress a)
    {
        if(Path==null&&Chunks==null&&N==null&&R==null)return Existing.Classify(a);
        var box=Lattice.GetFinestBounds(a);
        var p=box.Min;
        int size=checked((int)(box.Max.X-p.X));
        if(Path!=null)return Path.Classify(p,size);
        if(Chunks!=null)return Chunks.Classify(p,size);
        if(size!=4)throw new NotSupportedException("Matched material binding only");
        var word=N?.Aligned(p)??R!.Aligned(p);
        return word.KnownBits!=ulong.MaxValue?new(RegionOccupancy.Unresolved,QueryStop.Nonresident):
            new(word.OccupiedBits==0?RegionOccupancy.Empty:word.OccupiedBits==ulong.MaxValue?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
    }
    internal OccupiedCells CopyOccupied(CellAddress a,Span<GridPoint> dst)=>Path!=null?Path.Copy(Lattice.GetFinestBounds(a).Min,dst):Chunks==null ?
        Existing.CopyOccupied(a,dst) : Chunks.Copy(Lattice.GetFinestBounds(a).Min,dst);
    internal BrickRayResult Cast(VoxelRay ray)=>Path!=null?Adapt(Path.Cast(Program.Bounds,ray)):Chunks==null ? Existing.Cast(ray).Backing : Chunks.Cast(Program.Bounds,ray);
}

internal sealed class Owner
{
    internal readonly Writer? Path;
    internal readonly Pair<Nested>? N;
    internal readonly Pair<Ranked>? R;
    internal int? Slots=>N?.Capacity??R?.Capacity??Path?.Capacity??Custom?.Capacity??Fixed?.StagingCapacity;
    readonly bool bounded,one,fast;
    internal readonly SandboxChunks? Fixed;
    internal readonly ChunkWriter? Custom;
    internal readonly OccupancyWorld? Core;
    internal readonly WsvtWorld? Wide;
    internal Owner(string model)
    {
        switch(model)
        {
            case "M1":case "M4":N=new(model=="M4");break;
            case "M2":case "M3":R=new(model=="M2");break;
            case "Fast":case "Indexed":one=fast=true;Path=new(mode:model=="Indexed"?Discovery.Coarse:Discovery.Direct);break;
            case "One":one=true;Path=new();break;
            case "C":case "Cells":case "C1":case "C2":
                Path=new(model=="Cells"?Packing.WithoutBricks:Packing.Adaptive,
                    model=="C1"?Discovery.Bounds:model=="C2"?Discovery.Coarse:Discovery.Direct);break;
            case "A3":case "A4":Fixed=new(model=="A3");break;
            case "A0":case "A1":case "A2":
                Core=new(Program.Grid,model=="A0"?OccupancyProfile.Compact:model=="A1"?OccupancyProfile.Lean:OccupancyProfile.Uniform);
                break;
            case "W2":Wide=new(Program.Grid,WsvtLayout.Paged);break;
            case "T0":case "T1":case "T2":Custom=new(ChunkLab.EncodingPolicy.C2,(ChunkLab.Travel)(model[1]-'0'));break;
            case "E1":bounded=true;Custom=new(LocalOrder.Nested);break;
            case "L0":case "L0M":case "L1":case "L2":case "L3":
                Custom=new(Program.Order(model));break;
            default:Custom=new(Enum.Parse<ChunkLab.EncodingPolicy>(model));break;
        }
    }
    internal void Set(GridPoint p,PointOccupancy value)
    {
        if(N!=null)N.Set(p,value);
        else if(R!=null)R.Set(p,value);
        else if(one)Path!.SetOne(p,value);
        else if(Path!=null)Path.Set(p,value);
        else if (Custom!=null) Custom.Set(p,value);
        else if (Fixed!=null) Fixed.Set(p,value);
        else if (value==Nonresident)
        {
            if (((p.X|p.Y|p.Z)&3)!=0) return; // Only whole unknown bricks in core fixtures.
            if (Wide!=null) Wide.StageWord(p,default);
            else Core!.StageRegion(Program.Grid.ResolveFinest(p,2),OccupancyAuthority.Unavailable);
        }
        else if (Wide!=null) Wide.StageCell(p,value==Occupied);
        else Core!.StageCell(p,value==Occupied);
    }
    internal Observation Read(bool publish=false)
    {
        if(N!=null)return new(default,null,nested:publish?N.Publish():N.Acquire());
        if(R!=null)return new(default,null,ranked:publish?R.Publish():R.Acquire());
        if(Path!=null)return new(default,null,publish?(fast?Path.PublishLocal():one?Path.PublishOne():Path.Publish()):Path.Acquire(),fast:fast);
        if(Custom!=null){
            var v=publish?Custom.Publish():Custom.Acquire();
            if(publish&&bounded&&Custom.Capacity>64)Custom.TrimIdleForMeasurement();
            return new(default,v);
        }
        if(Fixed!=null) return new(new(publish?Fixed.Publish():Fixed.Acquire(),Program.Grid,Program.Bounds),null);
        if(Wide!=null) return new(new OccupancyView(publish?Wide.Publish():Wide.Acquire()),null);
        return new(publish?Core!.Publish():Core!.Acquire(),null);
    }
}

static partial class Program
{
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    static readonly string[] Orders=["L0","L2","E1","C","Fast"];
    static readonly string[] Variants=["L0","L2","C","Cells"];
    static readonly int[] Holds=[0,1,2,4,8];
    internal static LocalOrder Order(string m)=>m=="L2"?LocalOrder.Nested:LocalOrder.Linear;
    static void Register(string id)
    {
        switch(id){
            case "consumers":Integration();Reuse();Thermal();break;
            case "play":Play();Rays();break;
            case "preflight":Integration();Reuse();Thermal();Play();Rays();FineProofs();
                Log(new{kind="preflight",cases=jobs.Count});jobs.Clear();break;
            case "detail":FineJobs();break;
            case "regional":Regional();break;
            case "queries":QueryJobs();break;
            case "audit":Audit();break;
            case "checks":StateChecks();Differential();ReplacementChecks();break;
            case "changes":Singles();break;
            case "matrix":Matrix(false);break;
            case "scale":Matrix(true);break;
            case "memory":Memory();break;
            case "parts":Parts();break;
            default:throw new ArgumentException(id);
        }
    }
    static Owner Load(string m,PointOccupancy[] map)
    {
        var s=new Owner(m);
        for(int i=0;i<map.Length;i++) if(map[i]!=Empty) s.Set(Cell(i),map[i]);
        s.Read(true);
        return s;
    }
    static Owner Roots(string m,int n)
    {
        var s=new Owner(m);
        for(int i=0;i<n;i++) s.Set(new(i*16,0,0),Occupied);
        s.Read(true);
        return s;
    }
}
