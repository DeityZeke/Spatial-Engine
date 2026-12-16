using System.Diagnostics;
using System.Numerics;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

internal readonly record struct Heading(int A,int B,float First,float Second)
{
    internal static double Wrap(double degrees)
    {
        if(!double.IsFinite(degrees)) throw new ArgumentOutOfRangeException(nameof(degrees));
        double a=degrees%360;
        return a<0?a+360:a;
    }
    internal static (double X,double Z) Components(double degrees)
    {
        double a=Wrap(degrees),r=(a%90)*Math.PI/180;
        double x=Math.Cos(r),z=a%90==45?x:Math.Sin(r);
        return a switch{<90=>(x,z),<180=>(-z,x),<270=>(-x,-z),_=>(z,-x)};
    }
    internal static Vector3 Unit(double degrees)
    {
        var (x,z)=Components(degrees);
        return new((float)x,0,(float)z);
    }
    internal static Heading Select(int id,double degrees)
    {
        if(id is <1 or >4) throw new ArgumentOutOfRangeException(nameof(id));
        int width=id<3?90:45;
        double a=Wrap(degrees),t=a%width;
        int i=(int)(a/width)*(width/45)%8;
        int j=(i+width/45)%8;
        if(id%2==1 || t==0)
        {
            if(t>=width*.5) i=j;
            return new(i,i,1,0);
        }
        double factor=Math.PI/180,den=Math.Sin(width*factor);
        return new(i,j,(float)(Math.Sin((width-t)*factor)/den),(float)(Math.Sin(t*factor)/den));
    }
    internal static double Squared(Vector3 v)=>(double)v.X*v.X+(double)v.Y*v.Y+(double)v.Z*v.Z;
    internal static Vector3 Bound(Vector3 v,float speed)
    {
        double m=Squared(v),limit=4d*speed;
        if(m<=limit*limit) return v;
        double f=limit/Math.Sqrt(m);
        v=new((float)(v.X*f),(float)(v.Y*f),(float)(v.Z*f));
        while(Squared(v)>limit*limit)
        {
            int j=Math.Abs(v.X)>=Math.Abs(v.Y)?0:1;
            if(Math.Abs(v.Z)>Math.Abs(v[j])) j=2;
            v[j]=MathF.CopySign(MathF.BitDecrement(Math.Abs(v[j])),v[j]);
        }
        return v;
    }

    // Convert the centered original +X fixture once, or accept a +Z world box.
    internal static WebCase WorldBox(WebCase a)
    {
        var b=a.Box;
        if(b.Axis==3) return a;
        if(b.Axis!=1 || b.Width!=64 || b.Length!=64 || b.Inlet!=-32 || b.X!=-32)
            throw new ArgumentException("expected original or world box");
        return a with{Box=b with{Axis=3}};
    }
    internal static HeadingField Prepare(WebCase scene,int d,double angle,bool dense=false)
    {
        var b=scene.Box;
        if(b.Axis!=3 || b.Width is <1 or >64 || b.Length is <1 or >64 || b.Height is <1 or >64 ||
            d is not (3 or 16) || World.Budget<(1536L<<20) ||
            scene.Geometry.Lattice.GetCellSize(scene.Geometry.Lattice.MaxDepth)!=new DomainPoint(1,1,1))
            throw new Limit("directional extent or reserve");
        angle=Wrap(angle);
        if(angle%90!=0) return new Oblique(scene,d,angle).Solve(angle,dense);
        var box=angle switch{
            0=>new WindBox(-b.Inlet-b.Length,b.Y,b.Length,b.Height,b.Width,1){Inlet=b.X},
            90=>b,
            180=>new WindBox(b.Inlet,b.Y,b.Length,b.Height,b.Width,-1){Inlet=-b.X-b.Width},
            _=>b with{Axis=-3,Inlet=-b.Inlet-b.Length}};
        var response=new WeatherResponse(scene with{Box=box},d,dense?1:4,1,out var w,out long temp,out _);
        return new(response.Input,angle,response.Field as BlockField,response.Dense,w.Queries,temp+w.ScratchBytes,null);
    }
}

internal sealed record HeadingField(WebCase Source,double Angle,BlockField? Blocks,DownstreamView? Dense,
    long Queries,long Scratch,Oblique.Ledger? Balance)
{
    internal long Payload=>Blocks?.Payload??Dense?.PayloadBytes??0;
    internal AirSample Read(Vector3 center)=>Blocks!=null?Blocks.Sample(center):Dense?.Sample(center)??default;
    internal DirectionView Acquire(float speed=1)=>new(this,this,new(0,0,1,0),speed);
}

