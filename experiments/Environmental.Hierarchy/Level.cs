using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

enum Shape { Free, Full, Half, Closed, Slit, Twin, Baffle, Thin }

// A local cell-centred pressure graph. Only x-normal sheets on room
// boundaries are supported. Y and Z neighbors use zero pads at the walls.
sealed class Level
{
    public readonly int S,Rooms,N,X,Y,Z,D,F,Cells;
    public readonly double[] P,B,Area;
    readonly double[] target;
    readonly record struct Node(int I,int Parent,double West,double East,double Degree,double Inverse);
    readonly Node[] nodes;
    public readonly Level? Coarse;
    public long Sweeps,Residuals,Restrictions,Prolongations,Shifts,BuildTicks,Builds,ShiftCells;
    public long Visits=>Cells*(Sweeps+Residuals+Restrictions+Prolongations)+ShiftCells;
    public long Work=>Visits+(Coarse?.Work??0);
    public long Bytes=>8L*(P.Length+B.Length+Area.Length+target.Length)+40L*Cells;
    public long Total=>Bytes+(Coarse?.Total??0);
    public double Initial,Final;
    public int Cycles;
    public Action<int,double,long,long>? Observe {get;set;}

    public Level(int scale,int rooms=2,bool hierarchy=true)
    {
        S=scale; Rooms=rooms; N=3*S; X=N*rooms; Y=5*S/2; Z=2*S;
        D=X+2; F=D*(Y+2); Cells=X*Y*Z;
        P=new double[F*(Z+2)]; B=new double[P.Length];
        Area=new double[(rooms-1)*Y*Z]; target=new double[rooms];
        nodes=new Node[Cells];
        if(Cells>128*1024*1024/64) throw new InvalidDataException("Level budget");
        if(hierarchy && scale>2) Coarse=new(scale/2,rooms);
    }

    public int At(int x,int y,int z)=>1+x+(y+1)*D+(z+1)*F;
    public int Port(int edge,int y,int z)=>(edge*Z+z)*Y+y;
    public double Aperture(int edge,int y,int z)=>Area[Port(edge,y,z)];
    public double Open(int edge)
    {
        double sum=0;
        foreach(double w in Area.AsSpan(edge*Y*Z,Y*Z)) sum+=w;
        return sum;
    }

    public void Configure(Shape shape,bool binary=false)
    {
        long t=GetTimestamp();
        for(int edge=0;edge<Rooms-1;edge++)
        for(int z=0;z<Z;z++)
        for(int y=0;y<Y;y++)
        {
            bool open=shape switch {
                Shape.Free=>true,
                Shape.Full=>y<2*S && z>=S/2 && z<3*S/2,
                Shape.Half=>y<2*S && z>=S/2 && z<S,
                Shape.Slit=>y<2*S && z==S/2,
                Shape.Twin=>y<2*S && (z==S/2 || z==3*S/2),
                Shape.Baffle=>y>=S || z<S/2 || z>=3*S/2,
                Shape.Thin=>edge>0,
                _=>false
            };
            Area[Port(edge,y,z)]=open?1:0;
        }
        Compile(t,binary);
    }

    void Compile(long start,bool binary)
    {
        int red=0,black=Cells/2;
        for(int z=0;z<Z;z++)
        for(int y=0;y<Y;y++)
        for(int x=0;x<X;x++)
        {
            double west=x==0?0:x%N==0?Aperture(x/N-1,y,z):1;
            double east=x==X-1?0:(x+1)%N==0?Aperture(x/N,y,z):1;
            double degree=west+east+4-(y==0||y==Y-1?1:0)-(z==0||z==Z-1?1:0);
            int j=(x+y+z)%2==0?red++:black++;
            nodes[j]=new(At(x,y,z),Coarse?.At(x/2,y/2,z/2)??0,west,east,degree,1/degree);
        }
        Builds++; BuildTicks+=GetTimestamp()-start;
        if(Coarse is not {} c) return;
        start=GetTimestamp();
        for(int edge=0;edge<Rooms-1;edge++)
        for(int z=0;z<c.Z;z++)
        for(int y=0;y<c.Y;y++)
        {
            int i=Port(edge,2*y,2*z);
            double area=.25*(Area[i]+Area[i+1]+Area[i+Y]+Area[i+Y+1]);
            c.Area[c.Port(edge,y,z)]=binary?(area>.5?1:0):area;
        }
        c.Compile(start,binary);
    }

    // Sum b in the rooms to the west of a cut. In a sealed chain this
    // gives the required pressure jump sum. Reject a nonzero component RHS.
    public void Prepare()
    {
        double sum=0;
        for(int edge=0;edge<Rooms;edge++)
        {
            for(int z=0;z<Z;z++)
            for(int y=0;y<Y;y++)
            {
                int start=At(edge*N,y,z);
                for(int i=start;i<start+N;i++) sum+=B[i];
            }
            if(edge==Rooms-1 || Open(edge)==0)
            {
                if(!(Abs(sum)<1e-9)) throw new InvalidDataException("Incompatible component");
                sum=0;
            }
            target[edge]=sum;
        }
    }

