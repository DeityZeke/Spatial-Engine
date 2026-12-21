using Dynamics.Energy;

static partial class Program
{
    static void EnergyChecks()
    {
        var pair=new HeatPair(10,30,2,0,0);
        HeatBalance equal=new(300,300);
        Require(pair.Step(equal,.1,0,0,0)==equal,"no forcing");
        double Run(double dt)
        {
            HeatBalance s=new(270,310);
            for(int i=0;i<5/dt;i++)s=pair.Step(s,dt,0,0,0);
            Require(Abs(pair.StoredJ(s)-12000)<1e-8&&Abs(s.IntoAJ-10*(s.A-270))<1e-8,"paired");
            double error=Abs(s.A-(300-30*Exp(-2*(1d/10+1d/30)*5)));
            s=pair.Step(s,dt,200,0,0);
            Require(s.SuppliedJ==200*dt,"pulse");
            return error;
        }
        Require(Run(.5)>3.9*Run(.25),"second order");
        foreach(double invalid in new[]{0,-1,2,double.PositiveInfinity,double.NaN})
        {
            try{pair.Step(equal,invalid,1,1,300);throw new Exception("bad dt");}
            catch(ArgumentOutOfRangeException){}
        }
        foreach(var invalid in new Action[]{()=>new HeatPair(double.NaN,1,0,0,0),
            ()=>pair.Step(new(1,double.NaN),.1,0,0,0),()=>pair.Step(equal,.1,double.PositiveInfinity,0,0),
            ()=>pair.Step(equal,.1,1,1,double.NaN)})
        {
            try{invalid();throw new Exception("bad input");}catch(ArgumentOutOfRangeException){}
        }
        const double c=234*1.2*1005;
        var room=new HeatPair(c,c,160,105,135);
        HeatBalance state=new(283.15,283.15);
        double start=room.StoredJ(state),x=state.A,y=state.B;
        // Independent analytic exponential of the symmetric 2x2 matrix about
        // each segment's equilibrium. No stepping, interpolation or subcycling.
        void Segment(int n,double w,double t)
        {
            double det=265*295-160*160;
            double a=t+w*(295*.22+160*.78)/det,b=t+w*(160*.22+265*.78)/det;
            double r=Sqrt(15*15+160*160),k=n/c;
            double u=Exp(-280*k)*Cosh(r*k),v=Exp(-280*k)*Sinh(r*k)/r;
            (x,y)=(a+(u+15*v)*(x-a)+160*v*(y-b),b+160*v*(x-a)+(u-15*v)*(y-b));
            for(int j=0;j<n*10;j++)state=room.Step(state,.1,w*.22,w*.78,t);
            double residual=room.StoredJ(state)-start-state.SuppliedJ-state.ReservoirJ;
            Console.WriteLine($"PAIR dt={n} exterior={t} C={state.A-273.15},{state.B-273.15} errorK={state.A-x},{state.B-y} residualJ={residual} input={state.SuppliedJ} reservoir={state.ReservoirJ}");
            Require(Abs(state.A-x)<.01&&Abs(state.B-y)<.01&&Abs(residual)<.1,"reference");
        }
        Segment(60,8000,283.15);Segment(240,8000,283.15);Segment(900,8000,283.15);
        Segment(600,3000,283.15);Segment(1800,0,283.15);
        Require(state.SuppliedJ==11400000&&state.ReservoirJ<0,"source");
        double prior=state.ReservoirJ,expected=state.ReservoirJ+c*(2*303.15-x-y);
        Segment(60,0,303.15);
        Require(state.ReservoirJ>prior&&Abs(state.ReservoirJ-(expected-c*(2*303.15-x-y)))<.1,"reversed");
    }
}
