static partial class Program
{
    // One prescribed trace per grid. Exact cycle integral of the continuous
    // velocity multiplier is zero. Use differences at shared vertices so
    // divergence cancels even at the four walls.
    static void Manufactured(string dir)
    {
        using var output=File.CreateText(dir+"/manufactured.csv");
        output.WriteLine("test,method,n,dtOverH,steps,seconds,cellCount,initialSum,massError,min,max,overshoot,L1,L2,Linf,peakLoss,centroidDrift,varianceChange,effectiveK,shapeIoU,aboveChange,planeFlux,residual,netVolume,grossVolume,ms,bytes,logical,proposals,limited,blocked");
        foreach(int method in new[]{0,1,2})
        {
            foreach(int n in new[]{32,64})
            foreach(string id in new[]{"Disk2","Disk8","Bell2"})
            {
                int period=id=="Disk8"?8:2;
                int steps=period*n*5/2;
                var a=new Slice(new(id,Width:1200,Lid:1200,Dx:1200d/n,Dz:1200d/n,Slope:0,Method:method),false,true);
                double Psi(int x,int z)=>x==0||z==0||x==n||z==n?0:Pow(Sin(PI*x/n)*Sin(PI*z/n),2)/PI;
                double[] u=new double[a.N],w=new double[a.N];
                for(int i=0;i<a.N;i++)
                {
                    int x=i/n,z=i%n;
                    double r=Sqrt(Pow((x+.5)/n-.5,2)+Pow((z+.5)/n-.75,2))/.15;
                    a.T[i]=r>=1?0:id=="Bell2"?.5*(1+Cos(PI*r)):1;
                    u[i]=-n*(Psi(x+1,z+1)-Psi(x+1,z));
                    w[i]= n*(Psi(x+1,z+1)-Psi(x,z+1));
                }
                Trial(a,id,steps,.4,null,j=>{
                    double f=Cos(PI*(j+.5)/steps);
                    for(int i=0;i<a.N;i++){a.U[i]=u[i]*f;a.W[i]=w[i]*f;}
                });
            }
            foreach(int n in new[]{64,128})
            foreach(double c in new[]{.2,.4})
            foreach(string id in new[]{"Uniform","Rest","Ramp","Opposed","Smooth","Signed","Slab","Spike","Reverse"})
            {
                double h=1200d/n;
                bool strat=id is "Rest" or "Ramp" or "Opposed";
                var a=new Slice(new(id,Dx:h,Dz:h,Width:(int)(8*h),Lid:1200,Slope:strat?3:0,Method:method),false,true);
                // Use an even integral width at both resolutions.
                int steps=id=="Opposed"?1:id=="Ramp"?n/16:(int)(.125*n/c);
                double Speed(int x)=>(x%2==0?1:-1)*(id=="Reverse"?-1:id=="Rest"?0:1);
                double Initial(double z)=>id switch{
                    "Uniform"=>1,"Rest" or "Ramp" or "Opposed"=>.003*z,
                    "Spike"=>Abs(z-600)<h?1:0,
                    "Slab" or "Reverse"=>Abs(z-600)<75?1:0,
                    _=>Abs(z-600)>=150?0:.5*(1+Cos(PI*(z-600)/150))*(id=="Signed"?Sign(z-600):1)};
                var exact=new double[a.N];
                for(int i=0;i<a.N;i++)
                {
                    int z=i%n,x=i/n;
                    double p=(z+.5)*h,v=Speed(x);
                    a.T[i]=Initial(p);
                    if(a.Up(i))a.W[i]=v;
                    if(x%2==0)a.U[i]=z==0?-v:z==n-1?v:0;
                    double src=p-steps*h*c*v;
                    // Exclude any possible contact with turning corners on a linear ramp.
                    exact[i]=strat&&v!=0&&(z<4*steps+1||z>=n-4*steps-1)?double.NaN:Initial(src);
                }
                Trial(a,id,steps,c,exact,null);
            }
            Integrity(method);
        }
        Console.WriteLine("PASS standalone scalar replay and manufactured controls and observation, held frame, restart, retry, equilibrium");
        void Trial(Slice a,string id,int steps,double c,double[]? exact,Action<int>? velocity)
        {
            double[] start=[..a.T];
            exact??=start;
            double dt=c*a.Dz;
            double Above(double[] t)=>t.Where((_,i)=>i%a.Z>=a.Z/2).Sum();
            long alloc=GC.GetAllocatedBytesForCurrentThread(),stamp=GetTimestamp();
            double low=start.Min(),high=start.Max();
            for(int j=0;j<steps;j++)
            {
                velocity?.Invoke(j);
                a.Prescribed(dt);
                for(int i=0;i<a.N;i++){low=Min(low,a.T[i]);high=Max(high,a.T[i]);}
            }
            double ms=GetElapsedTime(stamp).TotalMilliseconds;
            alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
            // Replay the same motion without Slice state or pressure. Keep the historical clock clean.
            var support=SectionGrid.Flat(a.X,a.Z,a.Dx,a.Dz);
            var field=new Scalar(support,start,(Scheme)a.S.Method,a.S.Method==1?a.S.Slope*.001:null);
            for(int j=0;j<steps;j++)
            {
                velocity?.Invoke(j);
                field.Advance(new Movement(support,a.U,a.W,dt));
            }
            Require(System.Runtime.InteropServices.MemoryMarshal.AsBytes(field.Values).SequenceEqual(
                System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.T.AsSpan())),id+" standalone scalar");
            double err=a.T.Sum()-start.Sum(),over=Max(high-start.Max(),start.Min()-low);
            double[] errors=a.T.Zip(exact,(q,e)=>Abs(q-e)).Where(double.IsFinite).ToArray();
            Require(errors.Length>0,id+" support");
            double l1=errors.Average(),l2=Sqrt(errors.Average(q=>q*q)),max=errors.Max();
            double area=a.Dx*a.Dz,above=(Above(a.T)-Above(start))*area;
            double flux=(a.Lower.NetHeat+a.C600)/(Slice.Rho*Slice.Cp);
            double Weight(double[] v,Func<int,double> f)=>v.Select((q,i)=>Abs(q)*f(i)).Sum()/v.Sum(Abs);
            double X(int i)=>(i/a.Z+.5)*a.Dx;
            double Z(int i)=>(i%a.Z+.5)*a.Dz;
            double Variance(double[] v)=>Weight(v,i=>Pow(X(i)-WeightCachedX(v),2)+Pow(Z(i)-WeightCachedZ(v),2));
            var centers=new Dictionary<double[],(double x,double z)>();
            foreach(var v in new[]{start,a.T})centers[v]=(Weight(v,X),Weight(v,Z));
            double WeightCachedX(double[] v)=>centers[v].x;
            double WeightCachedZ(double[] v)=>centers[v].z;
            double shift=Sqrt(Pow(centers[start].x-centers[a.T].x,2)+Pow(centers[start].z-centers[a.T].z,2));
            double variance=Variance(a.T)-Variance(start);
            double? k=null;
            if(id=="Spike")
            {
                double Spread(double[] v,double distance)=>Weight(v,i=>Pow(Z(i)-600-(i/a.Z%2==0?distance:-distance),2));
                k=(Spread(a.T,dt*steps)-Spread(start,0))/(2*dt*steps);
                if(a.S.Method==0)Require(Abs(k.Value-a.Dz*(1-c)/2)<1e-8,"variance law");
            }
            double? shape=null;
            if(id.StartsWith("Disk"))
            {
                var pairs=start.Zip(a.T);
                shape=(double)pairs.Count(p=>p.First>=.5&&p.Second>=.5)/pairs.Count(p=>p.First>=.5||p.Second>=.5);
            }
            output.WriteLine($"{id},{a.S.Method},{a.Z},{c},{steps},{steps*dt},{a.N},{start.Sum()},{err},{low},{high},{over},{l1},{l2},{max},{start.Max()-a.T.Max()},{shift},{variance},{k},{shape},{above},{flux},{above-flux},{a.Lower.Net},{a.Lower.Rise+a.Lower.Sink},{ms},{alloc},{a.Logical},{a.Proposals},{a.Limited},{a.Blocked}");
            Require(Abs(err)<=1e-9*Max(1,start.Sum(Abs))&&over<=1e-10&&Abs(above-flux)<1e-5&&a.T.All(double.IsFinite),id+" conservation");
            if(id is "Rest" or "Uniform" or "Ramp" or "Opposed")Require(max<=1e-10,id+" displacement "+max);
        }
    }
    static void Integrity(int method)
    {
        Case p=new("integrity",Mode:3,Method:method);
        var rest=new Slice(p with{Flux=0},true,true);
        rest.Advance(1800);Require(rest.KE==0&&rest.HeatError==0,"rest");
        var a=new Slice(p,true,true);a.Advance(900);
        var saved=a.Publish();var copy=a.Publish();
        var restored=new Slice(p,true,true);restored.Load(saved);
        var plain=new Slice(p,true);
        a.Advance(2700);plain.Advance(2700);restored.Advance(2700);
        Require(Gap(saved,copy)==0&&Gap(a.Publish(),restored.Publish())==0&&Gap(a.Publish(),plain.Publish())==0,"restart");
        Slice Retry(double dt)
        {
            var s=new Slice(p with{Dt=dt},true,true);
            s.U[3*s.Z]=30;s.U[3*s.Z+1]=-30;s.ResetBudget();s.Step(dt);
            return s;
        }
        var trial=Retry(36);var direct=Retry(trial.Time);
        Require(trial.Retries>0&&trial.Work.Equals(direct.Work)&&trial.C600==direct.C600&&Gap(trial.Publish(),direct.Publish())==0,"retry");
    }
}
