using System.Globalization;
using System.Numerics;
using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

sealed class Score
{
    public Exchange Total;
    public double EnergyError,MassError,Net,Mean,Inventory,Upper,TempError,SmokeError,WindError,MaxSpeed;
    public double Arrival,Lower,Ceiling,Far,Reverse,Onset,Established,EndContrast,Far90,Floor90;
    public double Activate,Peak,Dose,Above,Path,PathError,PathDose,TopTime,SmokeDose;
    public int Miss,False,Positive,Count,Cross,Raw,Walk,Dir,DirMatch,Signs,Wrong,Active;
    public Vector3 P;
    public Region A,B;
    public Reading Local;
    public bool Avoid;
    public double Movement,Up,Right,Down,Return;
    public static double Delay(double a,double b)=>a==b?0:a==0||b==0?999:Abs(a-b);
    static bool Close(double a,double b,double tolerance)=>Abs(a-b)<=tolerance*Abs(b);
    public bool Aggregate=>Mean<=.5&&Inventory<=.5&&Upper<=1;
    public bool Transport(Score r)=>Delay(Arrival,r.Arrival)<=3&&Delay(Lower,r.Lower)<=3
        &&Close(Total.Forward,r.Total.Forward,.2)&&Close(Total.Back,r.Total.Back,.2)&&Close(Total.Mass,r.Total.Mass,.2)
        &&Close(Total.Energy,r.Total.Energy,.2)&&Wrong==0;
    public bool NPC(Score r)=>Positive>0 && (False+Miss)<=Count*.1 && Miss<=Positive*.05 && Delay(Onset,r.Onset)<=3;
    public bool Object(Score r)=>Close(Dose,r.Dose,.2)&&Close(Peak,r.Peak,.2)&&Abs(Above-r.Above)<=5&&Delay(Activate,r.Activate)<=3;
    public bool Visual(Score r)=>Walk>0 && Sqrt(PathError/Walk)<=.5 && Close(Path,r.Path,.25)&&Delay(TopTime,r.TopTime)<=5&&Cross==0;
    double input,released,inputB;
    int sign;

    public void Track(View v,Scene s,double t,Score r)
    {
        if(t<=20||!v.HasMotion) return;
        if(Walk==0) P=new((float)s.Source,.26f,(float)(s.D*.5));
        var reading=v.Read(P);
        bool Invalid(Vector3 next)
        {
            if(next.X<0||next.X>=s.Count*s.W||next.Y<0||next.Y>=s.H||next.Z<0||next.Z>=s.D) return true;
            if(s.Single || (P.X<s.W)==(next.X<s.W)) return false;
            var at=Vector3.Lerp(P,next,(3-P.X)/(next.X-P.X));
            return at.Y>=2 || at.Z<.5 || at.Z>=.5+.5*v.Width;
        }
        var move=reading.V*(float)s.Dt;
        if(Invalid(P+move)) Raw++;
        // The EF.2D centre sampler extends its first sample to the wall.
        // Apply the same linear zero-normal wall condition to every tracer.
        double dx=Min(P.X,s.Count*s.W-P.X);
        if(!s.Single && (P.Y>=2||P.Z<.5||P.Z>=.5+.5*v.Width)) dx=Min(dx,Abs(P.X-s.W));
        move.X*=(float)Min(1,8*dx);
        move.Y*=(float)Min(1,8*Min(P.Y,s.H-P.Y));
        move.Z*=(float)Min(1,8*Min(P.Z,s.D-P.Z));
        var next=P+move;
        if(Invalid(next)){Cross++;next=P;}
        Path+=Vector3.Distance(P,next);P=next;Walk++;
        PathError+=Vector3.DistanceSquared(P,r.P);
        PathDose+=s.Dt*reading.T;SmokeDose+=s.Dt*reading.C;
        if(P.Y>=s.H-.5 && TopTime==0) TopTime=t;
    }

