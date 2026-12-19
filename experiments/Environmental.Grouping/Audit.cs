using static System.Math;
namespace Rooms;
static partial class Lab
{
    static bool Same(Zone a,Zone b)
    {
        static bool Bits(double x,double y)=>BitConverter.DoubleToInt64Bits(x)==BitConverter.DoubleToInt64Bits(y);
        foreach(int i in a.Cells)
            if(!Bits(a.T[i],b.T[i])||!Bits(a.M[i],b.M[i])||!Bits(a.P[i],b.P[i])||
               !Bits(a.U[i],b.U[i])||!Bits(a.V[i],b.V[i])||!Bits(a.W[i],b.W[i]))return false;
        return true;
    }
    static void EditCheck(World w,Edit[] edits)
    {
        if(edits.Length==0&&w.Plans>0)return;
        var old=(Zone[])w.Rooms.Clone();
        var velocities=old.Select(z=>(double[])z.U.Clone()).ToArray();
        static ulong Fingerprint(Zone z)
        {
            ulong h=1;
            foreach(int i in z.Cells)
            {
                h=unchecked(h*31+BitConverter.DoubleToUInt64Bits(z.T[i]));
                h=unchecked(h*31+BitConverter.DoubleToUInt64Bits(z.M[i]));
                h=unchecked(h*31+BitConverter.DoubleToUInt64Bits(z.V[i]));
                h=unchecked(h*31+BitConverter.DoubleToUInt64Bits(z.W[i]));
            }
            return h;
        }
        var fingerprints=old.Select(Fingerprint).ToArray();
        w.Prepare(edits);
        Assert(Oracle(w.Graph).AsSpan().SequenceEqual(w.Graph.Label),"wrong schedule");
        for(int j=0;j<old.Length;j++)
        {
            Zone z=w.Rooms[j];
            Assert(z==old[j]&&Fingerprint(z)==fingerprints[j],"destructive transition");
            int mask=0;
            foreach(var edge in w.Edges)if(edge.L==j)mask|=edge.Mask(edge.Count/16);
            for(int k=0;k<8;k++)
            for(int y=0;y<10;y++)
            for(int x=0;x<12;x++)
            {
                int i=z.At(x,y,k);
                bool wall=x==11&&(y>=8||(mask&(1<<k))==0);
                Assert(z.U[i]==(wall?0:velocities[j][i]),"normal transition");
            }
        }
    }

    readonly record struct Sample(double Heat,double Contrast,double Smoke,double Low);
    sealed class Ledger(int count)
    {
        readonly double[] heat=new double[count],mass=new double[count],rate=new double[count];
        double supplied,marked;
        public double HeatError,MassError,Imbalance;
        public readonly Sample[] Data=new Sample[count];
        public void Check(World w,Forcing f)
        {
            Array.Clear(rate);
            heat[f.Source]+=f.Heat*.1;mass[f.Source]+=f.Smoke*.1;
            supplied+=f.Heat*.1;marked+=f.Smoke*.1;
            foreach(var d in w.Edges)
            {
                var e=d.Flux;
                if(d.Count==0)Assert(e.Equals(default(Exchange)),"sealed flow");
                heat[d.L]-=e.Energy;heat[d.R]+=e.Energy;
                mass[d.L]-=e.Mass;mass[d.R]+=e.Mass;
                rate[d.L]+=(e.Forward-e.Back)*10;rate[d.R]-=(e.Forward-e.Back)*10;
            }
            double total=0,inventory=0;
            for(int j=0;j<count;j++)
            {
                var z=w.Rooms[j];
                double t=0,c=0,m=0,lo=0;
                int mask=0;
                foreach(var d in w.Edges)if(d.L==j)mask|=d.Mask(d.Count/16);
                for(int k=0;k<8;k++)
                for(int y=0;y<10;y++)
                for(int x=0;x<12;x++)
                {
                    int i=z.At(x,y,k);
                    if(x==11&&(y>=8||(mask&(1<<k))==0))Assert(z.U[i]==0,"closed normal");
                    Assert(double.IsFinite(z.T[i]+z.M[i]+z.P[i]+z.U[i]+z.V[i]+z.W[i])&&z.T[i]>=-1e-10&&z.M[i]>=-1e-10,"field");
                    t+=z.T[i];c+=y<5?-z.T[i]:z.T[i];m+=z.M[i];
                    if(y<5)lo+=z.M[i];
                }
                Data[j]=new(t/960,c/480,m,lo);
                double energy=t*1206/64;
                total+=energy;inventory+=m;
                HeatError=Max(HeatError,Abs(heat[j]-energy));MassError=Max(MassError,Abs(mass[j]-m));
                Imbalance=Max(Imbalance,Abs(rate[j]));
            }
            HeatError=Max(HeatError,Abs(supplied-total));MassError=Max(MassError,Abs(marked-inventory));
            Assert(HeatError<=1e-8*Max(1,supplied)&&MassError<=1e-8*Max(1,marked)&&Imbalance<=1e-6,"ledger");
        }
    }
    sealed class Difference(int n)
    {
        readonly int[] first=new int[2*n],second=new int[2*n];
        public double K,M,Gross,LocalK,LocalC,Velocity,Gradient;
        public int Arrival=>first.Zip(second,(a,b)=>a==b?0:Min(a,b)==0?int.MaxValue:Abs(a-b)).Max();
        public bool Pass=>K<=1e-4&&M<=1e-4&&Gross<=1e-5&&Arrival<=1;

