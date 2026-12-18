using static System.Math;

namespace Rooms;

sealed class Audit(Network net)
{
    public readonly Network N=net;
    public readonly Local[] LocalState=Enumerable.Range(0,net.Rooms).Select(_=>new Local()).ToArray();
    public readonly Totals Total=new();
    public Totals Part=new();
    public int Arrival,Lower,Reversal,Switches,FirstFlow,SecondFlow;
    public long SignatureMiss;
    public double HeatIn,MassIn,Speed,Error,Residual,DivMean,TempError,GradError,TracerError,Grad;
    int lastSign;

    public sealed class Local
    {
        public double Heat,Mass,Low,Contrast,ExpectedHeat,ExpectedMass,MaxK,MaxM,MaxV,Peak,End,MaxContrast;
        public int Arrival,Onset;
    }

    public sealed class Totals
    {
        public long Sweeps,Events,Pairs,Bytes,Shifts,Inits;
        public int Steps,Age,StepAge,FirstBad=-1,PeakIteration;
        public double Div,Mean,Residual,Speed,Normal,Velocity,Gradient,Temp,Tracer,MeanK,Mass,Rate,
            Net,HeatError,SmokeError,AbsRate,AbsK,PeakLowError,PeakPressure;
        public Exchange Flow;
        public void Include(Audit run,Audit control,int step)
        {
            var n=run.N;
            Steps++; Sweeps+=n.Sweeps; Events+=n.Events; Pairs+=n.Elements;
            Bytes+=n.Copied; Shifts+=n.Shifts; Inits+=n.Changes;
            PeakIteration=Max(PeakIteration,n.Sweeps);
            Age=Max(Age,n.PeakAge); StepAge=Max(StepAge,n.StepAge);
            Div=Max(Div,n.Div); Mean+=run.DivMean;
            if(n.Div>1e-5 && FirstBad<0) FirstBad=step;
            Residual=Max(Residual,run.Residual);
            Velocity=Max(Velocity,run.Error); Gradient=Max(Gradient,run.GradError);
            Temp=Max(Temp,run.TempError); Tracer=Max(Tracer,run.TracerError);
            Speed=Max(Speed,run.Speed); PeakPressure=Max(PeakPressure,run.Grad);
            double h=0,m=0;
            for(int r=0;r<n.Rooms;r++)
            {
                var a=run.LocalState[r]; var b=control.LocalState[r];
                double k=Max(Abs(a.Contrast-b.Contrast),Abs(a.Heat-b.Heat)/18090);
                MeanK=Max(MeanK,k); AbsK+=k*.1;
                Mass=Max(Mass,Abs(a.Mass-b.Mass));
                PeakLowError=Max(PeakLowError,Abs(a.Low-b.Low));
                HeatError=Max(HeatError,Abs(a.Heat-a.ExpectedHeat));
                SmokeError=Max(SmokeError,Abs(a.Mass-a.ExpectedMass));
                h+=a.Heat; m+=a.Mass;
            }
            HeatError=Max(HeatError,Abs(h-run.HeatIn));
            SmokeError=Max(SmokeError,Abs(m-run.MassIn));
            Study.Check(HeatError<=1e-8*Max(1,run.HeatIn)&&SmokeError<=1e-8*Max(1,run.MassIn),"ledger");
            for(int j=0;j<n.Doors.Length;j++)
            {
                var door=n.Doors[j]; var x=door.Flux; var y=control.N.Doors[j].Flux;
                double rate=Max(Abs(x.Forward-y.Forward),Abs(x.Back-y.Back));
                Rate=Max(Rate,rate*10); AbsRate+=rate;
                Net=Max(Net,Abs(x.Forward-x.Back)*10);
                Normal=Max(Normal,door.PeakNormal);
                Flow.Accumulate(x);
            }
            Study.Check(Net<=1e-6,"net");
        }