    public void Observe(Trial m,Forcing f,View v,double t,Score r,View reference)
    {
        var s=m.S;
        double dt=s.Dt;
        A=m.Region(0);B=s.Single?default:m.Region(1);
        Total.Accumulate(m.Flux);
        input+=f.Heat*dt;
        if(f.Source==1)inputB+=f.Heat*dt;
        released+=f.Smoke*dt;
        double wall=m.Liner is {} l?l.Flow.LostJ+l.Flow.Wall.Sum()*HeatRoom.Flow.LinerCapacity:m.Small?.WallEnergy()??0;
        EnergyError=Max(EnergyError,Max(Abs(A.Mean*s.Volume*1206+wall-(input-inputB-Total.Energy)),Abs(B.Mean*s.Volume*1206-(inputB+Total.Energy))));
        MassError=Max(MassError,Max(Abs(A.Mass-(released-Total.Mass)),Abs(B.Mass-Total.Mass)));
        Net=Max(Net,Abs(m.Flux.Forward-m.Flux.Back)/dt);
        if(!(EnergyError<=1e-8*Max(1,input)&&MassError<=1e-8*Max(1,released)&&Net<=1e-6) ||
            m.Width==0&&!m.Flux.Equals(default(Exchange)))throw new InvalidDataException($"Ledger {EnergyError} {MassError} {Net}");
        foreach(int room in new[]{0,1})
        {
            Region a=room==0?A:B,b=room==0?r.A:r.B;
            Mean=Max(Mean,Abs(a.Mean-b.Mean));Inventory=Max(Inventory,Abs(a.Mass-b.Mass));
            Upper=Max(Upper,Abs((a.Mass-a.Low)-(b.Mass-b.Low)));
        }
        if(B.Mass>=.1&&Arrival==0) Arrival=t;
        if(B.Low>=.1&&Lower==0) Lower=t;
        if(A.Top>=.1&&Ceiling==0) Ceiling=t;
        if(A.FarLow>=.1&&Far==0) Far=t;
        if(Abs(t-90)<1e-6){Far90=A.FarLow;Floor90=A.Low;}
        if(Abs(t-(s.Single?60:85))<1e-6) EndContrast=A.Contrast;
        Movement=m.Flux.High/dt;
        if(Abs(Movement)>.001)
        {
            if(sign*Sign(Movement)<0&&Reverse==0) Reverse=t;
            sign=Sign(Movement);
        }
        if(Abs(r.Movement)>.001){Signs++;if(Sign(r.Movement)!=Sign(Movement))Wrong++;}
        Reading Read(double x,double y)=>v.Read(new((float)x,(float)y,(float)(s.D*.5)));
        Up=Read(s.Source,.5*s.H).V.Y;Right=Read(s.W*.5,s.H-.25).V.X;
        Down=Read(s.W*.88,s.H*.5).V.Y;Return=Read(s.W*.5,.25).V.X;
        if(Established==0 && Up>.01 && Right>.01 && Down<-.01 && Return<-.01) Established=t;
        Local=Read(s.W*.72,s.H-.38);
        Dose+=Local.T*dt;Peak=Max(Peak,Local.T);
        if(Local.T>=2){Above+=dt;if(Activate==0)Activate=t;}
        Avoid=Read(s.W*(s.Single?.82:1.55),.6).C>=.1;
        if(Avoid&&Onset==0) Onset=t;
        Count++;
        if(r.Avoid){Positive++;if(!Avoid)Miss++;} else if(Avoid)False++;
        Track(v,s,t,r);
        for(int j=0;j<16;j++)
        {
            Vector3 p=new((float)((.05+.9*(j%4)/3)*s.W+(j>=8&&!s.Single?s.W:0)),
                (float)(s.H*(.15+.7*(j/4%2))), (float)(s.D*(.3+.4*(j%2))));
            var a=v.Read(p);var b=reference.Read(p);
            TempError+=Abs(a.T-b.T);SmokeError+=Abs(a.C-b.C);
            WindError+=Vector3.Distance(a.V,b.V);
            MaxSpeed=Max(MaxSpeed,a.V.Length());
            if(b.V.Length()>.01){Dir++;if(Vector3.Dot(a.V,b.V)>0)DirMatch++;}
            Active++;
        }
        if(!double.IsFinite(WindError+TempError+SmokeError+Path+Dose)) throw new InvalidDataException("Invalid sample");
    }
}

