using static System.Math;

namespace Rooms;

// Diagnostics only. Observations and the exact trajectory never enter Solve.
sealed class Audit(Solve solver)
{
    public readonly Solve Model=solver;
    public readonly Region[] Regions=solver.Rooms.Select(_=>new Region()).ToArray();
    public readonly Branch[] Branches=solver.Edges.Select(_=>new Branch()).ToArray();
    public double Heat,Smoke,ErrorJ,ErrorM,Net,MaxVelocity,MaxGradient,MaxT,MaxCellM,MaxRoomK,MaxRoomM,MaxRate;
    public double Speed,StepVelocity,StepRate,StepK,StepM,Grad;
    public long HashMiss;
    public int ArrivalError,ReversalError;

    public sealed class Region
    {
        public double ExpectedJ,ExpectedM,Temp,Contrast,Mass,Low,MaxK,MaxM;
        public int Arrival,Lower;
    }

    public sealed class Branch
    {
        public int Direction,Reversal,Switches;
        public Exchange Ledger;
    }

    public ulong Hash()
    {
        ulong result=14695981039346656037UL;
        void Mix(double x)=>result=unchecked((result^BitConverter.DoubleToUInt64Bits(x))*1099511628211UL);
        for(int z=0;z<8;z++)
        for(int y=0;y<10;y++)
        foreach(var room in Model.Rooms)
        for(int x=0;x<12;x++)
        {
            int i=room.At(x,y,z);
            Mix(room.P[i]); Mix(room.T[i]); Mix(room.M[i]);
            Mix(room.U[i]); Mix(room.V[i]); Mix(room.W[i]);
        }
        return result;
    }

    static int Delay(int a,int b)=>a==b?0:a==0||b==0?int.MaxValue:Abs(a-b);
    public void CompareTimes(Audit other)
    {
        for(int i=0;i<Regions.Length;i++)
        {
            Region r=Regions[i],s=other.Regions[i];
            ArrivalError=Max(ArrivalError,Max(Delay(r.Arrival,s.Arrival),Delay(r.Lower,s.Lower)));
        }
        for(int i=0;i<Branches.Length;i++)
        {
            Branch r=Branches[i],s=other.Branches[i];
            ReversalError=Max(ReversalError,r.Switches==s.Switches?Delay(r.Reversal,s.Reversal):int.MaxValue);
        }
    }

    static double CellDivergence(Zone z,int i)=>4*Abs(z.U[i]-z.U[i-1]+z.V[i]-z.V[i-z.Row]+z.W[i]-z.W[i-z.Plane]);

    void ObserveDoor(Audit other,int index,int tick,Forcing forcing)
    {
        var d=Model.Edges[index];
        var reference=other.Model.Edges[index];
        Exchange x=d.Flux,y=reference.Flux;
        if(d.Count!=16*forcing.Width(index) || d.Count==0 && !x.Equals(default(Exchange)))
            throw new InvalidDataException("stale door");
        Net=Max(Net,Abs(x.Forward-x.Back)*10);
        StepRate=Max(StepRate,10*Max(Abs(x.Forward-y.Forward),Abs(x.Back-y.Back)));
        var branch=Branches[index];
        branch.Ledger.Accumulate(x);
        if(Abs(x.High)>.0001)
        {
            int sign=Sign(x.High);
            if(branch.Direction*sign<0)
            {
                branch.Switches++;
                if(branch.Reversal==0) branch.Reversal=tick;
            }
            branch.Direction=sign;
        }
        Regions[d.L].ExpectedJ-=x.Energy;
        Regions[d.R].ExpectedJ+=x.Energy;
        Regions[d.L].ExpectedM-=x.Mass;
        Regions[d.R].ExpectedM+=x.Mass;
        Zone a=Model.Rooms[d.L],b=Model.Rooms[d.R];
        for(int z=2;z<6;z++)
        for(int y0=0;y0<8;y0++)
        {
            int i=a.At(11,y0,z),j=b.At(0,y0,z);
            if(a.U[i]!=b.U[j-1] || (z>=2+2*forcing.Width(index) && a.U[i]!=0))
                throw new InvalidDataException("normal mismatch or obstructed crossing");
        }
        for(int k=0;k<d.Count;k++)
        {
            var (i,j,_,_)=d.Faces[k];
            // After projection the corrected velocity is independent evidence
            // for the pressure stencil used by the trigger, including floor rows.
            if(Abs(Solve.ResidualAt(a,i,k%8==0)-CellDivergence(a,i))>1e-10 ||
               Abs(Solve.ResidualAt(b,j,k%8==0)-CellDivergence(b,j))>1e-10)
                throw new InvalidDataException("trigger stencil");
            Grad=Max(Grad,12*Abs((a.P[i]-b.P[j])-(other.Model.Rooms[d.L].P[i]-other.Model.Rooms[d.R].P[j])));
        }
    }

