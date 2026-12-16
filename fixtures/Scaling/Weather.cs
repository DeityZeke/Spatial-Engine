using System.Numerics;
using System.Diagnostics;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

// Copy finalized slabs into bounded staging chunks. Only the trimmed S1 arrays escape.
internal sealed class DirectBlocks(WindBox b)
{
    const int Chunk=4096;
    readonly int[] index=new int[((b.Width+3)/4)*((b.Height+3)/4)*((b.Length+3)/4)];
    readonly List<AirSample[]> pages=[];
    int count, used, mixed;
    internal long Temporary=>pages.Count*(long)Chunk*16+4L*b.Area*16;
    internal void Plane(int k,AirSample[] slab)
    {
        if(k%4!=3 && k+1!=b.Length) return;
        Span<AirSample> tile=stackalloc AirSample[64];
        for(int y=0;y<b.Height;y+=4)
        for(int x=0;x<b.Width;x+=4)
        {
            tile.Clear();
            bool same=true;
            for(int z=0;z<=k%4;z++)
            for(int j=0;j<4 && j+y<b.Height;j++)
            for(int i=0;i<4 && i+x<b.Width;i++)
            {
                var v=slab[(z*b.Height+y+j)*b.Width+x+i];
                tile[16*z+4*j+i]=v;
                same &= WebField.Equal(tile[0],v);
            }
            index[count++]=same?used:~used;
            if(!same) mixed++;
            int size=same?1:64, at=0;
            while(size>0)
            {
                if(used%Chunk==0) pages.Add(new AirSample[Chunk]);
                int n=Math.Min(size,Chunk-used%Chunk);
                tile.Slice(at,n).CopyTo(pages[^1].AsSpan(used%Chunk));
                at+=n; used+=n; size-=n;
            }
        }
    }
    internal BlockField Finish(WebCase scene,bool resolved)
    {
        if(!resolved) return new(scene,[],[],0);
        if(count!=index.Length || 16L*used+4L*count>256L<<20) throw new Limit("direct block count");
        var trimmed=new AirSample[used];
        for(int i=0;i<pages.Count;i++)
            pages[i].AsSpan(0,Math.Min(Chunk,used-i*Chunk)).CopyTo(trimmed.AsSpan(i*Chunk));
        return new(scene,index,trimmed,mixed);
    }
}

// G1A adds 5 (structural direct) and 6 (structural dense). Mode 4 supplies A1.
internal sealed class WeatherResponse
{
    internal readonly WebCase Input;
    internal readonly int Mode, Distance;
    internal readonly float Speed;
    internal readonly WebField? Field;
    internal readonly DownstreamView? Dense;
    internal long Payload=>Field?.Payload??Dense!.PayloadBytes;
    internal bool Resolved=>Field is WindWeb g?g.Spans>0:Field is BlockField f?f.Blocks>0:Dense!.Resolved;