        public const string Header="steps,sweeps,peakSweeps,events,pairs,copyB,shiftEdges,structuralInit,ageColors,ageSteps,divMax,divMean,firstBadIndex,poisson,peakSpeed,normal,gradient,AB,BA,high,low,netMax,heatAB,heatBA,diffusion,smokeAB,smokeBA,ledgerJ,ledgerMass,maxUerr,maxGradErr,maxCellKerr,maxCellMassErr,maxRoomKerr,maxRoomMassErr,maxLowErr,maxRateErr,absVolumeErr,absDegreeSeconds";
        public override string ToString()=>
            $"{Steps},{Sweeps},{PeakIteration},{Events},{Pairs},{Bytes},{Shifts},{Inits},{Age},{StepAge},{Div},{Mean/Steps},{FirstBad},{Residual},{Speed},{Normal},{PeakPressure},{Flow.Forward},{Flow.Back},{Flow.High},{Flow.Low},{Net},{Flow.HeatAB},{Flow.HeatBA},{Flow.Conduct},{Flow.SmokeAB},{Flow.SmokeBA},{HeatError},{SmokeError},{Velocity},{Gradient},{Temp},{Tracer},{MeanK},{Mass},{PeakLowError},{Rate},{AbsRate},{AbsK}";
    }

    // Diagnostics read live neighboring pressure only after the update. Reconstruct
    // the divergence a fresh pressure gradient would give at a retained interface.
    readonly double[] correction=new double[net.Rooms*960];
    public ulong Digest()
    {
        ulong hash=14695981039346656037UL;
        void Mix(double x)=>hash=unchecked((hash^BitConverter.DoubleToUInt64Bits(x))*1099511628211UL);
        for(int z=0;z<8;z++)
        for(int y=0;y<10;y++)
        for(int r=0;r<N.Rooms;r++)
        for(int x=0;x<12;x++)
        {
            var a=N.Grid(r);
            int i=a.At(N.Start(r)+x,y,z);
            Mix(a.P[i]);Mix(a.T[i]);Mix(a.M[i]);Mix(a.U[i]);Mix(a.V[i]);Mix(a.W[i]);
        }
        return hash;
    }

