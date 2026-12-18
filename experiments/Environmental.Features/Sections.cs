using static System.Math;
using System.Numerics;
namespace Rooms;

// Positive roll is up the left column, across the ceiling and down the right.
// Integrated stream potential at each section corner has units m^3/s.
readonly record struct Motion(Scene S,double Left,double Right,double Door,int Width)
{
    public double Roll(int room)=>room==0?Left:Right;
    public static double Opening(double y)=>Clamp(Min(y,2-y),0,1);
    public double Corner(int x,double y)
    {
        if(x==2 && !S.Single) return Door*Opening(y);
        if(x%2==0 || y<=0 || y>=S.H) return 0;
        return Roll(x/2)*Sin(PI*y/S.H);
    }
    public Vector3 At(double x,double y,double z)
    {
        int room=x<S.W?0:1;
        double t=x/S.W-room, b=PI*y/S.H;
        // A separable depth envelope integrates to one. The portal has its
        // own compact support. Velocity is the planar curl within each slice.
        double gain=Roll(room)*(1-Cos(2*PI*z/S.D))/S.D;
        double u=-gain*Sin(PI*t)*Cos(b)*PI/S.H;
        double v=gain*Cos(PI*t)*Sin(b)*PI/S.W;
        if(Width>0 && z>=.5 && z<.5+.5*Width && y<2)
        {
            double a=room==0?2*t-1:1-2*t;
            if(a>0)
            {
                double g=Door/(.5*Width);
                u+=g*a*a*(3-2*a)*(y<1?-1:1);
                v+=g*Opening(y)*6*a*(1-a)*(room==0?2:-2)/S.W;
            }
        }
        return new((float)u,(float)v,0);
    }
}

sealed class Sections
{
    public readonly Scene S;
    public readonly bool Layers;
    public readonly int Count,Channels;
    public readonly double Volume;
    public readonly double[] Temp,Mass,Wall;
    readonly double[] heat,delta,outgoing;
    double left,right,door;
    public Motion Field;
    public double Loss,PeakWeight;
    public long Links;
    public long Bytes=>8L*(Temp.Length+Mass.Length+Wall.Length+heat.Length+delta.Length+outgoing.Length);
    public Sections(Scene s,bool layers=false,int channels=1)
    {
        S=s; Layers=layers; Count=s.Count*8; Volume=s.Volume/8; Channels=channels;
        Temp=new double[Count]; heat=new double[Count]; outgoing=new double[Count];
        Mass=new double[channels*Count]; delta=new double[Mass.Length];
        Wall=new double[s.Single?Count:0];
        Field=new(s,0,0,0,0);
    }

    public void Drive(int width)
    {
        double Roll(int start,double old)
        {
            if(Layers) return 0;
            double head=0;
            for(int y=0;y<4;y++) head+=.25*(Temp[start+y]-Temp[start+y+4]);
            double target=.38*S.W*S.D*.5*Sqrt(2*9.81*S.H*Abs(head)/293.15)*Sign(head);
            return old+S.Dt*(target-old)/4;
        }
        left=Roll(0,left);
        if(!S.Single) right=Roll(8,right);
        if(width==0) door=0;
        else
        {
            double head=0;
            for(int i=0;i<8;i++) head+=(Temp[i]-Temp[i+8])/8;
            double target=.4*(width*.5)*Sqrt(2*9.81*Abs(head)/293.15)*Sign(head);
            door+=S.Dt*(target-door)/2;
        }
        Field=new(S,left,right,door,width);
    }

