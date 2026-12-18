using ChunkLab;
#if GODOT
using SpatialLab;
using System.Numerics;
using static SpatialLab.PointOccupancy;
#endif
using N=Spatial.Next;
using Snapshot=Ordinary.Snapshot;
#if GODOT
namespace Consolidation;
#else
namespace Baseline;
#endif

internal sealed class Owner
{
    internal readonly N.OccupancyWorld? Native;
    internal readonly Ordinary.Writer? Writer;
    internal readonly SandboxChunks? Fixed;
    internal readonly ChunkWriter? Custom;
    internal readonly OccupancyWorld? Core;
    internal readonly Tuned.Writer? Path;
    readonly bool trim;
    internal Owner(string m,Ordinary.Travel mode=Ordinary.Travel.Direct,bool bounded=true)
    {
        switch(m){
            case "Next":Native=new((N.Travel)mode);break;
            case "F1":case "F2":case "Dense":Writer=new(m=="F2",m=="Dense",mode,bounded);break;
            case "F3":Fixed=new(true);break;
            case "C":Path=new();break;
            case "E1":case "L2":case "L0":trim=m=="E1";Custom=new(m=="L0"?LocalOrder.Linear:LocalOrder.Nested);break;
            case "F0":case "Lean":case "Uniform":Core=new(Program.Grid,m=="Lean"?OccupancyProfile.Lean:
                m=="Uniform"?OccupancyProfile.Uniform:OccupancyProfile.Compact);break;
            default:throw new ArgumentException(m);
        }
    }
    internal int Slots=>Native?.Capacity??Writer?.Capacity??Fixed?.StagingCapacity??Custom?.Capacity??Path?.Capacity??0;
    internal void Set(GridPoint p,PointOccupancy state)
    {
        if(Native!=null)Native.Set(new(p.X,p.Y,p.Z),(N.PointOccupancy)state);
        else if(Writer!=null)Writer.Set(p,state);
        else if(Fixed!=null)Fixed.Set(p,state);
        else if(Custom!=null)Custom.Set(p,state);
        else if(Path!=null)Path.Set(p,state);
        else if(state!=Nonresident)Core!.StageCell(p,state==Occupied);
        else if(((p.X|p.Y|p.Z)&3)==0)Core!.StageRegion(Program.Grid.ResolveFinest(p,2),OccupancyAuthority.Unavailable);
        else throw new NotSupportedException("Core unavailable control needs whole aligned bricks");
    }
    internal Observation Read(bool publish=false)
    {
        if(Native!=null)return new(null,native:publish?Native.Publish():Native.Acquire());
        if(Writer!=null)return new(publish?Writer.Publish():Writer.Acquire());
        if(Fixed!=null)return new(null,new(publish?Fixed.Publish():Fixed.Acquire(),Program.Grid,Program.Bounds));
        if(Path!=null)return new(null,path:publish?Path.Publish():Path.Acquire());
        if(Custom!=null){
            var v=publish?Custom.Publish():Custom.Acquire();
            if(publish&&trim&&Custom.Capacity>64)Custom.TrimIdleForMeasurement();
            return new(null,chunks:v);
        }
        return new(null,publish?Core!.Publish():Core!.Acquire());
    }
}