    void Balance()
    {
        double offset=0;
        for(int edge=0;edge<Rooms-1;edge++)
        {
            double flux=0,area=0;
            for(int z=0;z<Z;z++)
            for(int y=0;y<Y;y++)
            {
                double w=Aperture(edge,y,z);
                if(w==0) continue;
                int i=At(N*(edge+1),y,z);
                // West already carries the cumulative offset.
                flux+=w*(P[i-1]-P[i]);
                area+=w;
            }
            if(area==0) continue;
            offset=(flux-target[edge])/area;
            for(int z=0;z<Z;z++)
            for(int y=0;y<Y;y++)
            {
                int pos=At(N*(edge+1),y,z);
                for(int i=pos;i<pos+N;i++) P[i]+=offset;
            }
            Shifts++; ShiftCells+=N*Y*Z;
        }
    }

    void Smooth(int passes,double omega)
    {
        double[] p=P;
        for(int k=0;k<passes;k++)
        {
            foreach(ref readonly var v in nodes.AsSpan())
            {
                int i=v.I;
                double sum=v.West*p[i-1]+v.East*p[i+1]+p[i-D]+p[i+D]+p[i-F]+p[i+F];
                p[i]+=omega*((sum+B[i])*v.Inverse-p[i]);
            }
            Balance();
        }
        Sweeps+=passes;
    }

    double Error(in Node v)
    {
        int i=v.I;
        return B[i]+v.West*P[i-1]+v.East*P[i+1]+P[i-D]+P[i+D]+P[i-F]+P[i+F]-v.Degree*P[i];
    }

    public double Residual(bool count=true)
    {
        double peak=0;
        foreach(ref readonly var v in nodes.AsSpan()) peak=Max(peak,Abs(Error(v)));
        if(count) Residuals++;
        return peak*S;
    }

    public double Signed(int x,int y,int z)
    {
        int i=At(x,y,z);
        double sum=B[i];
        if(x>0) sum+=(x%N==0?Aperture(x/N-1,y,z):1)*(P[i-1]-P[i]);
        if(x<X-1) sum+=((x+1)%N==0?Aperture(x/N,y,z):1)*(P[i+1]-P[i]);
        if(y>0) sum+=P[i-D]-P[i];
        if(y<Y-1) sum+=P[i+D]-P[i];
        if(z>0) sum+=P[i-F]-P[i];
        if(z<Z-1) sum+=P[i+F]-P[i];
        return sum*S;
    }

    void Cycle(int passes)
    {
        if(Coarse is not {} c) { Smooth(12,1.45); return; }
        Smooth(passes,1.30);
        Array.Clear(c.B); Array.Clear(c.P);
        foreach(ref readonly var v in nodes.AsSpan()) c.B[v.Parent]+=.5*Error(v);
        Restrictions++;
        c.Prepare();
        c.Cycle(passes);
        // Cell centres are 1/4 of a coarse interval from the parent centre.
        // Clamp each room independently, including at an aperture. Only the
        // face operator couples rooms. Fine smoothing repairs interface error.
        var q=c.P;
        for(int z=0;z<Z;z++)
        for(int y=0;y<Y;y++)
        {
            int dz=z==0||z==Z-1?0:(z%2==0?-c.F:c.F);
            int dy=y==0||y==Y-1?0:(y%2==0?-c.D:c.D);
            int pos=At(0,y,z),j=c.At(0,y/2,z/2);
            for(int x=0;x<X;x++)
            {
                int dx=x%N==0||x%N==N-1?0:(x%2==0?-1:1);
                int i=j+x/2;
                double lo=9*q[i]+3*(q[i+dy]+q[i+dz])+q[i+dy+dz];
                i+=dx;
                double hi=9*q[i]+3*(q[i+dy]+q[i+dz])+q[i+dy+dz];
                P[pos+x]+=(3*lo+hi)/64;
            }
        }
        Prolongations++;
        Smooth(passes,1.30);
    }

    public int Solve(int passes,bool conventional=false)
    {
        Prepare();
        long t=GetTimestamp(),begin=Work;
        Cycles=0;
        if(Observe!=null)
        {
            Initial=Residual(false);
            Observe(0,Initial,0,0);
        }
        do
        {
            if(++Cycles>(conventional?1200:100)) throw new InvalidDataException($"Cap {S} {passes} {Final}");
            if(conventional) Smooth(1,S switch {2=>1.45,4=>1.72,8=>1.86,_=>1.93});
            else Cycle(passes);
            Final=Residual();
            Observe?.Invoke(Cycles,Final,GetTimestamp()-t,Work-begin);
        } while(Final>2e-7);
        if(!double.IsFinite(Final)) throw new InvalidDataException("Nonfinite pressure");
        return Cycles;
    }
}
