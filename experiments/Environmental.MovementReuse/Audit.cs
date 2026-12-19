using static System.Math;
namespace ThroughFlow;

sealed class Csv(string root):IDisposable
{
    readonly Dictionary<string,StreamWriter> files=[];
    public void Write(string name,string header,params object[] row)
    {
        if(!files.TryGetValue(name,out var f))
        {
            f=new(Path.Combine(root,name+".csv"));
            f.WriteLine(header);
            files.Add(name,f);
        }
        f.WriteLine(string.Join(",",row));
    }
    public void Dispose(){foreach(var f in files.Values)f.Dispose();}
}

sealed class Difference
{
    public double Velocity,Pressure,Concentration,Stock,Delivery,Volume,Ledger,Inlet;
    public int Arrival;
    public bool Exact=>Velocity==0&&Pressure==0&&Concentration==0&&Stock==0&&Delivery==0&&Volume==0&&Arrival==0;
    public bool Valid=>Velocity<=1e-7&&Pressure<=1e-7&&Concentration<=1e-7&&Stock<=1e-6&&Delivery<=1e-6&&Volume<=1e-6&&Arrival<=1&&Inlet<=1e-7;
    public void Compare(Engine a,Engine b)
    {
        var w=a.W;
        for(int j=0;j<w.U.Length;j++)Velocity=Max(Velocity,Abs(w.U[j]-b.W.U[j]));
        for(int i=0;i<w.N;i++)Pressure=Max(Pressure,Abs(w.P[i]-b.W.P[i]));
        if(a.Prior.Target>0)
            for(int j=0;j<w.Rooms[0].Plane;j++)Inlet=Max(Inlet,Abs(w.U[j]-a.Prior.Target));
        Volume=Max(Volume,Max(Abs(a.Through-b.Through),Abs(a.Reverse-b.Reverse)));
        for(int k=0;k<a.Channels.Length;k++)
        {
            var x=a.Channels[k];var y=b.Channels[k];
            Ledger=Max(Ledger,x.PeakError);
            Stock=Max(Stock,Abs(x.Stock-y.Stock));
            Delivery=Max(Delivery,Max(Abs(x.Output-y.Output),Abs(x.Input-y.Input)));
            for(int i=0;i<x.Stores.Length;i++)
            {
                var r=x.Stores[i];var s=y.Stores[i];
                Stock=Max(Stock,Abs(r.Stock-s.Stock));
                for(int j=0;j<r.Size;j++)Concentration=Max(Concentration,Abs(r.Dye[j]-s.Dye[j]));
            }
        }
    }
    public void Finish(Engine a,Engine b)
    {
        for(int i=0;i<a.Channels.Length;i++)
        {
            int x=a.Channels[i].First,y=b.Channels[i].First;
            Arrival=Max(Arrival,(x<0)!=(y<0)?int.MaxValue:Abs(x-y));
        }
    }
}

// Callback for the linked EF.3B replay. This checks the new driver's R1 path
// even where its integrated controls did not request extra observations.
sealed class Audit(Engine shadow)
{
    public void Step(World w,int t)
    {
        shadow.Step(t);
        var s=shadow.W;
        w.Check(w.P.AsSpan().SequenceEqual(s.P)&&w.U.AsSpan().SequenceEqual(s.U)
            &&w.Input==s.Input&&w.Output==s.Output,"historical field");
        for(int j=0;j<w.Rooms.Length;j++)
            w.Check(w.Rooms[j].Dye.AsSpan().SequenceEqual(s.Rooms[j].Dye),"historical dye");
    }

    public static void Run(Csv csv)
    {
        foreach(var trial in Trial.Stable.Concat(Trial.Changing).Concat(Trial.Diagnostics))
        {
            if(trial.Name.StartsWith("line",StringComparison.Ordinal))
                new Replay().Run(trial.Grid,audit:new Audit(new Engine(trial,Policy.Full)));
            Engine full=new(trial,Policy.Full),combined=new(trial,Policy.Combined);
            var all=Enum.GetValues<Policy>().Select(p=>p switch
            {
                Policy.Full=>full,Policy.Combined=>combined,_=>new Engine(trial,p)
            }).ToArray();
            var errors=all.Select(_=>new Difference()).ToArray();
            var parity=all.Select(_=>new Difference()).ToArray();
            for(int t=-Case.Formation;t<trial.Steps;t++)
            {
                foreach(var engine in all)engine.Step(t);
                for(int i=0;i<all.Length;i++)
                {
                    var a=all[i];
                    var error=errors[i];
                    error.Compare(a,full);
                    if(a.Policy is Policy.Flux or Policy.Weights)parity[i].Compare(a,combined);
                    if(t<0)continue;
                    if(a.Changed||trial.Name=="readers"&&t is 0 or 7 or 43 or 60 or 135 or 190 or 230)
                        csv.Write("events","trial,policy,tick,stage,left,right,force,slide,changed,skipped,peakVelocityError",
                            trial.Name,a.Policy,t,a.Prior.Stage,a.Prior.Left,a.Prior.Right,a.Prior.Fan,a.Prior.Slide,
                            a.Changed,a.Skip,error.Velocity);
                }
            }
            for(int i=0;i<all.Length;i++)
            {
                var a=all[i];var e=errors[i];
                e.Finish(a,full);
                bool good=e.Valid&&a.Missed==0;
                if(a.Policy is Policy.Flux or Policy.Weights)
                {
                    parity[i].Finish(a,combined);
                    a.W.Check(parity[i].Exact,"prepared parity");
                }
                if(a.Policy is Policy.Full or Policy.Combined or Policy.Flux or Policy.Weights)
                {
                    a.W.Check(good,$"{a.Policy} quality U {e.Velocity} P {e.Pressure} dye {e.Concentration} volume {e.Volume}");
                    if(trial.Name=="exact")a.W.Check(e.Exact,"exact plug");
                    if(trial.Name=="readers"&&a.Policy!=Policy.Full)a.W.Check(a.Projections==0,"false invalidation");
                }
                csv.Write("quality","trial,policy,steps,channels,projected,reused,longest,iterations,driverChanges,misses,steadyRefreshes,preparations,backing,extra,forward,reverse,speedError,pressureError,dyeError,volumeError,stockError,deliveryError,arrivalTicks,ledger,inletError,exact,pass",
                    trial.Name,a.Policy,trial.Steps,trial.Channels,a.Projections,a.Reused,a.Longest,a.Iterations,a.Changes,
                    a.Missed,a.Refresh,a.Builds,a.Backing,a.W.Extra,a.Through,a.Reverse,e.Velocity,e.Pressure,e.Concentration,
                    e.Volume,e.Stock,e.Delivery,e.Arrival,e.Ledger,e.Inlet,e.Exact,good);
                for(int j=0;j<a.Channels.Length;j++)
                {
                    var ch=a.Channels[j];
                    csv.Write("channels","trial,policy,channel,input,output,held,firstTick,peakLedger",trial.Name,a.Policy,j,
                        ch.Input,ch.Output,ch.Stock,ch.First,ch.PeakError);
                }
            }
        }
    }
}
