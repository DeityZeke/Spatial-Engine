using static System.Math;
using static System.Diagnostics.Stopwatch;

// Generated only in the isolated comparison executable. Four copies of
// candidate Exchange operate on disposable inputs. No advance or publication.
sealed class Attribution
{
    const int Cells=1024;
    readonly InventoryPlan Plan;
    readonly double[] trial=new double[Cells],requests=new double[2*Cells],store=new double[2*Cells],next=new double[2*Cells];
    readonly Transfer[] totals=new Transfer[2*Cells],pending=new Transfer[2*Cells];
    Attribution()
    {
        var grid=SectionGrid.Flat(32,32,37.5,37.5);
        Plan=new("probe",grid,Scheme.T2,Enumerable.Range(0,Cells).SelectMany(i=>new Episode[]{
            new(2*i,ExchangeKind.Emit,i,0,1e5,.1),new(2*i+1,ExchangeKind.Collect,i,0,1e5,.05,0,1e6)}).ToArray());
        for(int j=0;j<requests.Length;j++)requests[j]=Plan.Events[j].Rate*37.5;
    }

    // GENERATED METHODS

    delegate void Pass(int start,int stop,ref double gross,ref double external);
    (long ticks,double check) Test(Pass exchange)
    {
        Array.Fill(trial,1.5);
        double check=0;
        long t=GetTimestamp();
        for(int i=0;i<160;i++)
        {
            double plus=0,minus=0,added=0,lost=0;
            exchange(0,Cells,ref plus,ref added);
            exchange(Cells,2*Cells,ref minus,ref lost);
            check+=plus+minus+added+lost;
        }
        long ticks=GetTimestamp()-t;
        for(int i=0;i<Cells;i++)check+=trial[i]+next[Cells+i]+pending[i].Accepted+pending[Cells+i].Accepted;
        return(ticks,check);
    }

    public static void Run(int worker,string path,bool checkOnly)
    {
        var obj=new Attribution();
        Pass[] modes=[obj.Plain,obj.Checked,obj.Stable,obj.Both];
        using var log=checkOnly?StreamWriter.Null:File.CreateText(path);
        log.WriteLine("worker,rep,order,mode,ms,checksum");
        double? expected=null;
        for(int rep=-1;rep<=(checkOnly?-1:8);rep++)
        for(int i=0;i<4;i++)
        {
            int offset=worker+(rep>0?(rep-1)/2:0);
            var mode=modes[(offset+(rep%2==0?3-i:i))%4];
            var (ticks,result)=obj.Test(mode);
            expected??=result;
            if(result!=expected||!double.IsFinite(result))throw new InvalidDataException("arithmetic probe");
            log.WriteLine($"{worker},{rep},{i},{mode.Method.Name},{ticks*1000d/Frequency},{result:R}");
        }
    }
}
