using static System.Math;
namespace ThroughFlow;

sealed class Csv(string root):IDisposable
{
    readonly Dictionary<string,StreamWriter> files=[];
    public void Write(string name,string header,params object[] fields)
    {
        if(!files.TryGetValue(name,out var writer))
        {
            writer=new StreamWriter(Path.Combine(root,name+".csv"));
            writer.WriteLine(header);
            files.Add(name,writer);
        }
        writer.WriteLine(string.Join(",",fields));
    }
    public void Dispose()
    {
        foreach(var f in files.Values)f.Dispose();
    }
}

sealed class Audit(Csv csv,Case c)
{
    const double Dt=Case.Dt;
    readonly World? control=c.Force>0 ? new(new Case("line8",8)) :
        c.Name is "one" or "four" or "ports" or "points" or "copies" ? new(new Case("line16",16)) : null;
    readonly double[] firstRoom=Enumerable.Repeat(-1d,c.Rooms).ToArray();
    readonly double[] peakRoom=new double[c.Rooms];
    readonly double[] peakCell=new double[c.Rooms];
    readonly Local[] local=Enumerable.Range(0,c.Rooms).Select(_=>new Local()).ToArray();
    Rate[] rates=[];
    int formation, transport, zero, first=-1, peakIterations;
    double m1,m2,div,net,cfl,error,settled,change,speedError,pressureError,initialError,steadyChange;
    long work;
    sealed class Rate
    {
        public double Plus,Minus,Out,Back,Forward,Reverse;
        public int Count;
    }
    sealed class Local
    {
        public double Pressure,Residual,Speed,Tracer,Stock;
        public int Arrival=-1;
    }

    void Compare(World w,int t)
    {
        if(control==null)return;
        control.Project(t,false);
        control.Transport(t==0);
        if(c.Force==0)
        {
            w.Check(w.P.AsSpan().SequenceEqual(control.P)&&w.U.AsSpan().SequenceEqual(control.U)
                &&w.Output==control.Output&&w.Input==control.Input,"matched pressure and flux");
            foreach(var r in w.Rooms)
            for(int j=0;j<r.Size;j++)
            {
                int i=r.Start+j;
                w.Check(r.Dye[j]==control.Rooms[i/64].Dye[i%64],"matched inventory");
            }
            return;
        }
        if(t<0)return;
        w.Check(w.Input==control.Input,"paired injection");
        for(int k=0;k<local.Length;k++)
        {
            var l=local[k];
            var r=w.Rooms[k];
            var b=control.Rooms[k];
            l.Stock=Max(l.Stock,Abs(r.Stock-b.Stock));
            for(int j=0;j<r.Size;j++)
            {
                l.Pressure=Max(l.Pressure,Abs(r.Pressure[j]-b.Pressure[j]));
                l.Residual=Max(l.Residual,Abs(w.Initial[r.Start+j]));
                l.Tracer=Max(l.Tracer,Abs(r.Dye[j]-b.Dye[j]));
            }
            if(l.Arrival<0&&l.Tracer>1e-7)l.Arrival=t;
        }
        for(int j=0;j<w.Faces.Length;j++)
        {
            var f=w.Faces[j];
            double u=Abs(w.U[j]-control.U[j]);
            if(f.A>=0)local[f.A/64].Speed=Max(local[f.A/64].Speed,u);
            if(f.B>=0)local[f.B/64].Speed=Max(local[f.B/64].Speed,u);
        }
    }

    public void Step(World w,int t)
    {
        Compare(w,t);
        if(t==-Case.Formation&&c.Aperture>0)initialError=w.DirectError();
        div=Max(div,w.Divergence);
        net=Max(net,w.Balance);
        cfl=Max(cfl,w.Courant);
        error=Max(error,w.Error);
        peakIterations=Max(peakIterations,w.Iterations);
        if(t<0)formation+=w.Iterations;
        else
        {
            transport+=w.Iterations;
            if(w.Iterations==0)zero++;
            work+=w.N*(long)w.Iterations;
            m1+=t*Dt*w.Exit;
            m2+=Pow(t*Dt,2)*w.Exit;
            if(first<0&&w.Output>=.001*w.Input)first=t;
        }
        if(t==-1)change=w.Change;
        if(t>=0)steadyChange=Max(steadyChange,w.Change);
        if(t==-1||t>=0)Flows(w,t);
        if(t>=0)
        {
            for(int i=0;i<c.Rooms;i++)
            {
                var r=w.Rooms[i];
                double mean=r.Stock/(r.Size*w.Volume);
                if(firstRoom[i]<0&&r.Stock>=.001*w.Input)firstRoom[i]=t*Dt;
                peakRoom[i]=Max(peakRoom[i],mean);
                double peak=r.Dye.Max();
                peakCell[i]=Max(peakCell[i],peak);
                if(t%10==0||t==c.Duration-1)
                    csv.Write("profile","case,tick,room,mean,peak,stock",c.Name,t,i,mean,peak,r.Stock);
            }
        }
        if(t<0&&t%16==0||t==-1||t>=0&&(t%5==0||t==c.Duration-1||w.Iterations>0))
            csv.Write("history","case,tick,stage,iterations,maxDu,div,exitPulse,cumulative,held",
                c.Name,t,w.Stage,w.Iterations,w.Change,w.Divergence,w.Exit,w.Output,w.Rooms.Sum(r=>r.Stock));
        if(t==c.Duration-1)Finish(w);
    }

