using System.Diagnostics;
using System.Numerics;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

// Independent, unit-input finite-volume control. Index storage is world +Z.
// Travel order reflects X and Z independently, leaving the physical box fixed.
internal sealed class Oblique
{
    internal sealed class Ledger
    {
        public int Faces,Cells,Recovered,Turned,Cues,Exchanges;
        public double Area,Blocked,Capacity,Inaccessible,Supply,Damping,Outlet;
        public double Residual=>Area+Supply-Blocked-Capacity-Inaccessible-Damping-Outlet;
    }

    readonly WebCase scene;
    readonly WindBox b;
    readonly int w,h,n,sx,sz,dx,dz;
    readonly double c,s,l,step;
    readonly int distance;
    readonly byte[] exits;
    readonly bool[] solid,covered;
    // q is flux divided by the projected area of one front element.
    readonly double[] q,left,exchange,life,turned;
    readonly Ledger log=new();
    int queries;
    internal Oblique(WebCase source,int recovery,double degrees)
    {
        scene=source;b=scene.Box;
        w=b.Width;h=b.Height;n=b.Length;
        distance=recovery;
        (double x,double z)=Heading.Components(degrees);
        sx=Math.Sign(x);sz=Math.Sign(z);dx=sx;dz=sz*b.Area;
        c=Math.Abs(x);s=Math.Abs(z);l=c+s;step=1/l;
        if(c==0 || s==0 || b.Axis!=3) throw new ArgumentException("oblique box");
        int count=checked(b.Area*n);
        exits=new byte[count];solid=new bool[count];covered=new bool[count];
        q=new double[count];left=new double[count];exchange=new double[count];
        life=new double[count];turned=new double[count];
    }
    int Cell(int u,int y,int v)=>(sx>0?u:w-1-u)+w*y+b.Area*(sz>0?v:n-1-v);

    bool Read()
    {
        for(int u=0;u<w;u++)
        for(int v=0;v<n;v++)
        {
            bool roof=false;
            for(int y=h-1;y>=0;y--)
            {
                int i=Cell(u,y,v);
                queries++;
                var state=scene.Geometry.GetCell(b.Cell(b.X+i%w,b.Y+y,i/b.Area));
                if(state==PointOccupancy.Nonresident) return false;
                covered[i]=roof;
                solid[i]=state==PointOccupancy.Occupied;
                roof|=solid[i];
            }
        }
        for(int u=0;u<w;u++)
        for(int v=0;v<n;v++)
        for(int y=0;y<h;y++)
        {
            int i=Cell(u,y,v);
            if(u==0 || v==0)
            {
                double incoming=(u==0?c:0)+(v==0?s:0);
                log.Faces+=(u==0?1:0)+(v==0?1:0);
                log.Cells++;log.Area+=incoming;
                if(solid[i]) log.Blocked+=incoming;
                else q[i]=incoming/l;
            }
            if(solid[i]) continue;
            if(u==w-1 || !solid[i+dx]) exits[i]|=1;
            if(v==n-1 || !solid[i+dz]) exits[i]|=2;
            if(u>0 && solid[i-dx] || v>0 && solid[i-dz]) left[i]=distance;
        }
        return true;
    }