    public void Observe(Audit other,int tick,Forcing f)
    {
        Heat+=.1*f.Heat; Smoke+=.1*f.Smoke;
        Regions[f.Source].ExpectedJ+=.1*f.Heat;
        Regions[f.Source].ExpectedM+=.1*f.Smoke;
        Speed=StepVelocity=StepRate=StepK=StepM=Grad=0;
        for(int k=0;k<Branches.Length;k++) ObserveDoor(other,k,tick,f);
        double totalJ=0,totalM=0;
        for(int r=0;r<Regions.Length;r++)
        {
            var a=Model.Rooms[r];var b=other.Model.Rooms[r];
            var local=Regions[r];var control=other.Regions[r];
            double temp=0,contrast=0,mass=0,low=0;
            for(int z=0;z<8;z++)
            for(int y=0;y<10;y++)
            for(int x=0;x<12;x++)
            {
                int i=a.At(x,y,z);
                temp+=a.T[i]; mass+=a.M[i];
                contrast+=y<5?-a.T[i]:a.T[i];
                if(y<5) low+=a.M[i];
                Speed=Max(Speed,Max(Abs(a.U[i]),Max(Abs(a.V[i]),Abs(a.W[i]))));
                StepVelocity=Max(StepVelocity,Max(Abs(a.U[i]-b.U[i]),Max(Abs(a.V[i]-b.V[i]),Abs(a.W[i]-b.W[i]))));
                MaxT=Max(MaxT,Abs(a.T[i]-b.T[i]));
                MaxCellM=Max(MaxCellM,Abs(a.M[i]-b.M[i]));
                if(x<11) Gradient(a,b,i,1);
                if(y<9) Gradient(a,b,i,a.Row);
                if(z<7) Gradient(a,b,i,a.Plane);
            }
            local.Temp=temp/960;
            local.Contrast=contrast/480;
            local.Mass=mass;
            local.Low=low;
            if(mass>=.1 && local.Arrival==0) local.Arrival=tick;
            if(low>=.1 && local.Lower==0) local.Lower=tick;
            double kError=Max(Abs(local.Temp-control.Temp),Abs(local.Contrast-control.Contrast));
            double mError=Max(Abs(mass-control.Mass),Abs(low-control.Low));
            local.MaxK=Max(local.MaxK,kError);
            local.MaxM=Max(local.MaxM,mError);
            StepK=Max(StepK,kError); StepM=Max(StepM,mError);
            double energy=temp*(1206.0/64);
            totalJ+=energy; totalM+=mass;
            ErrorJ=Max(ErrorJ,Abs(energy-local.ExpectedJ));
            ErrorM=Max(ErrorM,Abs(mass-local.ExpectedM));
        }
        ErrorJ=Max(ErrorJ,Abs(totalJ-Heat)); ErrorM=Max(ErrorM,Abs(totalM-Smoke));
        MaxRoomK=Max(MaxRoomK,StepK); MaxRoomM=Max(MaxRoomM,StepM);
        MaxVelocity=Max(MaxVelocity,StepVelocity);
        MaxGradient=Max(MaxGradient,Grad); MaxRate=Max(MaxRate,StepRate);
        if(!(Net<=1e-6 && ErrorJ<=1e-8*Max(1,Heat) && ErrorM<=1e-8*Max(1,Smoke)
            && Model.W.Correction<2e-8 && double.IsFinite(Speed)))
            throw new InvalidDataException("ledger or convergence");
    }

    void Gradient(Zone a,Zone b,int i,int stride)=>
        Grad=Max(Grad,12*Abs((a.P[i]-a.P[i+stride])-(b.P[i]-b.P[i+stride])));
}
