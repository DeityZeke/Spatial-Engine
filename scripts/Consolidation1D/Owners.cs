global using static SpatialLab.PointOccupancy;
using ChunkLab;
using Micro;
namespace Baseline;

internal readonly struct Observation(SandboxRead existing,ChunkView? chunks,View? path=null)
{
    internal static BrickRayResult Adapt(CastResult a)=>new(a.Proof,a.Stop,a.Candidate,a.EarlierGap);
    internal readonly View? Path=path;
    internal readonly SandboxRead Existing=existing;
    internal readonly ChunkView? Chunks=chunks;
    internal DomainLattice Lattice => Program.Grid;
    internal long Revision => Path?.Revision ?? Chunks?.Revision ?? Existing.Revision;
    internal PointOccupancy GetCell(GridPoint p)=>Path!=null?Path.GetCell(p):Chunks==null ? Existing.GetCell(p) : Chunks.GetCell(p);
    internal RegionResult Classify(CellAddress a)=>Path!=null?Path.Classify(Lattice.GetFinestBounds(a).Min):Chunks==null ? Existing.Classify(a) :
        Chunks.Classify(Lattice.GetFinestBounds(a).Min);
    internal OccupiedCells CopyOccupied(CellAddress a,Span<GridPoint> dst)=>Path!=null?Path.Copy(Lattice.GetFinestBounds(a).Min,dst):Chunks==null ?
        Existing.CopyOccupied(a,dst) : Chunks.Copy(Lattice.GetFinestBounds(a).Min,dst);
    internal BrickRayResult Cast(VoxelRay ray)=>Path!=null?Adapt(Path.Cast(Program.Bounds,ray)):Chunks==null ? Existing.Cast(ray).Backing : Chunks.Cast(Program.Bounds,ray);
}

internal sealed class Owner
{
    internal readonly Writer? Path;
    internal readonly SandboxChunks? Fixed;
    internal readonly ChunkWriter? Custom;
    internal readonly OccupancyWorld? Core;
    internal readonly WsvtWorld? Wide;
    internal Owner(string model)
    {
        switch(model)
        {
            case "C":case "Cells":case "C1":case "C2":
                Path=new(model=="Cells"?Packing.WithoutBricks:Packing.Adaptive,
                    model=="C1"?Discovery.Bounds:model=="C2"?Discovery.Coarse:Discovery.Direct);break;
            case "A3":case "A4":Fixed=new(model=="A3");break;
            case "A0":case "A1":case "A2":
                Core=new(Program.Grid,model=="A0"?OccupancyProfile.Compact:model=="A1"?OccupancyProfile.Lean:OccupancyProfile.Uniform);
                break;
            case "W2":Wide=new(Program.Grid,WsvtLayout.Paged);break;
            case "T0":case "T1":case "T2":Custom=new(EncodingPolicy.C2,(Travel)(model[1]-'0'));break;
            case "L0":case "L0M":case "L1":case "L2":case "L3":
                Custom=new(Program.Order(model));break;
            default:Custom=new(Enum.Parse<EncodingPolicy>(model));break;
        }
    }
    internal void Set(GridPoint p,PointOccupancy value)
    {
        if(Path!=null)Path.Set(p,value);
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
        if(Path!=null)return new(default,null,publish?Path.Publish():Path.Acquire());
        if(Custom!=null) return new(default,publish?Custom.Publish():Custom.Acquire());
        if(Fixed!=null) return new(new(publish?Fixed.Publish():Fixed.Acquire(),Program.Grid,Program.Bounds),null);
        if(Wide!=null) return new(new OccupancyView(publish?Wide.Publish():Wide.Acquire()),null);
        return new(publish?Core!.Publish():Core!.Acquire(),null);
    }
}

static partial class Program
{
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    static readonly string[] Orders=["L0","L2","C"];
    static readonly string[] Variants=["L0","L2","C","Cells"];
    static readonly int[] Holds=[0,1,2,4,8];
    internal static LocalOrder Order(string m)=>m=="L2"?LocalOrder.Nested:LocalOrder.Linear;
    static void Register(string id)
    {
        switch(id){
            case "checks":StateChecks();Differential();FineChecks();break;
            case "preflight":Queries();Masks();Changes();Scale();Detail();Rays();Integration();Reuse();
                Log(new{kind="preflight",cases=jobs.Count});jobs.Clear();break;
            case "queries":Queries();break;
            case "masks":Masks();break;
            case "changes":Changes();break;
            case "scale":Scale();break;
            case "detail":Detail();break;
            case "rays":Rays();break;
            case "consumers":Integration();Reuse();break;
            case "memory":Memory();break;
            case "audit":Audit();break;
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
