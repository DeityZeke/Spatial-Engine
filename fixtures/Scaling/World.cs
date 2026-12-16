using SpatialLab.Flow;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal sealed record Case(string Name,string Kind="forest",int Width=64,int Height=32,int Length=64,
    int Spacing=8,int Seed=1729,int Form=1,string Distribution="random",double Pitch=1,
    int Count=3,double Size=2,double Gap=2,int Thickness=1,int Rows=1,int Interval=4,
    int ForestEnd=0,int Clearing=0,bool Terrain=false,bool Restricted=false,bool Half=false,bool AlignPosts=false)
{
    public int W=>checked((int)Math.Round(Width/Pitch));
    public int H=>checked((int)Math.Round(Height/Pitch));
    public int L=>checked((int)Math.Round(Length/Pitch));
    public long Cells=>checked((long)W*H*L);
    public int Distance(double metres)=>Math.Max(1,(int)Math.Round(metres/Pitch,MidpointRounding.AwayFromZero));
    public static Case Posts(string name="posts")=>new(name,"posts",32,8,48);
    public static Case Check(int n=16)=>new("checker"+n,"checker",n,n,32,Size:1,Restricted:true);
    public static Case[] Principal=>[new("sparse",Spacing:16),new("dense",Spacing:4),Posts(),Check()];
}

internal sealed class Limit(string reason):Exception(reason);

internal sealed class World
{
    internal readonly Case C;
    internal readonly OccupancyWorld Store;
    internal OccupancyView Geometry;
    internal readonly WindBox Box;
    internal readonly ActiveFlowObservation Flow;
    internal readonly HashSet<GridPoint> Cells=[];
    internal long Trees,Bricks,Attempts,Estimate;
    internal int End;
    internal double GenerationMs,OccupancyMs,EditMs;
    internal readonly List<GridPoint> Trunks=[];
    internal static long Budget=2L<<30;
    private readonly long start=Stopwatch.GetTimestamp();

    internal World(string name,Downstream.WindScene scene,bool restricted,bool posts=false)
    {
        Box=scene.Box;
        C=new(name,posts?"posts":"wall",Box.Width,Box.Height,Box.Length,Restricted:restricted);
        Store=scene.World;
        Flow=scene.Flow;
        Geometry=scene.Geometry;
        End=9;
    }

    public World(Case c)
    {
        C=c;
        if(c.W<1 || c.H<1 || c.L<1 || c.L>2048 || c.W>2048 || c.H>64 || c.Spacing<2)
            throw new Limit("extent");
        Box=new(0,0,c.W,c.H,c.L);
        Store=new(new DomainLattice(4,4,4,4));
        Flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(FlowSource.Uniform(Store.Lattice,
            System.Numerics.Vector3.UnitZ),0,4,4))).Acquire();
        End=8+c.Thickness;
        if(c.Kind=="forest") Forest();
        if(c.Kind=="posts")
        {
            double left=(c.Width-c.Count*c.Size-(c.Count-1)*c.Gap)/2;
            if(c.AlignPosts) left=Math.Floor(left);
            for(int r=0;r<c.Rows;r++)
            {
                int z=8+r*(c.Thickness+c.Interval);
                for(int i=0;i<c.Count;i++) Put(left+i*(c.Size+c.Gap)+(c.Distribution=="stagger" ? r%2:0),
                    0,z,c.Size,c.Half?c.Height/2d:c.Height,c.Thickness);
                End=z+c.Thickness;
            }
        }
        if(c.Kind=="checker")
        {
            int span=c.Restricted?c.Width:16;
            for(int y=0;y*c.Size<span;y++) for(int x=0;x*c.Size<span;x++)
                if(((x+y)&1)==0) Put((c.Width-span)/2d+x*c.Size,(c.Height-span)/2d+y*c.Size,8,
                    c.Size,c.Size,1);
        }
        var bricks=new HashSet<GridPoint>();
        foreach(var p in Cells) bricks.Add(new(p.X>>2,p.Y>>2,p.Z>>2));
        Bricks=bricks.Count;
        Estimate=checked((32L<<20)+Cells.Count*384L+Bricks*4096L+Trees*96);
        if(Estimate>Budget) throw new Limit($"occupancy estimate {Estimate} > {Budget}");
        GenerationMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long t=Stopwatch.GetTimestamp();
        int iCell=0;
        foreach(var p in Cells)
        {
            if((++iCell&4095)==0) Guard();
            Store.StageCell(p,true);
        }
        Geometry=Store.Publish();
        OccupancyMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        Guard();
    }
    private void Guard()
    {
        if(Stopwatch.GetElapsedTime(start).TotalSeconds>60) throw new Limit($"generation timeout after {Attempts} cells");
    }
    private void Put(double x,double y,double z,double w,double h,double l)
    {
        double p=C.Pitch;
        int Low(double v)=>Math.Max(0,(int)Math.Floor(v/p));
        int High(double v,int n)=>Math.Min(n,(int)Math.Ceiling(v/p));
        int x0=Low(x),y0=Low(y),z0=Low(z),x1=High(x+w,C.W),y1=High(y+h,C.H),z1=High(z+l,C.L);
        Attempts=checked(Attempts+(long)(x1-x0)*(y1-y0)*(z1-z0));
        if(Attempts>1000000) throw new Limit($"staging cap at {Trees} trees, {Attempts} projected cell visits");
        for(int k=z0;k<z1;k++) for(int v=y0;v<y1;v++) for(int u=x0;u<x1;u++) Cells.Add(new(u,v,k));
    }
    private void Forest()
    {
        var c=C;
        int s=c.Spacing;
        long potential=checked((long)(c.Width/s)*(c.Length/s));
        if(potential>350000 || checked(potential*128+(32L<<20))>Budget) throw new Limit("population budget");
        Random rng=new(c.Seed),detail=new(c.Seed^715);
        End=c.ForestEnd==0?c.Length:c.ForestEnd;
        for(int z=0;z+s<=c.Length;z+=s)
        {
            Guard();
            if(c.Terrain) Put(0,0,z,c.Width,1+(z/s)%3,s);
            for(int x=0;x+s<=c.Width;x+=s)
            {
                int u=x+s/2,k=z+s/2;
                switch(c.Distribution)
                {
                    case "stagger": u=(u+(z/s%2)*s/2)%c.Width; break;
                    case "random": u=x+rng.Next(s); k=z+rng.Next(s);break;
                    case "cluster":
                        u=(x/(4*s)*4+1)*s+rng.Next(2*s);
                        k=(z/(4*s)*4+1)*s+rng.Next(2*s);break;
                }
                int width=c.Form==1?1:detail.Next(1,3),height=c.Form==1?8:detail.Next(6,13);
                if(k>=End && k<End+c.Clearing || c.Form==0) continue;
                int y=c.Terrain?1+(k/s)%3:0;
                Trunks.Add(new(u,y,k));Trees++;
                Put(u,y,k,width,height,width);
                if(c.Form>=3)
                {
                    Put(u-2,y+height-3,k,5,1,1);
                    Put(u,y+height-2,k-2,1,1,5);
                }
                if(c.Form>=4) Put(u-2,y+height-1,k-2,5,3,5);
            }
        }
    }
    internal void Toggle(bool restore)
    {
        var t=Stopwatch.GetTimestamp();
        var p=Trunks[Trunks.Count/2];
        for(int i=0;i<8;i++) Store.StageCell(p with {Y=p.Y+i},restore);
        Geometry=Store.Publish();
        EditMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }
}