internal readonly record struct DirectionView(HeadingField First,HeadingField Second,Heading Weights,float Speed)
{
    internal AirSample Sample(Vector3 position)=>Sample(position,out _);
    internal AirSample Sample(Vector3 position,out Vector3 before)
    {
        // World half-open cells, even on integer planes under negative axes.
        Vector3 p=new(MathF.Floor(position.X)+.5f,MathF.Floor(position.Y)+.5f,MathF.Floor(position.Z)+.5f);
        var a=First.Read(p);
        before=default;
        if(a.State<=AirState.Solid) return a;
        if(Speed==0) return new(default,AirState.Still);
        if(ReferenceEquals(First,Second))
        {
            before=a.Velocity*Speed;
            return Speed==1?a:new(Heading.Bound(before,Speed),a.State);
        }
        var b=Second.Read(p);
        if(b.State<=AirState.Solid) return b;
        before=(a.Velocity*Weights.First+b.Velocity*Weights.Second)*Speed;
        var result=Heading.Bound(before,Speed);
        return new(result,result==default?AirState.Still:
            a.State==AirState.Exposed && b.State==AirState.Exposed?AirState.Exposed:AirState.Modified);
    }
    internal Vector3 Smooth(Vector3 p,Vector3 raw)
    {
        var q=p-new Vector3(.5f);
        Vector3 lower=new(MathF.Floor(q.X),MathF.Floor(q.Y),MathF.Floor(q.Z));
        var t=q-lower;
        Vector3 sum=default;
        for(int a=0;a<8;a++)
        {
            float weight=((a&1)==0?1-t.X:t.X)*((a&2)==0?1-t.Y:t.Y)*((a&4)==0?1-t.Z:t.Z);
            if(weight==0) continue;
            var v=Sample(lower+new Vector3((a&1)+.5f,((a>>1)&1)+.5f,(a>>2)+.5f));
            if(v.State<=AirState.Solid) return raw;
            sum+=v.Velocity*weight;
        }
        return Heading.Bound(sum,Speed);
    }
}

// An acquired pair holds no mutable cache slot. Changes are synchronous.
internal sealed class DirectionCache(bool dense=false,bool detail=false)
{
    readonly HeadingField?[] slots=new HeadingField?[8];
    internal HeadingField? this[int i]=>slots[i];
    WebCase? source;
    int distance;
    int previousId;
    double previousAngle;
    Heading weights;
    internal int Hits,Misses,Invalidations,Valid;
    internal long Queries,Payload;
    internal readonly List<double> Solves=[],Waits=[];
    internal double Initial;
    internal DirectionView Bind(WebCase s,int d,int id,double angle,float speed,bool eager=true)
    {
        if(!(speed>=0 && speed<=40)) throw new ArgumentOutOfRangeException(nameof(speed));
        if(previousId==0 || id!=previousId || angle!=previousAngle)
        {
            weights=Heading.Select(id,angle);
            previousId=id;previousAngle=angle;
        }
        if(source==null || source.Box!=s.Box || source.Restricted!=s.Restricted ||
            distance!=d || !source.Geometry.SharesPublicationWith(s.Geometry))
        {
            if(source!=null) Invalidations++;
            source=s;distance=d;Valid=0;Payload=0;Array.Clear(slots);
        }
        int needed=(1<<weights.A)|(1<<weights.B);
        int required=eager?(id<3?0x55:255):needed;
        int missing=required&~Valid;
        Hits+=BitOperations.PopCount((uint)(needed&Valid));
        if(missing!=0)
        {
            long start=Stopwatch.GetTimestamp();
            while(missing!=0)
            {
                int i=BitOperations.TrailingZeroCount(missing);
                long t=detail?Stopwatch.GetTimestamp():0;
                var result=Heading.Prepare(s,d,45*i,dense);
                if(detail) Solves.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                if(Stopwatch.GetElapsedTime(start).TotalSeconds>60 || (Payload+=result.Payload)>(256L<<20))
                    throw new Limit("directional preparation");
                Queries+=result.Queries;Misses++;
                slots[i]=result;Valid|=1<<i;missing&=missing-1;
            }
            if(detail)
            {
                double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if(Waits.Count==0) Initial=ms;
                Waits.Add(ms);
            }
        }
        return new(slots[weights.A]!,slots[weights.B]!,weights,speed);
    }
    internal static (double Angle,float Speed) Weather(int kind,double time)=>
        (kind<2?0:24*time,kind is 0 or 2?5:WeatherRun.Strength(2,time));
}
