using Boundary;
using N=Spatial.Next;
using C=SpatialLab;

// Signed mixed 4 m blocks. This is an external consumer of both public readers.
sealed class Scene
{
    public readonly N.OccupancyWorld Writer=new();
    public readonly N.OccupancyView View;
    public readonly C.OccupancyView Core;
    public readonly N.GridPoint[] Native=new N.GridPoint[256];
    public readonly C.GridPoint[] Other=new C.GridPoint[256];
    public readonly P3[] Millimetres=new P3[256];
    public readonly Word[] Expected=new Word[256];
    public readonly Word[] Encoded=new Word[256];
    public readonly Word[] Prepared=new Word[256];
    public readonly int[] Tape=Enumerable.Range(0,4096).Select(i=>i%256).ToArray();
    public readonly Scale Pitch;
    public readonly long Extent;
    public static void Check(bool ok)
    {
        if(!ok) throw new InvalidDataException("material support or state");
    }

    public Scene(long shift=0,long extent=128,int unrelated=0,int pitch=1000,bool shuffle=false)
    {
        Extent=extent;
        Pitch=new Scale(pitch,1);
        var core=new C.OccupancyWorld(new(5,5,5,5));
        var rng=new Random(17117);
        for(int j=0;j<256;j++)
        {
            long x=shift+(j%16-8)*4,y=(j/16-8)*4,z=-4;
            Native[j]=new(x,y,z);
            Other[j]=new(x,y,z);
            Millimetres[j]=new(checked(x*pitch),y*pitch,z*pitch);
            ulong material=0;
            for(int k=0;k<64;k++)
            {
                if(rng.Next(4)!=0)continue;
                material|=1UL<<k;
                long u=x+k%4,v=y+k/4%4,w=z+k/16;
                Writer.Set(new(u,v,w),N.PointOccupancy.Occupied);
                core.StageCell(new(u,v,w),true);
            }
            Expected[j]=new(material,0);
            Encoded[j]=Expected[j].Morton();
        }
        for(int i=0;i<unrelated;i++) Writer.Set(new(0,64,16L*i),N.PointOccupancy.Occupied);
        if(shuffle)rng.Shuffle(Tape);
        View=Writer.Publish();
        Core=core.Publish();
        Refresh();
    }
    public void Refresh()
    {
        for(int i=0;i<256;i++) Prepared[i]=Hot.Get(View,Native[i]);
    }
    public void Verify()
    {
        for(int i=0;i<256;i++)
        {
            var p=Native[i];
            Check(Prepared[i]==Expected[i] && Hot.Points(View,p)==Expected[i] &&
                Hot.Points(Core,Other[i])==Expected[i] && Encoded[i].Linear()==Expected[i]);
            Check(Hot.Resolved(Millimetres[i],Pitch)==p);
            if(Pitch.Try(1000,Policy.Exact,out var width) && width==1)
                Check(Hot.Convert(Millimetres[i])==p && Hot.ConvertCore(Millimetres[i])==Other[i]);
            var edge=p with {X=p.X-1,Y=p.Y-1,Z=p.Z-1};
            if(edge.X>=-N.GridPoint.Limit)Check(Hot.Points(View,edge)==Hot.Get(View,edge));
        }
    }
}