internal readonly struct Observation(Snapshot? view,SandboxRead existing=default,ChunkView? chunks=null,Tuned.View? path=null,bool word=false,N.OccupancyView? native=null)
{
    internal readonly N.OccupancyView? Native=native;
    internal readonly bool DirectHeat=word;
    internal Observation Heat(bool direct)=>new(View,Existing,Chunks,Path,direct,Native);
    internal readonly Snapshot? View=view;
    internal readonly SandboxRead Existing=existing;
    internal readonly ChunkView? Chunks=chunks;
    internal readonly Tuned.View? Path=path;
    internal long Revision=>Native?.Revision??View?.Revision??Chunks?.Revision??Path?.Revision??Existing.Revision;
    internal DomainLattice Lattice=>Program.Grid;
    internal bool SharesPublicationWith(OccupancyView other)=>Native==null&&View==null&&Chunks==null&&Path==null&&Existing.Chunks==null&&Existing.Core.SharesPublicationWith(other);
    internal PointOccupancy GetCell(GridPoint p)=>Native!=null?(PointOccupancy)Native.GetCell(new(p.X,p.Y,p.Z)):View!=null?View.GetCell(p):Chunks!=null?Chunks.GetCell(p):Path!=null?Path.GetCell(p):Existing.GetCell(p);
    internal RegionResult Classify(CellAddress a)
    {
        var box=Lattice.GetFinestBounds(a);
        var p=box.Min;int size=(int)(box.Max.X-p.X);
        if(Native!=null){
            var r=Native.Classify(new(p.X,p.Y,p.Z),size);
            return new((RegionOccupancy)r.Occupancy,(QueryStop)r.Stop);
        }
        if(View!=null)return View.Classify(p,size);
        if(Chunks!=null)return Chunks.Classify(p,size);
        if(Path!=null)return Path.Classify(p,size);
        if(Existing.Chunks==null||size==8)return Existing.Classify(a);
        if(size==4){
            var (w,g)=Mask(p);
            return Result(BitOperations.PopCount(w),64,g!=0);
        }
        if(size!=16)throw new NotSupportedException();
        var c=Existing.Chunks.Find(SandboxChunks.Key(p));
        return Result(c?.Count??0,4096,(c?.Gaps??0)!=0);
    }
    static RegionResult Result(int n,int total,bool gap)=>gap?new(RegionOccupancy.Unresolved,QueryStop.Nonresident):
        new(n==0?RegionOccupancy.Empty:n==total?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
    internal OccupiedCells CopyOccupied(CellAddress a,Span<GridPoint> dst)
    {
        var box=Lattice.GetFinestBounds(a);
        var p=box.Min;int size=(int)(box.Max.X-p.X);
        if(Native!=null){
            Span<N.GridPoint> tmp=stackalloc N.GridPoint[Math.Min(dst.Length,size*size*size)];
            var r=Native.Copy(new(p.X,p.Y,p.Z),tmp,size);
            for(int i=0;i<r.Written;i++)dst[i]=new(tmp[i].X,tmp[i].Y,tmp[i].Z);
            return new(r.Written,(OccupancyRegionStop)r.Stop,r.SawUnavailable);
        }
        if(View!=null)return View.Copy(p,dst,size);
        if(Chunks!=null)return Chunks.Copy(p,dst,size);
        if(Path!=null)return Path.Copy(p,dst,size);
        if(Existing.Chunks==null||size==8)return Existing.CopyOccupied(a,dst);
        throw new NotSupportedException("Fixed enumeration is native 8-cube only");
    }
    internal (ulong bits,ulong gaps) Mask(GridPoint p){
        if(Native!=null)return Native.Mask(new(p.X,p.Y,p.Z));
        if(View!=null)return View.Mask(p);
        if(Path!=null){var b=Path.Mask(p);return(b.OccupiedBits,~b.KnownBits);}
        if(Chunks!=null)return Chunks.Mask(p);
        if(Existing.Chunks==null||((p.X|p.Y|p.Z)&3)!=0)return Program.PointMask(this,p);
        var c=Existing.Chunks.Find(SandboxChunks.Key(p));
        if(c==null)return default;
        int start=(int)((p.X&8)|((p.Y&8)<<1)|((p.Z&8)<<2)|(p.Z&7));
        int offset=(int)((p.Y&4)*8+(p.X&4));
        ulong w=0,g=0;
        for(int i=0;i<16;i++){
            int shift=offset+8*(i%4);
            w|=(c.Bits[start+i/4]>>shift&15UL)<<(4*i);
            if(c.Unknown!=null)g|=(c.Unknown[start+i/4]>>shift&15UL)<<(4*i);
        }
        return(w,g);
    }
    internal (int Count,bool Gap) Count8(GridPoint p,bool any){
        if(Native!=null){
            if(!any)return Native.Count(new(p.X,p.Y,p.Z));
            var a=Native.Presence(new(p.X,p.Y,p.Z));return (a==N.PointOccupancy.Occupied?1:0,a==N.PointOccupancy.Nonresident);
        }
        if(View!=null){
            if(!any)return View.Count(p);
            var a=View.Presence(p);
            return(a==Occupied?1:0,a==Nonresident);
        }
        var chunk=Existing.Chunks!.Find(SandboxChunks.Key(p));
        if(chunk==null)return default;
        int start=(int)((p.X&8)|((p.Y&8)<<1)|((p.Z&8)<<2)),n=0;bool gap=false;
        for(int i=start;i<start+8;i++){
            if(any&&chunk.Bits[i]!=0)return(1,false);
            n+=BitOperations.PopCount(chunk.Bits[i]);gap|=(chunk.Unknown?[i]??0)!=0;
        }
        return(n,gap);
    }
    internal BrickRayResult Cast(VoxelRay ray,RayQuery query=RayQuery.Closest){
        if(Native!=null){
            var h=Native.Cast(Program.World,Program.ToNext(ray),(N.RayQuery)query);
            return new((RayProof)h.Proof,(QueryStop)h.Stop,h.Candidate is {} c?
                new WorldVoxelHit(new(c.Cell.X,c.Cell.Y,c.Cell.Z),new(c.Interval.Enter,c.Interval.Exit)):null,(QueryStop)h.EarlierGap);
        }
        if(View!=null){
            var a=View.Cast(Program.Bounds,ray,query);return new(a.Proof,a.Stop,a.Candidate,a.EarlierGap);
        }
        if(Chunks!=null)return Chunks.Cast(Program.Bounds,ray,query);
        if(Path!=null){
            var a=Path.Cast(Program.Bounds,ray,query);return new(a.Proof,a.Stop,a.Candidate,a.EarlierGap);
        }
        if(Existing.Chunks==null)return Existing.Core.Cast(ray,query).Backing;
        var hit=Existing.Cast(ray).Backing;
        return query==RayQuery.Closest?hit:hit.Candidate!=null?new(RayProof.Hit,QueryStop.Complete):hit;
    }
}

static partial class Program
{
    static readonly string[] Orders=["F0","F2","F3","Next"];
    static readonly int[] Sizes=[256,1024,4096,8192,16384,32768,65536];
    static Owner Roots(string m,int n,bool bounded=true,Ordinary.Travel mode=Ordinary.Travel.Direct){
        var s=new Owner(m,mode,bounded);
        for(int i=0;i<n;i++)s.Set(new(16*i,0,0),Occupied);
        s.Read(true);return s;
    }
    static Owner Load(string m,PointOccupancy[] map){
        var w=new Owner(m);
        for(int i=0;i<map.Length;i++)if(map[i]!=Empty)w.Set(Cell(i),map[i]);
        w.Read(true);return w;
    }
    internal static (ulong bits,ulong gaps) PointMask(Observation v,GridPoint p){
        ulong w=0,g=0;
        for(int i=0;i<64;i++){
            var s=v.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(s==Occupied)w|=1UL<<i;
            if(s==Nonresident)g|=1UL<<i;
        }
        return(w,g);
    }
}
