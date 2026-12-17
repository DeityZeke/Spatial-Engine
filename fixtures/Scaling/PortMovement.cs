using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

// The balanced observations have no temperature, heat slot or consumer cadence.
internal sealed partial class PortAir
{
    internal readonly int Method;
    internal readonly record struct Connection(int A,int B,int Cell,int Axis,int Width,double Q);
    Connection[] support=[];
    int[] head=[],next=[];
    internal ReadOnlySpan<Connection> Connections=>support;
    internal long MovementBytes=>32L*support.Length+4L*(head.Length+next.Length);

    void KeepConnections(List<Tile> tiles,PortLink[] edges)
    {
        if(Method is not (1 or 2) || edges.Length>600000) throw new ArgumentException();
        support=new Connection[edges.Length];
        if(Method==2)
        {
            head=new int[Leaves.Count];Array.Fill(head,-1);
            next=new int[edges.Length*2];
        }
        for(int i=0;i<edges.Length;i++)
        {
            var f=edges[i];var s=tiles[i];
            support[i]=new(f.A,f.B,s.Cell,s.Axis,s.Width,f.Q);
            if(f.B<0)
            {
                if(f.Q<0) PortIn-=f.Q;
                else PortOut+=f.Q;
            }
            if(Method!=2) continue;
            if(Leaves[f.A].Width==4) {next[2*i]=head[f.A];head[f.A]=2*i;}
            if(f.B>=0 && Leaves[f.B].Width==4) {next[2*i+1]=head[f.B];head[f.B]=2*i+1;}
        }
        Peak=Solve.After;
    }

    // D1 fallback owns its own lift scratch and never changes the published solution.
    PortAir(PortAir source)
    {
        Geometry=source.Geometry;Domain=source.Domain;Wind=source.Wind;Axis=source.Axis;
        Owner=source.Owner;Leaves=source.Leaves;Solve=source.Solve;
        w=source.w;h=source.h;plane=source.plane;stride=source.stride;
        Imbalance=new double[Domain.Count];
        var tiles=new List<Tile>(source.support.Length);
        var edges=new PortLink[source.support.Length];
        int i=0;
        foreach(var s in source.support)
        {
            tiles.Add(new(s.Cell,s.Axis,s.Width));
            edges[i++]=new(s.A,s.B,0,s.Q);
        }
        Lift(tiles,edges);
    }

    // Geometry observer and optional evidence sink are separate from the numerical consumer.
    internal void Supply(Func<int,bool> fine,Action<AirFace> emit,MovementWork stats,
        Action<AirFace,int,int,string>? inspect=null)
    {
        long start=Stopwatch.GetTimestamp();
        stats.Bindings++;
        void Send(AirFace f,int id,int width,string kind)
        {
            if(f.Q==0) return;
            stats.Emitted++;
            if(Math.Abs(stats.Emitted)>600000L*stats.Bindings) throw new InvalidOperationException("Transfer cap");
            emit(f);
            inspect?.Invoke(f,id,width,kind);
        }
        bool fallback=Method==1 && Leaves.Any(b=>b.Width==4 && fine(b.Cell));
        if(Method==0 || fallback)
        {
            var expanded=this;
            if(fallback)
            {
                long t=Stopwatch.GetTimestamp();
                expanded=new PortAir(this);
                stats.Fallbacks++;stats.FallbackTicks+=Stopwatch.GetTimestamp()-t;
                stats.FallbackFaces+=expanded.Rates.Count;
                stats.Corrections+=expanded.PatchSolves;
            }
            foreach(var f in expanded.Rates) Send(f,-1,1,fallback?"fallback":"expanded");
            stats.Ticks+=Stopwatch.GetTimestamp()-start;
            return;
        }
        for(int id=0;id<support.Length;id++)
        {
            var s=support[id];
            if(s.Q==0) continue;
            int k=Math.Max(s.Axis,0);
            int j=s.B<0?-1:s.Cell+stride[k];
            if(s.Width==1 || !fine(s.Cell) && (j<0 || !fine(j)))
            {
                if(s.Width>1) stats.Direct++;else stats.NativeFine++;
                Send(new(s.Cell,j,s.Axis<0?-1:k+1,s.Q),id,s.Width,s.Width==1?"native":"direct");
                continue;
            }
            stats.Divided++;
            for(int u=0;u<4;u++)
            for(int v=0;v<4;v++)
            {
                int offset=Across(k,u,v);
                Send(new(s.Cell+offset,j<0?-1:j+offset,s.Axis<0?-1:k+1,s.Q/16),id,1,"subface");
            }
        }
        Brick? scratch=null;
        if(Method==2)
        for(int owner=0;owner<Leaves.Count;owner++)
        {
            var site=Leaves[owner];
            if(site.Width!=4 || !fine(site.Cell)) continue;
            scratch??=new();
            stats.Bricks++;
            Fill(scratch,owner,stats);
            foreach(var link in LocalLinks)
            {
                double value=scratch.Q[3*link.A+link.Axis];
                if(value==0) continue;
                stats.Internal++;
                Send(new(site.Cell+Offset(link.A),site.Cell+Offset(link.B),link.Axis+1,value),-1,1,"interior");
            }
        }
        stats.Ticks+=Stopwatch.GetTimestamp()-start;
    }

