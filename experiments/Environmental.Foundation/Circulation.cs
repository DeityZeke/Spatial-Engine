using System.Diagnostics;
using HeatRoom;
using Spatial.Carrier;
using static HeatRoom.Room;

namespace EF;

static partial class Study
{
    static readonly int[] Stride=[1,Row,Plane];

    // Prescribed balanced clean intake and equal exhaust on the right wall.
    // Reuse the existing Neumann solve once. Only passive transport sees this overlay.
    static double[][] Vent(Room room)
    {
        List<Face> faces=[];
        for(int axis=0;axis<3;axis++)
            foreach(int i in room.Faces[axis]) faces.Add(new(i,i+Stride[axis],1,0));
        for(int z=4;z<8;z++)
        {
            faces.Add(new(At(15,0,z),-1,0,-.01));
            faces.Add(new(At(15,9,z),-1,0,.01));
        }
        var flux=new BalancedFlux(Size,faces.ToArray());
        Check(flux.Residual<=1e-8,"port correction");
        double[][] speed=[new double[Size],new double[Size],new double[Size]];
        foreach(var f in flux.Faces)
            if(f.B>=0) speed[Array.IndexOf(Stride,f.B-f.A)][f.A]=f.Rate/(H*H);
        return speed;
    }

    sealed class Tracer(Room room)
    {
        public readonly double[] M=new double[Size];
        readonly double[] change=new double[Size];
        public double Export;

        public void Step(Flow flow,double dt,bool inject,bool drift=false,double[][]? extra=null)
        {
            Array.Clear(change);
            for(int axis=0;axis<3;axis++)
            {
                if(drift && axis!=1) continue;
                var v=axis==0?flow.U:axis==1?flow.V:flow.W;
                foreach(int i in room.Faces[axis])
                {
                    int j=i+Stride[axis];
                    double u=drift?.2:v[i]+(extra==null?0:extra[axis][i]);
                    double dm=dt/H*u*M[u>=0?i:j];
                    change[i]-=dm;
                    change[j]+=dm;
                }
            }
            if(extra!=null)
                for(int z=4;z<8;z++)
                {
                    int i=At(15,9,z);
                    double loss=.01*dt*M[i]/(H*H*H);
                    change[i]-=loss;
                    Export+=loss;
                }
            if(inject) foreach(int i in room.Heater) change[i]+=dt/room.Heater.Length;
            foreach(int i in room.Air) M[i]+=change[i];
        }
    }

