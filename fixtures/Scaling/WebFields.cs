using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal sealed record WebCase(string Name,WindBox Box,OccupancyView Geometry,ActiveFlowObservation Flow,bool Restricted=false)
{
    internal static WebCase From(World s)=>new(s.C.Name,s.Box,s.Geometry,s.Flow,s.C.Restricted);
    internal static WebCase Scene(string name,WindScene scene,bool restricted=false)=>new(name,scene.Box,scene.Geometry,scene.Flow,restricted);
    internal static WebCase Original(int axis=1,bool door=false)
    {
        WindBox b=new(-32,-8,64,32,64,axis){Inlet=-32};
        WindScene s=new(b,5,4);
        for(int z=-32;z<32;z++) for(int x=-32;x<32;x++) for(int y=-8;y<24;y++)
        {
            GridPoint cell=new(x,y,z);
            if(SandboxSeed.Seed(cell) && !(door && x==-14 && y is >=1 and <=3 && z is -2 or -1))
                s.World.StageCell(cell,true);
        }
        s.Publish();
        return Scene("original"+axis,s);
    }
    internal SweepOptions Options(int d)=>new SweepOptions(Upstream:2,BlendOnly:true,Spread:d,Exterior:!Restricted)
        {Local=true,Filter=ScalarFilter.FXA,Windows=WindowMode.C};
    internal WebBuild Solve(int d,bool capture=true,bool streamed=false,bool structural=false)
    {
        var b=Box;
        if(b.Width is <1 or >64 || b.Height is <1 or >64 || b.Length is <1 or >2048 ||
            b.Area*(long)b.Length>(streamed?8388608:4194304) || d is not (3 or 16)) throw new Limit("extent");
        if(World.Budget<(1536L<<20)) throw new Limit("construction reserve");
        long start=Stopwatch.GetTimestamp();
        WindCapture? log=capture?new(!streamed):null;
        var speed=b.Local(Flow.Sample(default)).Z;
        var work=new SweepWork{Prescribed=speed*b.Area};
        var probe=new ScalingProbe(streamed?16:b.Length,streamed,false,streamed,start){Structural=structural};
        var data=new WindSweep(b,Geometry,speed,Options(d),work,probe,log).Build();
        if(work.Failure is {} failure && failure!="unavailable") throw new Limit(failure);
        return new(this,new(Geometry,Flow,b,data),data,log,work,probe);
    }
}

internal sealed record WebBuild(WebCase Scene,DownstreamView Dense,AirSample[] Data,WindCapture? Log,SweepWork Work,ScalingProbe Probe);

internal abstract class WebField
{
    internal readonly WindBox Box;
    // Keep the exact inputs alive, as DownstreamView does. No writer, dense
    // source array or trace is held by a condensed reader.
    internal readonly OccupancyView Geometry;
    internal readonly ActiveFlowObservation Flow;
    protected WebField(WebCase s) { Box=s.Box; Geometry=s.Geometry; Flow=s.Flow; }
    internal abstract long Payload { get; }
    internal abstract AirSample At(int x,int y,int k);
    internal static bool Equal(AirSample a,AirSample b)
    {
        static bool Same(float a,float b)=>BitConverter.SingleToUInt32Bits(a)==BitConverter.SingleToUInt32Bits(b);
        return a.State==b.State && Same(a.Velocity.X,b.Velocity.X) && Same(a.Velocity.Y,b.Velocity.Y) && Same(a.Velocity.Z,b.Velocity.Z);
    }
    internal bool Locate(Vector3 p,out int x,out int y,out int k)
    {
        var q=Box.Local(p);
        x=y=k=0;
        if(!(q.X>=Box.X && q.X<Box.X+Box.Width && q.Y>=Box.Y && q.Y<Box.Y+Box.Height &&
            q.Z>=Box.Inlet && q.Z<Box.Inlet+Box.Length)) return false;
        // Specialization of finest lattice addressing to unit cells in signed travel coordinates.
        x=(int)MathF.Floor(q.X)-Box.X; y=(int)MathF.Floor(q.Y)-Box.Y; k=(int)MathF.Floor(q.Z)-Box.Inlet;
        return true;
    }
    internal AirSample Sample(Vector3 p)=>Locate(p,out int x,out int y,out int k)?At(x,y,k):default;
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

internal sealed class BlockField : WebField
{
    private readonly int[] blocks;
    private readonly AirSample[] data;
    private readonly int nx,ny;
    internal readonly int Mixed;
    internal int Blocks=>blocks.Length;
    internal override long Payload=>blocks.LongLength*4+data.LongLength*16;
    internal BlockField(WebCase scene,int[] descriptors,AirSample[] samples,int mixed):base(scene)
    {
        nx=(Box.Width+3)/4; ny=(Box.Height+3)/4;
        blocks=descriptors; data=samples; Mixed=mixed;
    }
    internal BlockField(WebBuild source):base(source.Scene)
    {
        if(!source.Dense.Resolved){ blocks=[];data=[];return; }
        var b=Box;
        nx=(b.Width+3)/4; ny=(b.Height+3)/4;
        blocks=new int[nx*ny*((b.Length+3)/4)];
        List<AirSample> values=[];
        Span<AirSample> tile=stackalloc AirSample[64];
        int id=0;
        for(int k=0;k<b.Length;k+=4) for(int y=0;y<b.Height;y+=4) for(int x=0;x<b.Width;x+=4)
        {
            bool same=true;
            tile.Clear();
            for(int z=0;z<4 && k+z<b.Length;z++) for(int j=0;j<4 && y+j<b.Height;j++)
            for(int i=0;i<4 && x+i<b.Width;i++)
            {
                var a=source.Data[((k+z)*b.Height+y+j)*b.Width+x+i];
                tile[z*16+j*4+i]=a;
                same&=Equal(tile[0],a);
            }
            blocks[id++]=same?values.Count:~values.Count;
            if(same) values.Add(tile[0]);
            else { Mixed++; values.AddRange(tile); }
        }
        data=values.ToArray();
    }
    internal override AirSample At(int x,int y,int k)
    {
        if(blocks.Length==0) return default;
        int i=blocks[((k>>2)*ny+(y>>2))*nx+(x>>2)];
        return data[i>=0?i:~i+((k&3)*16+(y&3)*4+(x&3))];
    }
}
