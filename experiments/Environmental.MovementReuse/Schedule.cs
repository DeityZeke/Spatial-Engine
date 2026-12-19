namespace ThroughFlow;

enum Policy { Full, Fixed, Convergence, Dependency, Combined, Flux, Weights }
readonly record struct Drivers(int Stage,double Left,double Right,bool Fan,bool Slide=false,double Target=0);
record Trial(Case Grid,int Channels=1)
{
    public string Name=>Grid.Name;
    public int Steps=>Grid.Duration;
    public static Trial Line(int n)=>new(Case.All.Single(c=>c.Name==$"line{n}"));
    public static readonly Trial[] Stable=[
        .. new[]{2,4,8,16,32}.Select(Line),
        new(new Case("equal16",16,Steps:600)),new(new Case("equal32",32,Steps:600)),
        new(new Case("four",8),4),new(new Case("eight",8),8)];
    public static readonly Trial[] Changing=[
        new(new Case("doors",5,Speed:.25,Routes:"loop",Steps:880),4),
        new(new Case("drive",4,Steps:950)),new(new Case("inlet",4,Steps:550)),
        new(new Case("fan",8,Force:1,Steps:680)),new(new Case("churn",4,Steps:340)),
        new(new Case("readers",4,Steps:480),2)];
    public static readonly Trial[] Diagnostics=[
        new(new Case("exact",4,Steps:500)),new(new Case("hold",4,Steps:10000)),
        new(new Case("gap",2,Speed:.125,Aperture:1,Steps:800)),
        new(new Case("drift",4,Steps:800))];

    public Drivers At(int t)
    {
        double h=Grid.Head;
        switch(Name)
        {
            case "doors":
                // Closed A keeps the collector connection. Translate the
                // remaining single port once during the obstruction.
                int stage=t switch { <40=>0,<320=>1,<480=>2,<640=>3,_=>4 };
                return new(stage,stage>=3?0:h,stage>=3?h:0,false,t is >=180 and <320);
            case "drive":
                return t switch { <40=>new(0,h,0,false), <260=>new(0,h*.75,0,false),
                    <480=>new(0,h*.75,h*.25,false), <700=>new(0,0,h,false), _=>new(0,h,0,false) };
            case "inlet":
                // For uniform speed v, the pressure needed for one discrete
                // step is L * (v + (v - v_old)/dt). Verify every inlet normal.
                double v=t is >=40 and <280?.3:.5;
                double last=t-1 is >=40 and <280?.3:.5;
                if(t<40)return new(0,h,0,false);
                return new(0,Grid.Rooms*Grid.Planes*Grid.H*(v+(v-last)/Case.Dt),0,false,false,v);
            case "fan":return new(0,h,0,t is >=30 and <230 or 451);
            case "churn":return new(0,t>=0&&t/3%2==1?h*.8:h,0,false);
            case "drift":return new(0,h+Math.Max(0,t)*5e-8,0,false);
            default:return new(0,h,0,false);
        }
    }
    public bool Mark(int tick,int channel)=>tick==channel*7 ||
        (Name=="readers"&&channel==1&&tick==135) ||
        (Name is "doors" or "drive" or "inlet" or "fan" or "hold" && tick>0 && tick%156==channel*7);
}

sealed partial class World
{
    public void SeedPlug()
    {
        for(int j=0;j<Faces.Length;j++)U[j]=Faces[j].Axis==0?C.Speed:0;
        foreach(var r in Rooms)
            for(int i=0;i<r.Size;i++)
                r.Pressure[i]=C.Head-((i+r.Start)/r.Plane+.5)*C.H*C.Speed;
    }
    public void ApplyDrivers(Drivers next,Drivers prior)
    {
        Configure(next.Stage);
        Left=next.Left;
        Right=next.Right;
        if(next.Slide&&!prior.Slide)
        {
            int j=Array.FindIndex(Faces,f=>f.Port==0);
            var f=Faces[j];
            diag[f.A]--;diag[f.B]--;
            Faces[j]=f with {A=f.A+3,B=f.B+3};
            diag[f.A+3]++;diag[f.B+3]++;
            Links[0]=Links[0] with {First=f.A+3};
            U[j]=0;
        }
    }
}