    // Optional raw writer is returned to diagnostics only. No solver state on a reader.
    internal WeatherResponse(WebCase scene,int d,int mode,float speed,out SweepWork work,out long temporary,
        out WebBuild? writer,bool trace=false)
    {
        var b=scene.Box;
        if(mode is <0 or >6 || d is not (3 or 16) || !(speed>=0 && speed<=40) ||
           b.Width is <1 or >64 || b.Height is <1 or >64 || b.Length is <1 or >2048 ||
           b.Area*(long)b.Length>(mode is 4 or 5?8388608:4194304) || World.Budget<(1536L<<20) ||
           Math.Abs(b.Axis) is not (1 or 3) || (b.Inlet&7)!=0 ||
           scene.Geometry.Lattice.GetCellSize(scene.Geometry.Lattice.MaxDepth)!=new DomainPoint(1,1,1))
            throw new Limit("weather input");
        Mode=mode; Distance=d; Speed=mode==0?speed:1;
        var flow=FlowSource.Uniform(scene.Geometry.Lattice,b.World(new(0,0,Speed)));
        Input=scene with {Flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(flow,0,4,4))).Acquire()};
        temporary=0;
        if(mode is 4 or 5)
        {
            writer=null;
            var direct=new DirectBlocks(b);
            var p=new ScalingProbe(4,true,false,false,Stopwatch.GetTimestamp()){FinalPlane=direct.Plane,Structural=mode==5};
            work=new(){Prescribed=Speed*b.Area};
            new WindSweep(b,scene.Geometry,Speed,scene.Options(d),work,p).Build();
            if(work.Failure is {} failure && failure!="unavailable") throw new Limit(failure);
            Field=direct.Finish(Input,work.Failure==null);
            temporary=direct.Temporary;
        }
        else
        {
            writer=Input.Solve(d,trace||mode==3,structural:mode==6);
            work=writer.Work;
            if(mode==2) Field=new BlockField(writer);
            else if(mode==3) Field=new WindWeb(writer);
            else Dense=writer.Dense;
        }
    }
    internal bool Matches(WebCase s,int d,float speed)=>Distance==d && Input.Box==s.Box &&
        Input.Restricted==s.Restricted && Input.Geometry.SharesPublicationWith(s.Geometry) && (Mode!=0 || Speed==speed);
    internal WeatherView Acquire(float speed)
    {
        if(!(speed>=0 && speed<=40) || Mode==0 && speed!=Speed) throw new ArgumentOutOfRangeException(nameof(speed));
        return new(this,speed);
    }
}

internal readonly record struct WeatherView(WeatherResponse Response,float Strength)
{
    internal AirSample Scale(AirSample a)
    {
        if(Response.Mode==0 || Strength==1 || a.State<=AirState.Solid) return a;
        if(Strength==0) return new(default,AirState.Still);
        var v=a.Velocity*Strength;
        double max=4d*Strength;
        while((double)v.X*v.X+(double)v.Y*v.Y+(double)v.Z*v.Z>max*max)
        {
            int i=Math.Abs(v.X)>=Math.Abs(v.Y)?0:1;
            if(Math.Abs(v.Z)>Math.Abs(v[i])) i=2;
            v[i]=MathF.CopySign(MathF.BitDecrement(Math.Abs(v[i])),v[i]);
        }
        return new(v,a.State);
    }
    internal AirSample Sample(Vector3 p)=>Scale(Response.Field is {} f?f.Sample(p):Response.Dense!.Sample(p));
    internal void Batch(ReadOnlySpan<Vector3> points,Span<AirSample> output)
    {
        if(output.Length<points.Length) throw new ArgumentException(nameof(output));
        for(int i=0;i<points.Length;i++) output[i]=Sample(points[i]);
    }
    internal Vector3 Smooth(Vector3 p,Vector3 raw,out bool fallback)
    {
        fallback=false;
        var q=p-new Vector3(.5f);
        Vector3 lower=new(MathF.Floor(q.X),MathF.Floor(q.Y),MathF.Floor(q.Z));
        var t=q-lower;
        Vector3 sum=default;
        for(int a=0;a<8;a++)
        {
            float weight=((a&1)==0?1-t.X:t.X)*((a&2)==0?1-t.Y:t.Y)*((a&4)==0?1-t.Z:t.Z);
            if(weight==0) continue;
            var v=Sample(lower+new Vector3((a&1)+.5f,((a>>1)&1)+.5f,(a>>2)+.5f));
            if(v.State<=AirState.Solid){fallback=true;return raw;}
            sum+=v.Velocity*weight;
        }
        return sum;
    }
}

// Single-threaded publication. Acquired value copies keep the exact response alive.
internal sealed class WeatherCache(int mode)
{
    internal WeatherView Current {get;private set;}
    internal WeatherView Bind(WebCase s,int d,float speed,out SweepWork? work)
    {
        work=null;
        var r=Current.Response;
        if(r==null || !r.Matches(s,d,speed))
        {
            Current=default;
            r=new(s,d,mode,speed,out work,out _,out _);
        }
        return Current=r.Acquire(speed);
    }
}
