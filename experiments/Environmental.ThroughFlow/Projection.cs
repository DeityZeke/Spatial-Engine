using static System.Math;
namespace ThroughFlow;

sealed partial class World
{
    const double Dt=Case.Dt;
    // Shared scratch indexed by contiguous local cell ranges.
    public double[] P=[], Initial=[], Flow=[], Dye=[];
    double[] rhs=[], diag=[], residual=[], direction=[], product=[], outgoing=[], delta=[];
    int[] owner=[];
    public int Iterations;
    public long SolveTime;
    public double Change, Divergence, Balance, Courant, Error, Input, Output, Enter, Exit;

    void Init()
    {
        P=new double[N]; Initial=new double[N]; Flow=new double[N]; Dye=new double[N];
        rhs=new double[N]; diag=new double[N]; residual=new double[N]; direction=new double[N];
        product=new double[N]; outgoing=new double[N]; delta=new double[N];
        owner=new int[N];
        for(int i=0;i<Rooms.Length;i++)Array.Fill(owner,i,Rooms[i].Start,Rooms[i].Size);
    }

    public long Payload=>N*(13L*8+4)+Faces.Length*28L+Links.Length*16L;

    // (1+dt) u' = u + dt f + dt grad_drop(p). Boundary distance h/2.
    public void Project(int tick,bool audit,bool phases=false)
    {
        Array.Clear(rhs);
        double kick=tick is >=1 and <=10 ? 1 : 0;
        foreach(var r in Rooms)r.Pressure.CopyTo(P,r.Start);
        for(int j=0;j<Faces.Length;j++)
        {
            var e=Faces[j];
            double drive=C.H*(U[j]/Dt+kick*e.Patch);
            if(e.A>=0)rhs[e.A]+=e.B<0 ? 2*Right-drive : -drive;
            if(e.B>=0)rhs[e.B]+=e.A<0 ? 2*Left+drive : drive;
        }
        long start=phases?System.Diagnostics.Stopwatch.GetTimestamp():0;
        Solve(audit);
        if(phases)SolveTime+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        foreach(var r in Rooms)Array.Copy(P,r.Start,r.Pressure,0,r.Size);
        Change=0;
        Array.Clear(Flow);
        Array.Clear(outgoing);
        foreach(var r in Rooms)r.Net=0;
        for(int j=0;j<Faces.Length;j++)
        {
            var e=Faces[j];
            double dp=(e.A<0?Left:P[e.A])-(e.B<0?Right:P[e.B]);
            double u=(U[j]+Dt*(kick*e.Patch+e.W*dp/C.H))/(1+Dt);
            Change=Max(Change,Abs(u-U[j]));
            U[j]=u;
            if(e.A>=0)
            {
                Flow[e.A]-=u;
                outgoing[e.A]+=Max(0,u);
                if(e.Port>=0||e.B<0)Rooms[owner[e.A]].Net-=u*Area;
            }
            if(e.B>=0)
            {
                Flow[e.B]+=u;
                outgoing[e.B]+=Max(0,-u);
                if(e.Port>=0||e.A<0)Rooms[owner[e.B]].Net+=u*Area;
            }
        }
        Divergence=Courant=Balance=0;
        for(int i=0;i<N;i++)
        {
            Divergence=Max(Divergence,Abs(Flow[i])/C.H);
            Courant=Max(Courant,Dt*outgoing[i]/C.H);
        }
        foreach(var r in Rooms)Balance=Max(Balance,Abs(r.Net));
        Check(Change<double.PositiveInfinity&&Divergence<=1e-7&&Balance<=1e-7&&Courant<=.9,"projection");
    }

    void Multiply(double[] v)
    {
        for(int i=0;i<N;i++)product[i]=diag[i]*v[i];
        foreach(var e in Faces)
        {
            if(e.Boundary)continue;
            product[e.A]-=v[e.B];
            product[e.B]-=v[e.A];
        }
    }

