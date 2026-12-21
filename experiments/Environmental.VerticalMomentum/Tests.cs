sealed partial class Slice
{
    public void MomentumTest()
    {
        // Uniform internal face flow. The upwind derivative equals donor transfer
        // minus the receiver value times volume inflow in each interior cell.
        u[0]=2;u[Z]=5;u[2*Z]=1;w[0]=-1;w[Z]=3;w[2*Z]=2;
        Momentum(0,Z,.25);Momentum(Z,2*Z,.25);
        if(du[Z]!=-.75||dw[Z]!=-1||du[2*Z]!=1||dw[2*Z]!=.25)
            throw new InvalidDataException("advective derivative");
    }
}
static partial class Program
{
    static void Require(bool pass,string msg){if(!pass)throw new InvalidDataException(msg);}
    static double Gap(double[] a,double[] b)=>a.Zip(b,(p,q)=>Abs(p-q)).Max();
    static double Gap(Frame a,Frame b)=>new[]{Gap(a.U,b.U),Gap(a.W,b.W),Gap(a.T,b.T),
        Gap(a.Ground,b.Ground),Gap(a.P,b.P),Abs(a.Time-b.Time)}.Max();
    static void Projection()
    {
        var s=new Slice(new("small",Dx:750,Dz:300,Width:6000),true,true);
        int n=s.N,k=s.Z;
        var a=new double[n];var b=new double[n];var f=new double[n];var g=new double[n];
        // Exact closed circulation on a four-cell loop, plus a manufactured gradient.
        a[7]=1;a[8]=-1;b[7]=-s.Dz/s.Dx;b[7+k]=s.Dz/s.Dx;
        var p=Enumerable.Range(0,n).Select(i=>137*Cos(.32*i*i)).ToArray();
        var mat=new double[n,n+1];
        for(int i=0;i<n;i++)
        {
            if(i+k<n)Edge(i,i+k,s.Dx,f,a);
            if(i%k<k-1)Edge(i,i+1,s.Dz,g,b);
        }
        void Edge(int i,int j,double h,double[] v,double[] exact)
        {
            v[i]=exact[i]+(p[j]-p[i])/h;
            mat[i,i]+=1/(h*h);mat[j,j]+=1/(h*h);mat[i,j]-=1/(h*h);mat[j,i]-=1/(h*h);
            mat[i,n]-=v[i]/h;mat[j,n]+=v[i]/h;
        }
        // Dense Gauss-Jordan, partial pivoting, first cell gauge.
        for(int i=0;i<=n;i++)mat[0,i]=i==0?1:0;
        for(int i=0;i<n;i++)
        {
            int pivot=i;
            for(int j=i+1;j<n;j++)if(Abs(mat[j,i])>Abs(mat[pivot,i]))pivot=j;
            for(int j=0;j<=n;j++)(mat[i,j],mat[pivot,j])=(mat[pivot,j],mat[i,j]);
            double d=mat[i,i];
            for(int j=0;j<=n;j++)mat[i,j]/=d;
            for(int r=0;r<n;r++)if(r!=i)
            {
                double c=mat[r,i];
                for(int j=0;j<=n;j++)mat[r,j]-=c*mat[i,j];
            }
        }
        double[] x=[..f],y=[..g];
        for(int i=0;i<n;i++)
        {
            if(i+k<n)x[i]+=(mat[i,n]-mat[i+k,n])/s.Dx;
            if(i%k<k-1)y[i]+=(mat[i,n]-mat[i+1,n])/s.Dz;
        }
        double before=Enumerable.Range(0,n).Max(i=>Abs(s.Div(f,g,i)));
        s.Project(f,g);
        double exact=Max(Gap(a,f),Gap(b,g)),dense=Max(Gap(x,f),Gap(y,g));
        double after=Enumerable.Range(0,n).Max(i=>Abs(s.Div(f,g,i)));
        s.Project(a,b);
        double preserve=Max(Abs(a[7]-1),Max(Gap(a,f),Gap(b,g)));
        Console.WriteLine($"projection initial={before} final={after} pressure={s.WorstPressure} analytic={exact} dense={dense} preserve={preserve}");
        Require(before>.0001&&Max(Max(exact,dense),preserve)<1e-9&&after<1e-12,"projection");
    }
    static void Test()
    {
        Projection();
        Plane plane=new();
        plane.Add(2,-3,0);plane.Add(-2,-1,0);
        Require(plane.GrossHeat==8*Slice.Rho*Slice.Cp&&plane.NetHeat==-4*Slice.Rho*Slice.Cp,"signed donors");
        new Slice(new("test"),true).MomentumTest();
        double[] t=[3,7],d=[0,0];
        Slice.Move(t,d,0,1,-.25);
        Require(d[0]==1.75&&d[1]==-1.75,"donor");
        foreach(bool c in new[]{false,true})
        {
            Case pulse=new("pulse");
            foreach(Case rest in new[]{pulse with{Flux=0,Slope=0},pulse with{Flux=0},
                    pulse with{Kind="uniform"},pulse with{Lift=false}})
            {
                Slice still=new(rest,c,true);
                double speed=0;
                while(still.Time<1800)
                {
                    still.Step(6);
                    speed=Max(speed,Max(still.W.Max(Abs),still.U.Max(Abs)));
                }
                Console.WriteLine($"vertical={c} {rest.Kind} lift={rest.Lift} flux={rest.Flux} slope={rest.Slope} speed={speed} heat={still.HeatError}");
                Require(speed<1e-8,"rest");
            }
            foreach(int sign in new[]{1,-1})
            {
                Slice spot=new(pulse with{Flux=0},c,true);
                int i=(spot.X/2)*spot.Z+1;spot.T[i]+=sign*.1;spot.ResetBudget();spot.Step(6);
                Require(spot.W[i]*sign>0,"buoyancy sign");
                Console.WriteLine($"perturbation={sign*.1} W={spot.W[i]}");
            }
            Case coast=pulse with{Kind="coast",Flux=80};
            var l=new Slice(coast,c,true);var r=new Slice(coast with{Mirror=true},c,true);
            l.Advance(600);r.Advance(600);
            double err=0;
            for(int i=0;i<l.N;i++)
            {
                int j=(l.X-1-i/l.Z)*l.Z+i%l.Z;
                err=Max(err,Max(Abs(l.T[i]-r.T[j]),Abs(l.W[i]-r.W[j])));
                if(l.East(i))err=Max(err,Abs(l.U[i]+r.U[j-l.Z]));
            }
            Require(err<1e-8,"reflection");
            Frame saved=l.Publish(),copy=l.Publish();
            var restart=new Slice(coast,c,true);restart.Load(saved);
            l.Advance(1200);restart.Advance(1200);
            Require(Gap(l.Publish(),restart.Publish())==0&&Gap(saved,copy)==0,"restart");
            foreach(long origin in new[]{1L<<32,-(1L<<32)})
            {
                var moved=new Slice(coast with{Origin=origin,Extent=48000},c);
                moved.Advance(1200);
                Require(Gap(l.Publish(),moved.Publish())==0&&moved.Publish().Read(moved.S,origin+300,150)==l.Publish().Read(coast,300,150),"translation");
            }
            Console.WriteLine($"reflection {err} exact cold restart, history, translated and unobserved equality");
        }
        Console.WriteLine("PASS");
    }
}