    sealed class Brick
    {
        internal readonly double[] Q=new double[192],Low=new double[48],Rhs=new double[64];
        internal readonly PortLink[] Edges=new PortLink[144];
    }

    void Fill(Brick scratch,int owner,MovementWork stats)
    {
        // One brick at a time. Populate just the frozen boundary planes from
        // incident tiles. Coordinates are local 4x4x4 meter indices.
        long t=Stopwatch.GetTimestamp();
        var q=scratch.Q;var low=scratch.Low;var rhs=scratch.Rhs;
        Array.Clear(q);Array.Clear(low);
        for(int slot=head[owner];slot>=0;slot=next[slot])
        {
            var s=support[slot/2];
            int k=Math.Max(0,s.Axis);
            int u=(s.Cell/stride[(k+1)%3])&3,v=(s.Cell/stride[(k+2)%3])&3;
            double value=s.Q/(s.Width*s.Width);
            for(int y=v;y<v+s.Width;y++)
            for(int x=u;x<u+s.Width;x++)
            {
                if(s.Axis<0 || (slot&1)!=0) low[16*k+4*y+x]=s.Axis<0?-value:value;
                else q[3*Plane(k,x,y,3)+k]=value;
            }
        }
        for(int k=0;k<3;k++)
        for(int v=0;v<4;v++)
        for(int u=0;u<4;u++)
        {
            double a=low[16*k+4*v+u],b=q[3*Plane(k,u,v,3)+k];
            for(int j=0;j<3;j++) q[3*Plane(k,u,v,j)+k]=a+(b-a)*((j+1)*.25);
        }
        double Before(int j,int k)
        {
            int d=1<<(2*k);
            if(((j/d)&3)!=0) return q[3*(j-d)+k];
            return low[16*k+((j>>(2*((k+1)%3)))&3)+4*((j>>(2*((k+2)%3)))&3)];
        }
        double Net(int j)=>q[3*j]+q[3*j+1]+q[3*j+2]-Before(j,0)-Before(j,1)-Before(j,2);
        double peak=0;
        for(int j=0;j<64;j++) peak=Math.Max(peak,Math.Abs(rhs[j]=Net(j)));
        if(peak>1e-11)
        {
            long correction=Stopwatch.GetTimestamp();
            for(int i=0;i<144;i++) scratch.Edges[i]=new(LocalLinks[i].A,LocalLinks[i].B,1,0);
            PortProjection.Balance(64,scratch.Edges,128,rhs);
            for(int i=0;i<144;i++) q[3*LocalLinks[i].A+LocalLinks[i].Axis]+=scratch.Edges[i].Q;
            stats.Corrections++;stats.CorrectionTicks+=Stopwatch.GetTimestamp()-correction;
            peak=0;
            for(int j=0;j<64;j++) peak=Math.Max(peak,Math.Abs(Net(j)));
        }
        if(!(peak<=1e-9)) throw new InvalidOperationException("Unbalanced reconstructed brick");
        stats.Peak=Math.Max(stats.Peak,peak);
        stats.BrickTicks+=Stopwatch.GetTimestamp()-t;
    }
    static int Plane(int k,int u,int v,int j)=>k==0?j+4*u+16*v:k==1?v+4*j+16*u:u+4*v+16*j;
}

internal sealed class MovementWork
{
    public long Bindings,Emitted,Direct,NativeFine,Divided,Bricks,Internal,Corrections,Fallbacks,FallbackFaces,
        FallbackTicks,BrickTicks,CorrectionTicks,Ticks;
    public double Peak;
}