    // All channels read the same pre-update state. Matching opposite
    // withdrawals are recorded separately even when their net volume is zero.
    void Move(int i,int j,double rate,double mix,double conduct,ref Exchange f,bool portal=false,bool upper=false)
    {
        if(rate<0){(i,j)=(j,i);rate=-rate;}
        double v=rate*S.Dt, e=v*1206*Temp[i],diff=(mix+conduct)*S.Dt*1206*(Temp[i]-Temp[j]);
        double k=(e+diff)/(1206*Volume);
        heat[i]-=k;heat[j]+=k;
        outgoing[i]+=v+(mix+conduct)*S.Dt; outgoing[j]+=(mix+conduct)*S.Dt;
        for(int c=0;c<Mass.Length;c+=Count)
        {
            double m=(v*Mass[i+c]+mix*S.Dt*(Mass[i+c]-Mass[j+c]))/Volume;
            delta[i+c]-=m;delta[j+c]+=m;
            if(portal && c==0){if(i<8) f.SmokeAB+=m; else f.SmokeBA+=m;}
        }
        if(portal)
        {
            if(i<8){f.Forward+=v;f.HeatAB+=e;f.Conduct+=diff;}
            else {f.Back+=v;f.HeatBA+=e;f.Conduct-=diff;}
            if(upper) f.High+=i<8?v:-v;else f.Low+=i<8?v:-v;
        }
        Links++;
    }

    public Exchange Step(Forcing input)
    {
        int width=input.Width(0);
        Drive(width);
        Array.Clear(heat);Array.Clear(delta);Array.Clear(outgoing);
        Exchange f=default;
        double dy=S.H/4,area=S.W*S.D*.5;
        for(int x=0;x<S.Count*2;x++)
        for(int y=0;y<4;y++)
        {
            int i=4*x+y;
            double lo=y*dy,hi=(y+1)*dy;
            if(y<3)
            {
                double rate=Field.Corner(x+1,hi)-Field.Corner(x,hi);
                // Equal opposing entrainment depends on unstable stratification.
                double mix=.14*area*Sqrt(2*9.81*dy*Max(0,Temp[i]-Temp[i+1])/293.15);
                Move(i,i+1,rate,mix,.01*area/dy,ref f);
            }
            if(x%2==0)
            {
                double rate=Field.Corner(x+1,lo)-Field.Corner(x+1,hi);
                Move(i,i+4,rate,0,.01*S.D*dy/(S.W*.5),ref f);
            }
            else if(x==1 && width>0 && lo<2)
            {
                double mid=Clamp(1,lo,hi);
                // Split at the neutral plane even inside one band.
                if(lo<mid) Move(i,i+4,-door*(mid-lo),0,.01*.5*width*(mid-lo)/S.W,ref f,true,false);
                if(hi>mid) Move(i,i+4,door*(Min(hi,2)-mid),0,.01*.5*width*(Min(hi,2)-mid)/S.W,ref f,true,true);
            }
            if(S.Single)
            {
                double surface=(S.D+S.W)*dy+(y==0||y==3?area:0);
                double q=2.5*surface*S.Dt*(Temp[i]-Wall[i]),loss=.45*surface*S.Dt*Wall[i];
                heat[i]-=q/(1206*Volume);
                Wall[i]+=(q-loss)/(1000*surface);
                Loss+=loss;
            }
        }
        int source=8*input.Source+(input.Source==0?(S.Source<S.W/2?0:4):4);
        heat[source]+=input.Heat*S.Dt/(1206*Volume);
        for(int i=0;i<Count;i++)
        {
            PeakWeight=Max(PeakWeight,outgoing[i]/Volume);
            if(!(PeakWeight<1)) throw new InvalidDataException("Section stability");
            Temp[i]+=heat[i];
            if(!(Temp[i]>=-1e-10)) throw new InvalidDataException("Temperature");
        }
        for(int i=0;i<Mass.Length;i++)
        {
            Mass[i]+=delta[i]+(i%Count==source?input.Smoke*S.Dt:0);
            if(!(Mass[i]>=-1e-10)) throw new InvalidDataException("Mass");
        }
        if(Layers)
        {
            for(int i=0;i<Count;i++) if(i%8<4)
            {
                Temp[i]=Temp[i+4]=(Temp[i]+Temp[i+4])*.5;
                for(int k=i;k<Mass.Length;k+=Count) Mass[k]=Mass[k+4]=(Mass[k]+Mass[k+4])*.5;
            }
        }
        return f;
    }
    public double WallEnergy()
    {
        double e=Loss;
        for(int i=0;i<Wall.Length;i++)
            e+=1000*Wall[i]*((S.D+S.W)*S.H/4+(i%4 is 0 or 3?S.W*S.D*.5:0));
        return e;
    }
}
