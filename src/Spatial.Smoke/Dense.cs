namespace SpatialLab.Smoke;

public sealed partial class SmokeField
{
    double[] mass=[],delta=[];
    bool[] blocked=[],active=[];
    int side;
    void InitDense()
    {
        side=32/pitch;
        mass=new double[side*side*side];
        delta=new double[mass.Length];blocked=new bool[mass.Length];active=new bool[mass.Length];
    }
    int Index(Site p)=>(p.X+16)/pitch+side*(p.Y/pitch+side*((p.Z+16)/pitch));
    Site Position(int i)=>new(i%side*pitch-16,i/side%side*pitch,i/side/side*pitch-16);

    void DenseFlux(double dt)
    {
        long t=Start();
        Array.Clear(delta);Array.Clear(active);
        double h=pitch*.25,area=h*h,inv=1/(h*area);
        int plane=side*side;
        bool Closed(int i)=>i/side%side==side-1?!vent && (boundary==null||!boundary.Open[(i/1024)*32+i%32]):blocked[i+side];
        void Pair(int i,int j,bool up)
        {
            if(blocked[j]) return;
            Evaluations++;
            double a=mass[i]*inv,b=mass[j]*inv;
            double flux=up?(Temperature==null||a==0?Rise:LocalRise(Position(i),pitch,pitch))*a/(1+b/1.5)+.09*(a-b)/h:
                Spread*(Closed(i)||Closed(j)?.22:.035+.15*Math.Min(1,(a+b)*.25))*(a-b)/h;
            if(up&&ShearMixing&&a!=b)flux+=Mixing(Position(j),1)*(a-b)/h;
            if(Drift!=null||ProbeY.HasValue)
            {
                int axis=up?1:j-i==1?0:2;
                var p=Position(j);
                if(Drift!=null&&(a!=0||b!=0))flux+=Carry(p,axis,1,1,a,b);
                if(ProbeY.HasValue)Cut(p,axis,flux*area);
            }
            if(flux==0) return;
            double moved=area*dt*flux;
            delta[i]-=moved;delta[j]+=moved;Transfers++;
            active[i]=active[j]=true;
        }
        int i=0;
        for(int z=0;z<side;z++) for(int y=0;y<side;y++) for(int x=0;x<side;x++,i++)
        {
            if(blocked[i]) continue;
            if(vent&&Drift!=null&&mass[i]>0&&(x==0||x==31||z==0||z==31))
            {
                double outward=dt*SideRate(Position(i),1,1,mass[i]*inv);
                escaped+=outward;delta[i]-=outward;
            }
            if(x+1<side) Pair(i,i+1,false);
            if(z+1<side) Pair(i,i+plane,false);
            if(y+1<side) Pair(i,i+side,true);
            else if(vent && mass[i]>0)
            {
                double loss=dt*LocalRise(Position(i),pitch,pitch)*mass[i]/h;
                delta[i]-=loss;escaped+=loss;
                if(loss>0){Transfers++;active[i]=true;}
            }
        }
        End(Phase.Transport,t);
    }
    void ApplyDense()
    {
        for(int i=0;i<mass.Length;i++)
        {
            mass[i]+=delta[i];
            Require(mass[i]);
        }
    }
}