    void Flows(World w,int t)
    {
        if(t==-1||c.Stage(t)!=c.Stage(t-1)||t==0)
            rates=Enumerable.Range(0,w.Links.Length+2).Select(_=>new Rate()).ToArray();
        double low=double.PositiveInfinity,high=double.NegativeInfinity,transverse=0;
        foreach(var r in rates)r.Plus=r.Minus=0;
        for(int j=0;j<w.Faces.Length;j++)
        {
            var e=w.Faces[j];
            double u=w.U[j];
            if(e.Axis==0){low=Min(low,u);high=Max(high,u);}
            else transverse=Max(transverse,Abs(u));
            if(t==-1)speedError=Max(speedError,Abs(u-(e.Axis==0?c.Speed:0)));
            if(e.Port<0&&!e.Boundary)continue;
            var r=rates[e.A<0?0:e.B<0?1:e.Port+2];
            int donor=u>=0?e.A:e.B;
            double mass=Abs(u)*Dt*w.Area*(donor<0?t==0&&donor==-1?1:0:w.Dye[donor]);
            if(u>=0){r.Plus+=u*w.Area;r.Out+=mass;}
            else {r.Minus-=u*w.Area;r.Back+=mass;}
        }
        foreach(var r in rates)
        {
            r.Count++;
            r.Forward+=r.Plus*Dt;
            r.Reverse+=r.Minus*Dt;
        }
        if(t==-1)
        {
            settled=rates[1].Plus-rates[1].Minus;
            w.Check(settled>0,"through-flow");
            if(c.Routes==""&&c.Aperture==0)
                for(int i=0;i<w.N;i++)
                    pressureError=Max(pressureError,Abs(w.P[i]-(c.Head-c.Speed*c.H*(i/w.Rooms[0].Plane+.5))));
        }
        if(t>=0&&t!=c.Duration-1&&c.Stage(t+1)==w.Stage)return;
        int stage=t==-1?-1:w.Stage;
        for(int j=0;j<rates.Length;j++)
        {
            var r=rates[j];
            int count=j<2?w.Rooms[0].Plane:w.Links[j-2].Count;
            if(count==0)w.Check(r.Forward+r.Reverse+r.Out+r.Back==0,"closed transfer");
            if(j==3&&stage is 2 or 3)w.Check(Abs(r.Plus-r.Minus)<=1e-7,"dead-end net");
            else if(j<2||c.Routes!=""&&count>0)
                w.Check((stage>=3?-1:1)*(r.Plus-r.Minus)>0,"flow direction");
            csv.Write("ports","case,stage,port,area,seconds,endGross,endNet,forwardVolume,reverseVolume,forwardDye,reverseDye",
                c.Name,stage,j,count*w.Area,r.Count*Dt,r.Plus+r.Minus,r.Plus-r.Minus,r.Forward,r.Reverse,r.Out,r.Back);
        }
        csv.Write("velocity","case,stage,minX,maxX,maxAbsTransverse,inletNet,outletNet",
            c.Name,stage,low,high,transverse,rates[0].Plus-rates[0].Minus,rates[1].Plus-rates[1].Minus);
    }

    void Finish(World w)
    {
        double mean=m1/w.Output,sd=Sqrt(Max(0,m2/w.Output-mean*mean));
        w.Check(first>=0&&double.IsFinite(sd),"discharge");
        if(c.Routes==""&&c.Aperture==0&&c.Force==0)
        {
            int n=c.Planes*c.Rooms;
            double courant=c.Speed*Dt/c.H;
            double target=n*Dt/courant;
            double spread=Sqrt(n*(1-courant))*Dt/courant;
            // Probability of n successful cell exits by tick k. Accumulate
            // negative-binomial mass directly, independently of field updates.
            double prob=Pow(courant,n),sum=prob;
            int k=n;
            while(sum<.001&&k<c.Duration)
            {
                prob*=(1-courant)*k/(k+1-n);
                sum+=prob;
                k++;
            }
            w.Check(speedError<1e-7&&pressureError<1e-7&&Abs(target-mean)<=.001&&Abs(spread-sd)<=.001
                &&w.Output>=w.Input*.999999&&first==k,"plug");
            csv.Write("plug","case,speedError,pressureError,meanExpected,sdExpected,meanError,sdError",
                c.Name,speedError,pressureError,target,spread,mean-target,sd-spread);
        }
        csv.Write("results","case,owners,cells,volume,ports,faces,steps,formationIterations,transportIterations,zeroSteps,maxIterations,correctionCells,settledChange,settledRate,input,output,remaining,first,mean,sd,div,imbalance,courant,ledger,directError,backing,maxPostChange",
            c.Name,c.Rooms,w.N,w.N*w.Volume,w.Links.Length,w.Faces.Length,c.Duration,formation,transport,zero,
            peakIterations,work,change,settled,w.Input,w.Output,w.Rooms.Sum(r=>r.Stock),first*Dt,mean,sd,div,net,cfl,error,initialError,w.Payload,steadyChange);
        for(int i=0;i<c.Rooms;i++)
        {
            csv.Write("arrival","case,room,first,meanPeak,cellPeak",c.Name,i,firstRoom[i],peakRoom[i],peakCell[i]);
            if(c.Force==0)continue;
            var l=local[i];
            csv.Write("local","case,room,offsetM,correctionCells,peakRhsDefect,pressureDelta,speedDelta,concentrationDelta,stockDelta,firstDifference",
                c.Name,i,(i-2)*2,transport*w.Rooms[i].Size,l.Residual,l.Pressure,l.Speed,l.Tracer,l.Stock,l.Arrival<0?-1:l.Arrival*Dt);
        }
    }
}