static partial class Study
{
    static string path="";
    static StreamWriter Csv(string file,string header)
    {
        var w=new StreamWriter(Path.Combine(path,file+".csv"));
        w.WriteLine(header);return w;
    }
    static double Us(long t)=>t*1e6/Frequency;
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        path=args[0]; Directory.CreateDirectory(path);
        using var timer=new Timer(_=>Environment.FailFast("Worker budget"),null,300000,Timeout.Infinite);
        if(args[1]=="screen") Quality(["liner","original"],false);
        else if(args[1]=="diagnostics"){QueryTests(false);ScalarCosts();Cadence();Condense();World();Knots();}
        else if(args[1]=="time") Costs(int.Parse(args[2]),false);
        else if(args[1]=="localtime") Costs(int.Parse(args[2]),true);
        else if(args[1]=="hybrid"){Quality(["original"],true);Interface();QueryTests(true);}
        else if(args[1]=="quality") Quality(["liner","original","reversal",..Scene.Unseen],false);
        else throw new ArgumentException("Unknown experiment");
    }

    static void Quality(string[] names,bool hybrid)
    {
        using var summary=Csv("quality","scene,model,meanError,inventoryError,upperError,tempMAE,smokeMAE,velocityMAE,peakSpeed,dirAgree,established,ceiling,far,far90,low90,contrastCutoff,arrival,lower,reverse,ab,ba,energy,mass,net,ledgerJ,ledgerM,wrongFlow,signs,fp,fn,positive,ticks,onset,dose,peak,above,activation,path,pathRms,topTime,cross,raw,pathHeat,pathSmoke,regional,npc,object,visual,transport,div,hash");
        using var trace=Csv("trace","scene,model,time,width,mean,contrast,top,farLow,B,lower,upperFlow,up,right,down,return,avoid,temp,x,y");
        using var exchange=Csv("exchange","scene,model,heatAB,heatBA,conduct,smokeAB,smokeBA,high,low");
        using var slices=Csv("slices","scene,model,time,x,y,t,c,u,v");
        foreach(string name in names)
        {
            var s=new Scene(name);
            List<Kind> kinds=[Kind.Tuned];
            if(name is "original" or "late" or "weaker") kinds.Add(Kind.Floor);
            kinds.Add(Kind.Layers);kinds.Add(Kind.Feature);
            if(hybrid && name=="original") kinds.Add(Kind.Hybrid);
            var trials=kinds.Select(k=>new Trial(k,s)).ToArray();
            var scores=kinds.Select(_=>new Score()).ToArray();
            for(int i=0;i<s.Steps;i++)
            {
                var f=s.At(i);double t=(i+1)*s.Dt;
                View? reference=null;
                for(int j=0;j<trials.Length;j++)
                {
                    var m=trials[j];var q=scores[j];
                    try
                    {
                        m.Advance(f);
                        var view=new View(m);
                        reference??=view;
                        q.Observe(m,f,view,t,scores[0],reference);
                        if((i+1)%10==0)
                        {
                            trace.WriteLine($"{name},{m.Kind},{t:F1},{m.Width},{q.A.Mean:G8},{q.A.Contrast:G8},{q.A.Top:G8},{q.A.FarLow:G8},{q.B.Mass:G8},{q.B.Low:G8},{q.Movement:G8},{q.Up:G8},{q.Right:G8},{q.Down:G8},{q.Return:G8},{(q.Avoid?1:0)},{q.Local.T:G8},{q.P.X:G7},{q.P.Y:G7}");
                            if(name is "liner" or "original" && (int)t is 5 or 25 or 35 or 36 or 50 or 56 or 60 or 71 or 85 or 90 or 101 or 120 or 180)
                            for(int y=0;y<10;y++)
                            for(int x=0;x<s.Count*s.W*4;x++)
                            {
                                var a=view.Read(new((x+.5f)/4,(y+.5f)/4,(float)s.D/2));
                                slices.WriteLine($"{name},{m.Kind},{t:F0},{x},{y},{a.T:G6},{a.C:G6},{a.V.X:G6},{a.V.Y:G6}");
                            }
                        }
                    }
                    catch(Exception e){throw new InvalidDataException($"{name} {m.Kind} {i}",e);}
                }
            }
            for(int j=0;j<trials.Length;j++)
            {
                var m=trials[j];var q=scores[j];var r=scores[0];
                bool motion=m.Kind is not (Kind.Layers or Kind.Floor);
                var e=q.Total;
                exchange.WriteLine($"{name},{m.Kind},{e.HeatAB},{e.HeatBA},{e.Conduct},{e.SmokeAB},{e.SmokeBA},{e.High},{e.Low}");
                string Maybe(double value)=>motion?value.ToString("G10"):"NA";
                summary.WriteLine($"{name},{m.Kind},{q.Mean},{q.Inventory},{q.Upper},{q.TempError/q.Active},{q.SmokeError/q.Active},{Maybe(q.WindError/q.Active)},{Maybe(q.MaxSpeed)},{Maybe(q.DirMatch/(double)Max(1,q.Dir))},{Maybe(q.Established)},{q.Ceiling},{q.Far},{q.Far90},{q.Floor90},{q.EndContrast},{q.Arrival},{q.Lower},{q.Reverse},{q.Total.Forward},{q.Total.Back},{q.Total.Energy},{q.Total.Mass},{q.Net},{q.EnergyError},{q.MassError},{q.Wrong},{q.Signs},{q.False},{q.Miss},{q.Positive},{q.Count},{q.Onset},{q.Dose},{q.Peak},{q.Above},{q.Activate},{Maybe(q.Path)},{Maybe(Sqrt(q.PathError/Max(1,q.Walk)))},{Maybe(q.TopTime)},{Maybe(q.Cross)},{Maybe(q.Raw)},{Maybe(q.PathDose)},{Maybe(q.SmokeDose)},{q.Aggregate},{(q.Positive==0?"NA":q.NPC(r))},{q.Object(r)},{(motion?q.Visual(r):"NA")},{(s.Single?"NA":q.Transport(r))},{m.Div},{m.Grid?.Hash():X16}");
                Console.WriteLine($"{name} {m.Kind} cutoff {q.EndContrast:F2} far90 {q.Far90:F4} arrivals {q.Arrival:F1} {q.Lower:F1}");
            }
        }
    }
}
