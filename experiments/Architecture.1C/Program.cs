internal static partial class Proof
{
    static readonly Lane[] All=Enum.GetValues<Lane>();
    static readonly Lane[] Focus=[Lane.A,Lane.C,Lane.E,Lane.G,Lane.H];
    static readonly string[] Local=["noop","cancel","one","few","seam","eight","all","unknown","remote"];
    internal static (Page A,Page B) Two(Lane lane)
    {
        var w=new Writer(lane,Box.Small);
        w.Set(new(7,7,7),1);
        var a=w.Publish();
        w.Set(new(1,1,1),1);
        return (a,w.Publish());
    }

    static long Historical(Lane lane,Log? log=null)
    {
        var (a,b)=Two(lane);
        return lane==Lane.A?Stock.Replay(Box.Small,a,b,log).Count:Trial.Replay(Box.Small,a,b,log).Count;
    }

    static long Life(Lane lane,Tape t,Log? log=null,History? save=null)
        =>lane==Lane.A?Stock.Run(lane,t,log,save):Trial.Run(lane,t,log,save);

    static Log Compare(string id,Tape? t=null,Log? gold=null)
    {
        foreach(var lane in All)
        {
            if(lane==Lane.F && (id=="remote" || id=="distant")) continue;
            var log=new Log(t?.Box??Box.Small);
            if(t!=null) Life(lane,t,log);
            else if(id=="settle")
            {
                if(lane==Lane.A) Stock.Settle(lane,log);
                else Trial.Settle(lane,log);
            }
            else if(id=="flow")
            {
                if(lane==Lane.A) Stock.Compatibility(lane,log);
                else Trial.Compatibility(lane,log);
                Check(log.States[1].SequenceEqual(log.States[2]),"atomic replacement");
            }
            else Historical(lane,log);
            gold??=log;
            log.Compare(gold);
            log.Save(id,lane);
        }
        return gold!;
    }

    static void Main(string[] args)
    {
        if(args.Length==2 && args[0]=="diagnose"){Diagnostics(args[1]);return;}
        if(args.Length==3 && args[2]=="separate"){Measure(int.Parse(args[0]),args[1],true);return;}
        if(args.Length==2){Measure(int.Parse(args[0]),args[1]);return;}
        if(args.Contains("rollback"))
        {
            var log=new Log(Box.Small);
            Historical(Lane.A,log);
            log.Save("installed",Lane.A);
            return;
        }
        Masks();
        Lifetime();
        Shadow.Replay(true);
        var settle=Compare("settle");
        Check(settle.States[^1][8]>0,"merge not exercised");
        Compare("flow");
        Compare("historical");
        Compare("shop",Tape.Shop(8));
        foreach(int interval in new[]{0,1,10,100}) Compare("every"+interval,Tape.Cadence(interval));
        foreach(string edit in Local) Compare(edit,Tape.Change(edit));
        var standard=Compare("origin",Tape.Change("one",8));
        foreach(int shift in new[]{400000000,-400000000}) Compare("offset"+shift,Tape.Change("one",8,shift),standard);
        Compare("distant",Tape.Change("one",8,remote:256),standard);
        foreach(int n in new[]{256,512}) Compare("roots"+n,Tape.Change("one",n));
    }
}