        public void Observe(World a,World b,Ledger l,Ledger r,int tick)
        {
            for(int j=0;j<n;j++)
            {
                var x=l.Data[j];var y=r.Data[j];
                K=Max(K,Max(Abs(x.Heat-y.Heat),Abs(x.Contrast-y.Contrast)));
                M=Max(M,Max(Abs(x.Smoke-y.Smoke),Abs(x.Low-y.Low)));
                void Time(int index,double left,double right)
                {
                    if(first[index]==0&&left>=.1)first[index]=tick;
                    if(second[index]==0&&right>=.1)second[index]=tick;
                }
                Time(j,x.Smoke,y.Smoke);Time(j+n,x.Low,y.Low);
                var u=a.Rooms[j];var v=b.Rooms[j];
                foreach(int i in u.Cells)
                {
                    LocalK=Max(LocalK,Abs(u.T[i]-v.T[i]));LocalC=Max(LocalC,64*Abs(u.M[i]-v.M[i]));
                    Velocity=Max(Velocity,Max(Abs(u.U[i]-v.U[i]),Max(Abs(u.V[i]-v.V[i]),Abs(u.W[i]-v.W[i]))));
                    int ax=i%u.Row,ay=i%u.Plane/u.Row,az=i/u.Plane;
                    double g=u.P[i]-v.P[i];
                    if(ax>1)Gradient=Max(Gradient,Abs(g-(u.P[i-1]-v.P[i-1])));
                    if(ay>1)Gradient=Max(Gradient,Abs(g-(u.P[i-u.Row]-v.P[i-u.Row])));
                    if(az>1)Gradient=Max(Gradient,Abs(g-(u.P[i-u.Plane]-v.P[i-u.Plane])));
                }
            }
            for(int k=0;k<a.Edges.Length;k++)
            {
                var d=a.Edges[k];var x=d.Flux;var y=b.Edges[k].Flux;
                Gross=Max(Gross,10*Max(Abs(x.Forward-y.Forward),Abs(x.Back-y.Back)));
                foreach(var p in d.Faces.AsSpan(0,d.Count))
                    Gradient=Max(Gradient,Abs((a.Rooms[d.L].P[p.I]-a.Rooms[d.R].P[p.J])-
                                              (b.Rooms[d.L].P[p.I]-b.Rooms[d.R].P[p.J])));
            }
        }
    }
    static void Audit()
    {
        using var rows=Csv("quality","scene,reference,strategy,steps,plans,joins,splits,alternate,roomSweeps,maxSweeps,haloBytes,slept,gaugeCells,backing,div,imbalance,heatError,massError,meanOrContrast,massOrLower,grossRate,arrivalTicks,localK,localC,face,gradient,pass");
        using var trace=Csv("trace","scene,tick,labels,widths,common,independent,sleep,smokeB,lowB,netAB,peakDiv");
        foreach(var s in Scene.All())
        {
            Console.WriteLine(s.Name);
            int n=s.Count;
            var old=s.Historical!=null?new Solve(n,Mode.Exact):null;
            World common=new(s,Strategy.Common),independent=new(s,Strategy.Independent),
                sleep=new(s,Strategy.Sleep),incremental=new(s,Strategy.Incremental);
            Strategy[] strategies=s.Name=="diamond"?[Strategy.Common,Strategy.Independent,Strategy.Sleep,Strategy.Incremental,Strategy.Plain,Strategy.Aligned]:
                [Strategy.Common,Strategy.Independent,Strategy.Sleep,Strategy.Incremental,Strategy.Aligned];
            World[] worlds=strategies.Select(x=>x switch {
                Strategy.Common=>common,Strategy.Independent=>independent,Strategy.Sleep=>sleep,
                Strategy.Incremental=>incremental,_=>new World(s,x)}).ToArray();
            int reference=s.Name=="diamond"?4:0;
            World? isolated=s.Name=="independent"?new World(s,Strategy.Sleep):null;
            var books=worlds.Select(_=>new Ledger(n)).ToArray();
            var errors=worlds.Select(_=>new Difference(n)).ToArray();
            List<(View Snapshot,ulong Hash)> retained=[];
            double circulation=0;
            for(int t=0;t<s.Steps;t++)
            {
                var f=s.Input[t];
                old?.Step(f);
                for(int j=0;j<worlds.Length;j++)
                {
                    var w=worlds[j];
                    EditCheck(w,s.Changes[t]);w.Advance(f);
                    books[j].Check(w,f);
                }
                for(int i=0;i<n;i++)
                {
                    if(old!=null)Assert(Same(old.Rooms[i],common.Rooms[i])&&old.W.Sweeps==common.Visits[i],"historical exact");
                    Assert(Same(independent.Rooms[i],sleep.Rooms[i])&&Same(sleep.Rooms[i],incremental.Rooms[i]),"scheduling");
                }
                if(s.Name=="wake")
                {
                    Assert(sleep.Visits[2]==0==(t<55)&&sleep.Visits[31]==0==(t<80),"missed wake");
                    Assert(sleep.Visits[3]==0,"unrelated");
                }
                if(s.Name=="independent")Assert(sleep.Visits[0]==0==(t<30),"source isolation");
                if(isolated!=null)
                {
                    isolated.Prepare(s.Changes[t]);isolated.Advance(t<30?f:default);
                    for(int i=2;i<4;i++)
                        Assert(Same(isolated.Rooms[i],sleep.Rooms[i])&&isolated.Visits[i]==sleep.Visits[i],"remote disturbance");
                }
                if(s.Name=="diamond")
                {
                    if(t==40)Assert(sleep.Groups.Length==1,"alternate");
                    if(t==60)Assert(sleep.Groups.Length==2,"cut");
                    if(sleep.Groups.Length==1)
                        circulation=Max(circulation,Abs(sleep.Edges[0].Flux.Forward-sleep.Edges[0].Flux.Back)*10);
                }
                if(t%7==0)
                {
                    View v=new(incremental,t+1);
                    Assert(v.Read(0,0)==64*sleep.Rooms[0].M[sleep.Rooms[0].Cells[0]],"view");
                    if(t%70==0)retained.Add((v,v.Hash()));
                }
                for(int j=0;j<worlds.Length;j++)
                    if(j!=reference)errors[j].Observe(worlds[reference],worlds[j],books[reference],books[j],t+1);
                if(t%10==0||s.Changes[t].Length>0||t==s.Steps-1)
                    trace.WriteLine($"{s.Name},{t+1},{string.Join('-',sleep.Graph.Label)},{string.Join('-',sleep.Widths)},{common.Visits.Sum()},{string.Join('-',independent.Visits)},{string.Join('-',sleep.Visits)},{books[2].Data[1].Smoke},{books[2].Data[1].Low},{(sleep.Edges[0].Flux.Forward-sleep.Edges[0].Flux.Back)*10},{sleep.Div}");
            }
            if(s.Name=="diamond")Assert(circulation>1e-6,"lost cycle");
            foreach(var (view,h) in retained)Assert(view.Hash()==h,"history");
            for(int i=0;i<worlds.Length;i++)
            {
                var w=worlds[i];var g=w.Graph;var b=books[i];var e=errors[i];
                rows.WriteLine($"{s.Name},{strategies[reference]},{strategies[i]},{s.Steps},{w.Plans},{g.Joins},{g.Splits},{g.Alternate},{w.RoomSweeps},{w.MaxSweeps},{w.HaloBytes},{w.Slept},{w.GaugeCells},{w.Backing},{w.Div},{b.Imbalance},{b.HeatError},{b.MassError},{e.K},{e.M},{e.Gross},{e.Arrival},{e.LocalK},{e.LocalC},{e.Velocity},{e.Gradient},{e.Pass}");
            }
            rows.Flush();
        }
        Gauges();
    }
}
