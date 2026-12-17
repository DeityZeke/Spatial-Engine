using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

// A prescribed face stays on the RHS with conductance zero. B=-1 is exterior.
internal readonly record struct PortLink(int A,int B,double G,double Q);
internal readonly record struct PortSolve(int Components,int Iterations,double Before,double After);

internal static class PortProjection
{
    internal static PortSolve Balance(int count,PortLink[] edges,int cap=1400,double[]? imposed=null)
    {
        if(count is <1 or >131072) throw new ArgumentOutOfRangeException(nameof(count));
        int[] parent=new int[count];
        for(int i=0;i<count;i++) parent[i]=i;
        int Root(int a)
        {
            while(parent[a]!=a) a=parent[a]=parent[parent[a]];
            return a;
        }
        foreach(var f in edges)
        {
            if(!double.IsFinite(f.Q) || !double.IsFinite(f.G) || f.G<0) throw new ArithmeticException();
            if(f.G>0 && f.B>=0) parent[Root(f.A)]=Root(f.B);
        }
        var open=new bool[count];
        var size=new int[count];
        var sum=new double[count];
        int components=0;
        for(int i=0;i<count;i++)
        {
            int root=Root(i);
            parent[i]=root; // Path halving alone can leave intermediate parents in the ledger.
            if(size[root]++==0) components++;
            if(imposed!=null) sum[root]+=imposed[i];
        }
        foreach(var f in edges)
        {
            if(f.B<0 && f.G>0) open[parent[f.A]]=true;
            if(f.G!=0) continue;
            sum[parent[f.A]]+=f.Q;
            if(f.B>=0) sum[parent[f.B]]-=f.Q;
        }
        for(int i=0;i<count;i++)
            if(!open[i] && Math.Abs(sum[i])>1e-10)
                throw new InvalidOperationException("Incompatible component");
        double[] r=new double[count],p=new double[count],y=new double[count];
        double Residual()
        {
            if(imposed==null) Array.Clear(r); else imposed.CopyTo(r,0);
            foreach(var f in edges)
            {
                r[f.A]+=f.Q;
                if(f.B>=0) r[f.B]-=f.Q;
            }
            double max=0;
            foreach(double v in r) max=Math.Max(max,Math.Abs(v));
            return max;
        }
        double before=Residual(),peak=before,rr=0;
        var d=(double[])r.Clone();
        foreach(double v in r) rr+=v*v;
        int iterations=0;
        while(peak>1e-11 && iterations<cap)
        {
            Array.Clear(y);
            foreach(var f in edges)
            {
                double t=f.G*(d[f.A]-(f.B<0?0:d[f.B]));
                y[f.A]+=t;
                if(f.B>=0) y[f.B]-=t;
            }
            double dot=0;
            for(int i=0;i<count;i++) dot+=d[i]*y[i];
            if(!(dot>0)) throw new ArithmeticException("Singular direction");
            double alpha=rr/dot,next=0;
            peak=0;
            for(int i=0;i<count;i++)
            {
                p[i]+=alpha*d[i];
                r[i]-=alpha*y[i];
                peak=Math.Max(peak,Math.Abs(r[i]));
                next+=r[i]*r[i];
            }
            for(int i=0;i<count;i++) d[i]=r[i]+next/rr*d[i];
            rr=next;
            iterations++;
        }
        if(!(peak<=1e-11)) throw new InvalidOperationException("Iteration cap");
        // Choose the gauge only after solving. Never change an imposed rate.
        Array.Clear(sum);
        for(int i=0;i<count;i++) sum[parent[i]]+=p[i];
        for(int i=0;i<count;i++)
            if(!open[parent[i]]) p[i]-=sum[parent[i]]/size[parent[i]];
        for(int i=0;i<edges.Length;i++)
        {
            var f=edges[i];
            if(f.G>0) edges[i]=f with{Q=f.Q-f.G*(p[f.A]-(f.B<0?0:p[f.B]))};
        }
        double after=Residual();
        if(!(after<=1e-9)) throw new InvalidOperationException("Unverified balance");
        return new(components,iterations,before,after);
    }
}