    void Pair(int i,int j)
    {
        if(exits[j]==0 || left[i]<=0 && left[j]<=0) return;
        double delta=q[i]-q[j];
        if(Math.Abs(delta)<=1e-9) return;
        exchange[i]-=delta/8;exchange[j]+=delta/8;
        life[i]=Math.Max(life[i],left[j]);life[j]=Math.Max(life[j],left[i]);
        log.Exchanges++;
    }
    // Only vertical neighbors remain face-connected within the front when
    // both outgoing faces are blocked. Never route through a vertical solid.
    void Escape(int i,int y)
    {
        bool up=true,down=true;
        for(int k=1;k<=6;k++)
        {
            int a=i+k*w,j=i-k*w;
            up=up && y+k<h && !solid[a];
            down=down && y>=k && !solid[j];
            if(!up && !down) break;
            bool above=up && exits[a]!=0, below=down && exits[j]!=0;
            if(!above && !below) continue;
            double amount=above && below?q[i]/2:q[i];
            if(above) turned[a]+=amount;
            if(below) turned[j]+=amount;
            turned[i]=above==below?0:above?amount:-amount;
            return;
        }
        log.Inaccessible+=q[i]*l;
    }
    void Send(int j,double flux,double remaining,bool outside)
    {
        if(outside){log.Outlet+=flux;return;}
        if(solid[j]) throw new InvalidDataException("closed face");
        q[j]+=flux/l;
        left[j]=Math.Max(left[j],remaining);
    }
    void Advance(int i,int u,int v)
    {
        if(exits[i]==0) return;
        double remaining=Math.Max(left[i],life[i]);
        double mixed=q[i]+exchange[i];
        if(mixed<0) throw new InvalidDataException("negative transport");
        if(remaining>0 && mixed>0 && !covered[i] && !scene.Restricted)
        {
            double restored=remaining<=step?1:mixed+(1-mixed)*(step/remaining);
            log.Supply+=Math.Max(0,restored-mixed)*l;
            log.Damping+=Math.Max(0,mixed-restored)*l;
            mixed=restored;log.Recovered++;
        }
        mixed+=turned[i];
        q[i]=Math.Min(mixed,exits[i]==3?4:4/l);
        log.Capacity+=(mixed-q[i])*l;
        double next=Math.Max(0,remaining-step);
        if((exits[i]&1)!=0) Send(i+dx,q[i]*(exits[i]==3?c:l),next,u==w-1);
        if((exits[i]&2)!=0) Send(i+dz,q[i]*(exits[i]==3?s:l),next,v==n-1);
        if(exits[i]!=3 && q[i]>0) log.Turned++;
    }
    double Cue(int i,int stride,int available)
    {
        for(int k=2;k<=3 && k<=available;k++)
            if(solid[i+k*stride]) return k==2?.5:.25;
        return 0;
    }
    AirSample Value(int i)
    {
        if(solid[i]) return new(default,AirState.Solid);
        double x=0,z=0,y=0;
        if(exits[i]==0) y=turned[i];
        else if(exits[i]==1) x=l*q[i];
        else if(exits[i]==2) z=l*q[i];
        else
        {
            int ax=i%w,az=i/b.Area;
            double tx=Cue(i,dx,sx>0?w-1-ax:ax);
            double tz=Cue(i,dz,sz>0?n-1-az:az);
            x=q[i]*(c*(1-tx)+s*tz);z=q[i]*(s*(1-tz)+c*tx);
            if(tx+tz>0) log.Cues++;
        }
        var velocity=Heading.Bound(new((float)(sx*x),(float)y,(float)(sz*z)),1);
        bool free=Math.Abs(x-c)<1e-12 && Math.Abs(z-s)<1e-12;
        return new(velocity,velocity==default?AirState.Still:free?AirState.Exposed:AirState.Modified);
    }
    internal HeadingField Solve(double angle,bool dense)
    {
        long start=Stopwatch.GetTimestamp();
        int count=q.Length;
        if(!Read()) return new(scene,angle,null,null,queries,0,null);
        double area=h*(n*c+w*s);
        if(Math.Abs(log.Area-area)>1e-8*area) throw new InvalidDataException("projection");
        for(int k=0;k<w+n-1;k++)
        {
            int lo=Math.Max(0,k-n+1),hi=Math.Min(w-1,k);
            for(int u=lo;u<=hi;u++)
            for(int y=0;y<h;y++)
            {
                int i=Cell(u,y,k-u);
                if(exits[i]==0){if(q[i]>0) Escape(i,y);continue;}
                if(y+1<h) Pair(i,i+w);
                // Both intermediate cells must be open across an edge tie.
                if(u<hi && !solid[i+dx] && !solid[i-dz]) Pair(i,i+dx-dz);
            }
            for(int u=lo;u<=hi;u++)
            for(int y=0;y<h;y++) Advance(Cell(u,y,k-u),u,k-u);
            if(Stopwatch.GetElapsedTime(start).TotalSeconds>60) throw new Limit("oblique time");
        }
        if(Math.Abs(log.Residual)>1e-8*Math.Max(1,area)) throw new InvalidDataException("flux balance");
        DirectBlocks? target=dense?null:new(b);
        var samples=new AirSample[dense?count:b.Area*4];
        for(int k=0;k<n;k++)
        {
            int offset=(dense?k:k%4)*b.Area;
            for(int j=0;j<b.Area;j++) samples[offset+j]=Value(k*b.Area+j);
            target?.Plane(k,samples);
        }
        return new(scene,angle,target?.Finish(scene,true),dense?new(scene.Geometry,scene.Flow,b,samples):null,
            count,43L*count+(target?.Temporary??0),log);
    }
}
