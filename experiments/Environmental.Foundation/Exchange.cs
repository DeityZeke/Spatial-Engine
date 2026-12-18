namespace EF;

static partial class Study
{
    sealed class TanksState(bool direct)
    {
        public double A = 500, Pipe = 20, B = 500, Lost;
        public bool Sleeping;
        public int Updates;
        bool left = true, right = true, attached = true;

        public void Set(bool l, bool r, bool connected = true)
        {
            (left, right, attached, Sleeping) = (l, r, connected, false);
        }

        public void Withdraw(double litres)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(litres);
            if (litres > Pipe) throw new ArgumentOutOfRangeException(nameof(litres));
            Pipe -= litres;
            Lost += litres;
            Sleeping = false;
        }

        public void Step()
        {
            if (Sleeping) return;
            Updates++;
            double q = attached && left ? 10 * (A/1000 - Pipe/40) : 0;
            double r = attached && right ? 10 * (Pipe/40 - B/1000) : 0;
            if (direct) q = r = attached && left && right ? 5 * (A-B)/1000 : 0;
            A -= q;
            B += r;
            Pipe += q - r;
            Sleeping = Math.Max(Math.Abs(q),Math.Abs(r)) < 1e-12;
        }
    }

    static void Tanks()
    {
        using var file = Table("bridge","mode,phase,tick,A,pipe,B,removed,updates,sleep");
        foreach (bool direct in new[]{false,true})
        {
            TanksState t = new(direct);
            int tick = 0;
            void Run(string phase, int steps)
            {
                for (int i=1; i<=steps; i++)
                {
                    t.Step();
                    tick++;
                    Near(t.A+t.Pipe+t.B+t.Lost,1020,"water");
                    Check(Math.Min(t.A,Math.Min(t.Pipe,t.B))>=0,"water positivity");
                    if (phase=="balance") Near(t.A-t.B,200*Math.Pow(.99,i),"discrete decay");
                    if (i==1 || i%100==0 || i==steps)
                        file.WriteLine($"{(direct?"edge":"bridge")},{phase},{tick},{t.A},{t.Pipe},{t.B},{t.Lost},{t.Updates},{t.Sleeping}");
                }
            }
            Run("initial",10);
            Check(t.Sleeping && t.Updates==1 && t.Pipe==20,"equilibrium");
            t.A+=100;
            t.B-=100;
            t.Set(true,true);
            Run("balance",3000);
            Check(t.Sleeping,"settled");
            Near(t.A,500,"final head");
            t.Set(false,false);
            t.Withdraw(10);
            Run("closed",20);
            Near(t.Pipe,10,"isolated");
            t.Set(true,true,false);
            Run("detached",20);
            Near(t.Pipe,10,"detached inventory");
            t.Set(true,false);
            Run("left",200);
            Near(t.B,500,"sealed right");
            Near(t.Pipe,direct?10:510.0/26,"left supply");
            t.Set(true,true);
            Run("rejoin",3000);
            if (!direct)
            {
                Near(t.Pipe,1010.0/51,"refill");
                Near(t.A,t.B,"equal levels");
            }
            Bench(direct?"B.edge":"B.bridge",()=>{
                TanksState state = new(direct){A=600,B=400};
                for(int i=0;i<3000;i++) state.Step();
                return state.A;
            },32);
        }
    }

    // Positive q moves the left room's air out above the neutral plane.
    // Equal return flow at the bottom. Temperature is excess K, smoke is mass.
    static double Door(double delta, double width, int strips)
    {
        double k = Math.CopySign(.6*width*Math.Sqrt(2*9.81*Math.Abs(delta)/293.15),delta);
        if (strips==0) return k*2/3; // integral from neutral plane to 1 m
        double sum=0, dz=2.0/strips;
        for (int i=0;i<strips/2;i++) sum+=Math.Sqrt((i+.5)*dz)*dz;
        return k*sum;
    }

    static void Doors()
    {
        using var file = Table("door","strips,second,width,upperM3s,lowerM3s,leftK,rightK,leftMass,rightMass");
        foreach (int strips in new[]{1,2,32,0})
        {
            double q = Door(10,1,strips);
            Near(Door(-10,1,strips),-q,"reversal");
            Near(Door(10,.5,strips),q/2,"width");
            Near(Door(0,1,strips),0,"thermal equilibrium");
            if (strips!=1) Check(q>0,"two branches");
            double Replay(bool log)
            {
                double a=10,b=0,m=1,n=0;
                for (int i=0;i<6000;i++)
                {
                    double width=i<100?1:i<200?.5:i<300?0:1;
                    double top=Door(a-b,width,strips), flow=Math.Abs(top)*.1/30;
                    double heat=flow*(a-b), mass=flow*(m-n);
                    if(log)
                    {
                        if(i%10==0 && (i<=600 || i%500==0 || i==5990))
                            file.WriteLine($"{strips},{i/10},{width},{top},{-top},{a},{b},{m},{n}");
                        Near(a+b,10,"door heat");
                        Near(m+n,1,"door smoke");
                        Check(flow<.5 && a>=b && m>=n && n>=0,"door monotonicity");
                        if (width==0 || strips==1) Check(heat==0 && mass==0,"door stop");
                        if (i==300 && strips!=1) Check(mass>0 && heat>0,"reopen");
                    }
                    a-=heat;
                    b+=heat;
                    m-=mass;
                    n+=mass;
                }
                if(log)
                {
                    // Finite-time approach to equilibrium is an observation, not an invariant.
                    file.WriteLine($"{strips},600,1,{Door(a-b,1,strips)},{-Door(a-b,1,strips)},{a},{b},{m},{n}");
                    // dD/dt = -2 q(10) (D/10)^1.5 * 10/30. Effective open time 585 s.
                    double exact=10/Math.Pow(1+q*585/30,2);
                    Check(Math.Abs(a-b-exact)<.001,"finite-step door integration");
                }
                return b;
            }
            Replay(true);
            Bench($"E.{strips}",()=>Replay(false),4);
        }
    }
}