    static void Circulation()
    {
        Room room=new();
        var vent=Vent(room);
        using var log=Table("room","hz,second,up,right,down,left,vertical,peakSpeed,residualJ,maxDivergence,maxWeight");
        using var trace=Table("tracer","mode,second,top2,topHalf,farUpper,farLower,meanX,meanY,export,residual");
        using var maps=Table("section","second,x,y,mass,K,u,v");
        foreach(int hz in new[]{10,20})
        {
            Flow f=new(room,1.0/hz);
            Tracer shared=new(room), independent=new(room), open=new(room);
            double weight=0,div=0,error=0;
            for(int step=0;step<120*hz;step++)
            {
                f.Step(step<60*hz?1200:0);
                weight=Math.Max(weight,f.MaxWeight);
                div=Math.Max(div,f.MaxDivergence);
                double energy=Flow.Capacity*f.T.Sum()+Flow.LinerCapacity*f.Wall.Sum()+f.LostJ;
                Near(energy,f.InputJ,"room energy");
                error=Math.Max(error,Math.Abs(energy-f.InputJ));
                bool inject=step>=20*hz && step<30*hz;
                shared.Step(f,1.0/hz,inject);
                if(hz==10)
                {
                    independent.Step(f,.1,inject,true);
                    open.Step(f,.1,inject,false,step>=500?vent:null);
                }
                double released=Math.Clamp((step+1)/(double)hz-20,0,10);
                void Verify(Tracer t,string mode)
                {
                    double total=t.M.Sum()+t.Export;
                    Near(total,released,"mass "+mode);
                    Check(t.M.Min()>=-1e-12,"negative tracer");
                    if((step+1)%hz!=0) return;
                    double top=0,upper=0,far=0,lower=0,mx=0,my=0;
                    for(int z=0;z<Z;z++)
                    for(int y=0;y<Y;y++)
                    for(int x=0;x<X;x++)
                    {
                        double m=t.M[At(x,y,z)];
                        if(y>=8) top+=m;
                        if(y>=5) upper+=m;
                        if(x>=8 && y>=5) far+=m;
                        if(x>=8 && y<5) lower+=m;
                        mx+=(x+.5)*H*m;
                        my+=(y+.5)*H*m;
                    }
                    double den=Math.Max(1e-30,total-t.Export);
                    trace.WriteLine($"{mode},{(step+1)/hz},{top},{upper},{far},{lower},{mx/den},{my/den},{t.Export},{total-released}");
                }
                Verify(shared,"shared"+hz);
                if(hz==10)
                {
                    Verify(independent,"rise");
                    Verify(open,"vent");
                    if(step<500) Check(open.M.SequenceEqual(shared.M),"closed control");
                }
                if((step+1)%hz!=0) continue;
                double up=0,right=0,down=0,left=0,vertical=0,peak=0;
                int second=(step+1)/hz;
                for(int y=0;y<Y;y++)
                for(int x=0;x<X;x++)
                {
                    double m=0,t=0,u=0,v=0;
                    for(int z=0;z<Z;z++)
                    {
                        int i=At(x,y,z);
                        if(x>=3 && x<7 && y==4 && z>=4 && z<8) up+=f.V[i]/16;
                        if(x==7 && y>=8) right+=f.U[i]/(2*Z);
                        if(x>=13 && y==4) down-=f.V[i]/(3*Z);
                        if(x==7 && y<2) left-=f.U[i]/(2*Z);
                        vertical+=f.T[i]*(y>=5?2:-2)/Count;
                        peak=Math.Max(peak,Math.Max(Math.Abs(f.U[i]),Math.Max(Math.Abs(f.V[i]),Math.Abs(f.W[i]))));
                        m+=shared.M[i];
                        t+=f.T[i]/Z;
                        u+=(f.U[i]+f.U[i-1])/(2*Z);
                        v+=(f.V[i]+f.V[i-Row])/(2*Z);
                    }
                    if(hz==10 && second is 24 or 30 or 45 or 60 or 90 or 120)
                        maps.WriteLine($"{second},{x},{y},{m:G7},{t:G7},{u:G7},{v:G7}");
                }
                log.WriteLine($"{hz},{second},{up},{right},{down},{left},{vertical},{peak},{error},{div},{weight}");
            }
            if(hz==10) Check(open.Export>0 && independent.Export==0,"vent export");
        }
        Bench("C.shell",()=>new Room().Air.Length,1,11);
        Bench("C.flow",()=>new Flow(room,.1).T.Length);
        Bench("D.scalar",()=>new Tracer(room).M.Length);
        Bench("D.overlay",()=>Vent(room)[0][0],1,11);
        if (!measure) return;
        // Matched complete trajectories. All modes follow identical thermal histories.
        using var cost=Table("trajectory","mode,step,us,movementUs,allocatedB");
        double[]? reference=null;
        using var totals=Table("complete","mode,us,processCpuMs,allocatedB");
        using var proc=Process.GetCurrentProcess();
        foreach(int id in Order(4))
        {
            Flow f=new(room,.1), second=new(room,.1);
            Tracer t=new(room);
            var rows=new (double us,double movement,long bytes)[1200];
            var cpu=proc.TotalProcessorTime;
            long begin=Stopwatch.GetTimestamp();
            for(int i=0;i<1200;i++)
            {
                long b=GC.GetAllocatedBytesForCurrentThread(), start=Stopwatch.GetTimestamp();
                int power=i<600?1200:0;
                f.Step(power);
                if(id==2) second.Step(power);
                if(id>0) t.Step(id==2?second:f,.1,i>=200 && i<300,id==3);
                double us=Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
                double movement=(f.MomentumTime+f.ProjectionTime)*1e6/Stopwatch.Frequency;
                rows[i]=(us,movement,bytes);
            }
            double elapsed=Stopwatch.GetElapsedTime(begin).TotalMicroseconds;
            cpu=proc.TotalProcessorTime-cpu;
            totals.WriteLine($"{id},{elapsed},{cpu.TotalMilliseconds},{rows.Sum(r=>r.bytes)}");
            for(int i=0;i<rows.Length;i++)
            {
                var r=rows[i];
                cost.WriteLine($"{id},{i},{r.us},{r.movement:G7},{r.bytes}");
            }
            if(id is 1 or 2)
            {
                reference??=t.M;
                Check(t.M.SequenceEqual(reference),"independent driver equivalent");
            }
        }
    }
}