static class Hot
{
    public static N.GridPoint Convert(P3 p)
    {
#if VAR_E
        return NextPort.Convert(p.X,p.Y,p.Z);
#else
        return NextPort.Convert(p);
#endif
    }
    public static C.GridPoint ConvertCore(P3 p)
    {
#if VAR_E
        return OriginalPort.Convert(p.X,p.Y,p.Z);
#else
        return OriginalPort.Convert(p);
#endif
    }
    public static N.GridPoint Resolved(P3 p,Scale pitch) => new(pitch.Exact(p.X),pitch.Exact(p.Y),pitch.Exact(p.Z));
    public static Word Get(N.OccupancyView view,N.GridPoint p)
    {
        var (b,g)=view.Mask(p);
        return new(b,g);
    }
    public static Word Points(N.OccupancyView view,N.GridPoint p)
    {
        ulong bits=0,gaps=0;
        for(int i=0;i<64;i++)
        {
            var s=view.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(s==N.PointOccupancy.Occupied)bits|=1UL<<i;
            else if(s!=N.PointOccupancy.Empty)gaps|=1UL<<i;
        }
        return new(bits,gaps);
    }
    public static Word Points(C.OccupancyView view,C.GridPoint p)
    {
        var region=view.Classify(view.Lattice.ResolveFinest(p,view.Lattice.MaxDepth-2));
        if(region.Stop!=C.QueryStop.Complete)throw new InvalidDataException();
        if(region.Occupancy==C.RegionOccupancy.Empty)return default;
        if(region.Occupancy==C.RegionOccupancy.Full)return new(ulong.MaxValue,0);
        ulong bits=0,gaps=0;
        for(int i=0;i<64;i++)
        {
            var s=view.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(s==C.PointOccupancy.Occupied)bits|=1UL<<i;
            else if(s!=C.PointOccupancy.Empty)gaps|=1UL<<i;
        }
        return new(bits,gaps);
    }
    public static ulong Consume(Word w) => w.Gaps==0?w.Bits:throw new InvalidDataException("unknown material");
    public static long Key(P3 p) => Ops.RootKey(p);
    public static ulong Native(Scene s,int j) => Consume(Get(s.View,s.Native[j]));
    public static ulong Rebuild(Scene s,int j)
    {
        var p=s.Other[j];
        return Consume(Get(s.View,new(p.X,p.Y,p.Z)));
    }
    public static ulong Checked(Scene s,int j) => Consume(Get(s.View,Convert(s.Millimetres[j])));
    public static ulong Bounded(Scene s,int j)
    {
        var p=s.Native[j];
        if(p.X< -s.Extent || p.X>s.Extent-4 || p.Y< -s.Extent || p.Y>s.Extent-4 || p.Z< -s.Extent || p.Z>s.Extent-4)
            throw new ArgumentOutOfRangeException();
        return Consume(Get(s.View,p));
    }
    public static ulong Offset(Scene s,int j)
    {
        var p=s.Native[j];
        return Consume(Get(s.View,new(p.X-1,p.Y-1,p.Z-1)));
    }
    public static ulong Roundtrip(Scene s,int j) => Consume(Get(s.View,s.Native[j]).Morton().Linear());
    public static ulong CorePoints(Scene s,int j) => Consume(Points(s.Core,s.Other[j]));
    public static ulong CoreChecked(Scene s,int j) => Consume(Points(s.Core,ConvertCore(s.Millimetres[j])));
    public static ulong NextPoints(Scene s,int j) => Consume(Points(s.View,s.Native[j]));
    public static ulong Cached(Scene s,int j) => Consume(s.Prepared[j]);
    public static ulong Decode(Scene s,int j) => Consume(s.Encoded[j].Linear());
    public static ulong ViaScale(Scene s,int j) => Consume(Get(s.View,Resolved(s.Millimetres[j],s.Pitch)));
    public static ulong PerPoint(Scene s,int j)
    {
        var p=s.Millimetres[j];
        return Consume(Get(s.View,Resolved(p,new Scale(1000,1))));
    }

    // Separately compiled identical loops for the synthetic boundary comparison.
    public static ulong StaticCalls(Scene s,int count)
    {
        long sum=0;
        for(int i=0;i<count;i++) sum+=Ops.RootKey(s.Millimetres[i&255]);
        return (ulong)sum;
    }
    public static ulong Identity(Scene s,int count)
    {
        long sum=0;
        for(int i=0;i<count;i++)
        {
            var p=s.Native[i&255];
            sum+=(p.X>>4)*31+(p.Y>>4)*7+(p.Z>>4);
        }
        return (ulong)sum;
    }
    public static ulong Copy(Scene s,int count)
    {
        long sum=0;
        for(int i=0;i<count;i++)
        {
            var q=s.Other[i&255];
            N.GridPoint p=new(q.X,q.Y,q.Z);
            sum+=(p.X>>4)*31+(p.Y>>4)*7+(p.Z>>4);
        }
        return (ulong)sum;
    }
    public static ulong Shared(Scene s,int count)
    {
        long sum=0;
        for(int i=0;i<count;i++)
        {
            var q=s.Other[i&255];
            sum+=Ops.RootKey(new(q.X,q.Y,q.Z));
        }
        return (ulong)sum;
    }
}
