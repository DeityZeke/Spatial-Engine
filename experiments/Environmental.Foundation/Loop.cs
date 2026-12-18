using HeatRoom;

namespace EF;

static partial class Study
{
    // Bottom left, top left, top right, bottom right. One signed loop speed.
    sealed class Loop(int heatPeriod=1, int airPeriod=1, bool delayed=false)
    {
        const double capacity=7.5*1206, area=59.0/4;
        public readonly double[] T=new double[4], Wall=new double[4], Mass=new double[4];
        public double Speed, Loss, Input;
        double published, volume;
        public double Vertical => (T[1]+T[2]-T[0]-T[3])*.5;
        public double Energy => capacity*T.Sum()+1000*area*Wall.Sum()+Loss;

        public void Step(int i, bool smoke=false)
        {
            double head=.5*(T[0]+T[1]-T[2]-T[3]);
            if ((i+1)%airPeriod==0)
            {
                // 2.5 m buoyant columns, 13 m circuit, linear drag.
                Speed+=.1*airPeriod*(9.81*2.5/(293.15*13)*(delayed?published:head)-.15*Speed);
            }
            published=head;
            volume+=.1*2.5*Speed;
            if ((i+1)%heatPeriod!=0) return;
            double dt=.1*heatPeriod;
            double f=Math.Abs(volume)/7.5;
            if (!(f+dt*area*Flow.Film/capacity<1)) throw new ArithmeticException("loop CFL");
            double lastT=SpeedUpstream(T), lastM=smoke?SpeedUpstream(Mass):0;
            int d=volume>=0?1:-1;
            volume=0;
            for(int k=0,j=d>0?0:3;k<4;k++,j+=d)
            {
                double t=T[j], q=dt*area*Flow.Film*(t-Wall[j]), loss=dt*area*Flow.Outside*Wall[j];
                T[j]+=f*(lastT-t)-q/capacity;
                lastT=t;
                Loss+=loss;
                Wall[j]+=(q-loss)/(1000*area);
                if (smoke)
                {
                    double m=Mass[j];
                    Mass[j]+=f*(lastM-m);
                    lastM=m;
                }
            }
            if(i<600)
            {
                Input+=1200*dt;
                T[0]+=1200*dt/capacity;
            }
            if(smoke && i>=200 && i<300) Mass[0]+=dt;
        }

        double SpeedUpstream(double[] values) => values[volume>=0?3:0];
    }

    static void Cadence()
    {
        using var file=Table("feedback","mode,peakSpeed,peakVertical,maxSpeedError,maxVerticalError,onsetS,signChanges,turns,maxJError,heatSteps,airSteps");
        using var trace=Table("loop","mode,second,speed,vertical,lowerHot,upperHot,upperFar,lowerFar,topMass,farTopMass,farBottomMass");
        double[] baseline=new double[1200], vertical=new double[1200];
        (string name,int h,int a,bool lag)[] modes=[
            ("base",1,1,false),("previous",1,1,true),("heat2",2,1,false),("heat4",4,1,false),
            ("air2",1,2,false),("air4",1,4,false)];
        foreach(var (name,h,a,lag) in modes)
        {
            Loop l=new(h,a,lag);
            double u=0,v=0,du=0,dv=0,onset=0,error=0;
            int changes=0,turns=0,trend=0;
            for(int i=0;i<1200;i++)
            {
                double before=l.Speed;
                l.Step(i,true);
                if (name=="base") (baseline[i],vertical[i])=(l.Speed,l.Vertical);
                if(l.Speed*before<0) changes++;
                int sign=Math.Sign(l.Speed-before);
                if(sign!=0)
                {
                    if(sign*trend<0) turns++;
                    trend=sign;
                }
                if(onset==0 && l.Speed>=.01) onset=(i+1)*.1;
                u=Math.Max(u,Math.Abs(l.Speed));
                v=Math.Max(v,Math.Abs(l.Vertical));
                du=Math.Max(du,Math.Abs(l.Speed-baseline[i]));
                dv=Math.Max(dv,Math.Abs(l.Vertical-vertical[i]));
                if((i+1)%h!=0) continue;
                error=Math.Max(error,Math.Abs(l.Energy-l.Input));
                Near(l.Energy,l.Input,"loop heat");
                Near(l.Mass.Sum(),Math.Clamp(i+1-200,0,100)*.1,"loop tracer");
                Check(l.Mass.Min()>=-1e-12 && l.T.Min()>=-1e-12,"loop positivity");
                if((i+1)%20==0)
                    trace.WriteLine($"{name},{(i+1)/10.0},{l.Speed},{l.Vertical},{string.Join(',',l.T)},{l.Mass[1]+l.Mass[2]},{l.Mass[2]},{l.Mass[3]}");
            }
            file.WriteLine($"{name},{u},{v},{du},{dv},{onset},{changes},{turns},{error},{1200/h},{1200/a}");
        }
        foreach(int id in Order(modes.Length+1))
        {
            var (name,h,a,lag)=modes[id%modes.Length];
            bool smoke=id==modes.Length;
            Bench("G."+(smoke?"attached":name),()=>{
                Loop l=new(h,a,lag);
                for (int i=0;i<1200;i++) l.Step(i,smoke);
                return l.Speed+l.Mass[0];
            },16);
        }
    }
}