    public ulong Observe(Audit reference,int step,Input input,bool hash,StreamWriter? map)
    {
        ulong digest=14695981039346656037UL;
        void Mix(double x)=>digest=unchecked((digest^BitConverter.DoubleToUInt64Bits(x))*1099511628211UL);
        Speed=Error=Residual=DivMean=TempError=GradError=TracerError=Grad=0;
        HeatIn+=input.Power*.1; MassIn+=input.Smoke*.1;
        LocalState[input.Source].ExpectedHeat+=input.Power*.1;
        LocalState[input.Source].ExpectedMass+=input.Smoke*.1;
        Array.Clear(correction);
        for(int j=0;j<N.Doors.Length;j++)
        {
            var d=N.Doors[j]; var e=d.Flux;
            if(input.Width==0) Study.Check(e.Equals(default(Exchange)) && N.Events==0,"closed transfer");
            LocalState[d.L].ExpectedHeat-=e.Energy;
            LocalState[d.R].ExpectedHeat+=e.Energy;
            LocalState[d.L].ExpectedMass-=e.Mass;
            LocalState[d.R].ExpectedMass+=e.Mass;
            var a=N.Grid(d.L); var b=N.Grid(d.R);
            var first=reference.N.Grid(d.L);var second=reference.N.Grid(d.R);
            for(int k=0;k<d.Count;k++)
            {
                var (i,v,_,_)=d.Faces[k];
                var p=reference.N.Doors[j].Faces[k];
                double jump=a.P[i]-b.P[v];
                Grad=Max(Grad,Abs(jump)*12);
                GradError=Max(GradError,Abs(jump-first.P[p.I]+second.P[p.J])*12);
                double extra=(a.NextU[i]+jump-a.U[i])*4;
                int yz=(i/a.Row%(a.Y+2)-1)+10*(i/a.Plane-1);
                correction[960*d.L+12*yz+11]+=extra;
                correction[960*d.R+12*yz]-=extra;
                Study.Check(a.U[i]==b.U[v-1],"normal mismatch");
            }
        }
        var flux=N.Doors[0].Flux;
        if(flux.Forward>.0001)
        {
            if(FirstFlow==0) FirstFlow=step+1;
            if(step>=1000 && SecondFlow==0) SecondFlow=step+1;
        }
        if(Abs(flux.High)>.0001)
        {
            int sign=Sign(flux.High);
            if(lastSign!=0 && lastSign!=sign)
            {
                Switches++;
                if(Reversal==0) Reversal=step+1;
            }
            lastSign=sign;
        }
        for(int z=0;z<8;z++)
        for(int y=0;y<10;y++)
        for(int r=0;r<N.Rooms;r++)
        {
            var a=N.Grid(r);var b=reference.N.Grid(r);
            var local=LocalState[r];
            if(z==0&&y==0) local.Heat=local.Mass=local.Contrast=local.Low=local.End=0;
            int start=N.Start(r),other=reference.N.Start(r);
            for(int x=0;x<12;x++)
            {
                int i=a.At(start+x,y,z),j=b.At(other+x,y,z);
                if(hash){Mix(a.P[i]);Mix(a.T[i]);Mix(a.M[i]);Mix(a.U[i]);Mix(a.V[i]);Mix(a.W[i]);}
                double u=a.U[i],v=a.V[i],w=a.W[i];
                double dv=Max(Abs(u-b.U[j]),Max(Abs(v-b.V[j]),Abs(w-b.W[j])));
                double abs=Max(Abs(u),Max(Abs(v),Abs(w)));
                local.Peak=Max(local.Peak,abs);
                local.End=Max(local.End,abs);
                if(local.Onset==0 && abs>=.001) local.Onset=step+1;
                local.MaxV=Max(local.MaxV,dv);
                Speed=Max(Speed,abs);
                Error=Max(Error,dv);
                double div=(u-a.U[i-1]+v-a.V[i-a.Row]+w-a.W[i-a.Plane])*4;
                Residual=Max(Residual,Abs(div+correction[960*r+12*(z*10+y)+x]));
                DivMean+=Abs(div);
                double gy=y<9?(a.P[i]-a.P[i+a.Row])*12:0;
                double refGy=y<9?(b.P[j]-b.P[j+b.Row])*12:0;
                double gx=x<11?(a.P[i]-a.P[i+1])*12:0;
                double gz=z<7?(a.P[i]-a.P[i+a.Plane])*12:0;
                Grad=Max(Grad,Max(Abs(gx),Max(Abs(gy),Abs(gz))));
                GradError=Max(GradError,Abs(gy-refGy));
                if(x<11) GradError=Max(GradError,Abs(gx-(b.P[j]-b.P[j+1])*12));
                if(z<7) GradError=Max(GradError,Abs(gz-(b.P[j]-b.P[j+b.Plane])*12));
                TempError=Max(TempError,Abs(a.T[i]-b.T[j]));
                TracerError=Max(TracerError,Abs(a.M[i]-b.M[j]));
                local.Heat+=a.T[i]*(1206.0/64);
                local.Contrast+=(y<5?-1:1)*a.T[i]/480;
                local.Mass+=a.M[i];
                if(y<5)local.Low+=a.M[i];
                if(map!=null&&z==3)
                    map.WriteLine($"{N.Policy.Name},{step+1},{12*r+x},{y},{a.T[i]:G9},{a.M[i]:G9},{u:G9},{v:G9},{gy:G9},{dv:G6},{a.T[i]-b.T[j]:G6},{a.M[i]-b.M[j]:G6},{gy-refGy:G6}");
            }
            if(z==7&&y==9)
            {
                var otherState=reference.LocalState[r];
                local.MaxM=Max(local.MaxM,Abs(local.Mass-otherState.Mass));
                local.MaxK=Max(local.MaxK,Abs(local.Heat-otherState.Heat)/18090);
                local.MaxContrast=Max(local.MaxContrast,Abs(local.Contrast-otherState.Contrast));
                if(local.Arrival==0 && local.Mass>=.1) local.Arrival=step+1;
            }
        }
        DivMean/=960*N.Rooms;
        if(Arrival==0 && LocalState[1].Mass>=.1) Arrival=step+1;
        if(Lower==0 && LocalState[1].Low>=.1) Lower=step+1;
        Total.Include(this,reference,step);
        Part.Include(this,reference,step);
        return digest;
    }
}