    void Solve(bool audit)
    {
        Iterations=0;
        // Recompute the true residual at entry and before accepting a recursive stop.
        for(;;)
        {
            Multiply(P);
            double peak=0;
            for(int i=0;i<N;i++)
            {
                residual[i]=rhs[i]-product[i];
                peak=Max(peak,Abs(residual[i]));
            }
            if(audit&&Iterations==0)residual.CopyTo(Initial,0);
            if(peak<=1e-11)return;
            double last=0;
            while(peak>1e-11)
            {
                Check(++Iterations<=2048,"pressure limit");
                double dot=0;
                for(int i=0;i<N;i++)dot+=residual[i]*residual[i]/diag[i];
                double beta=last==0?0:dot/last;
                for(int i=0;i<N;i++)direction[i]=residual[i]/diag[i]+beta*direction[i];
                last=dot;
                Multiply(direction);
                double denom=0;
                for(int i=0;i<N;i++)denom+=direction[i]*product[i];
                Check(denom>0,"singular system");
                double step=dot/denom;
                peak=0;
                for(int i=0;i<N;i++)
                {
                    P[i]+=step*direction[i];
                    residual[i]-=step*product[i];
                    peak=Max(peak,Abs(residual[i]));
                }
            }
        }
    }

    public void Transport(bool pulse)
    {
        Array.Clear(delta);
        foreach(var r in Rooms)
        {
            r.Exchange=0;
            r.Dye.CopyTo(Dye,r.Start);
        }
        Enter=Exit=0;
        for(int j=0;j<Faces.Length;j++)
        {
            var e=Faces[j];
            int donor=U[j]>=0?e.A:e.B;
            double mass=Dt*Area*U[j]*(donor>=0?Dye[donor]:pulse&&donor==-1?1:0);
            if(e.A>=0)delta[e.A]-=mass;
            else if(mass>0)Enter+=mass;
            else Exit-=mass;
            if(e.B>=0)delta[e.B]+=mass;
            else Exit+=mass;
            if(e.Port>=0||e.Boundary)
            {
                if(e.A>=0)Rooms[owner[e.A]].Exchange-=mass;
                if(e.B>=0)Rooms[owner[e.B]].Exchange+=mass;
            }
        }
        Input+=Enter;
        Output+=Exit;
        double total=0;
        Error=0;
        foreach(var r in Rooms)
        {
            double sum=0;
            for(int i=0;i<r.Size;i++)
            {
                double c=r.Dye[i]+=delta[r.Start+i]/Volume;
                Check(c>=-1e-10&&c<=1+1e-7,"tracer bounds");
                sum+=c;
            }
            double next=sum*Volume;
            Error=Max(Error,Abs(next-r.Stock-r.Exchange));
            total+=r.Stock=next;
        }
        Error=Max(Error,Abs(total+Output-Input));
        Check(Error<=1e-9*Max(1,Input),"ledger");
    }

    public void Check(bool ok,string test)
    {
        if(!ok)throw new InvalidDataException($"{C.Name} stage {Stage} {test} div {Divergence} net {Balance} CFL {Courant} ledger {Error}");
    }

    // Separate dense assembly, signed face sources at rest, Gaussian elimination.
    public double DirectError()
    {
        Check(N<=256,"dense reference size");
        var a=new double[N,N+1];
        foreach(var e in Faces)
        {
            if(e.Boundary)
            {
                int i=Max(e.A,e.B);
                a[i,i]+=2;
                a[i,N]+=2*(e.A<0?Left:Right);
            }
            else
            {
                a[e.A,e.A]++;
                a[e.B,e.B]++;
                a[e.A,e.B]--;
                a[e.B,e.A]--;
            }
        }
        for(int i=0;i<N;i++)
        for(int j=i+1;j<N;j++)
        {
            double factor=a[j,i]/a[i,i];
            for(int k=i;k<=N;k++)a[j,k]-=factor*a[i,k];
        }
        double err=0;
        for(int i=N-1;i>=0;i--)
        {
            for(int k=i+1;k<N;k++)a[i,N]-=a[i,k]*a[k,N];
            a[i,N]/=a[i,i];
            err=Max(err,Abs(a[i,N]-P[i]));
        }
        Check(err<=1e-7,"direct reference");
        return err;
    }
}
