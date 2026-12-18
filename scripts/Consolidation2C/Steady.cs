namespace Baseline;

static partial class Program
{
    // Tail diagnostic only. Restore and warm before sampling CPU, keep every update observable.
    static void Steady()
    {
        string[] names=["C0","C3","S3","S4"];
        foreach(int j in Enumerable.Range(0,4))
        {
            string key=names[(worker+(worker==2?3-j:j))%4];
            SmokeField? old=null;Plume? f=null;
            if(key[0]=='C')
            {
                using var file=File.OpenRead($"docs/evidence/sandbox.6b/{key}-1024.br");
                old=Restore(file);
            }
            else f=Loaded(key=="S4");
            long Advance()
            {
                if(old!=null){old.Advance(.025);return old.Publish().Cells.Length;}
                f!.Step();return f.Publish().Values;
            }
            Advance();Advance();
            long[] calls=new long[128];
            var cpu=Host.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long a=Bytes(),start=Now();
            for(int i=0;i<calls.Length;i++)
            {
                long t=Now();sink^=Advance();calls[i]=Now()-t;
            }
            long elapsed=Now()-start,bytes=Bytes()-a;
            double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            double pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds;
            Log(new{kind="sustained",key,calls,elapsed,bytes,cpuMs,pauseMs,
                gen0=GC.CollectionCount(0)-g0,gen1=GC.CollectionCount(1)-g1,gen2=GC.CollectionCount(2)-g2,
                loh=Loh(),inventory=old?.Publish().Ledger.Current??Audit(f!)});
        }
        foreach(int height in new[]{16,32})
        {
            var owners=Enumerable.Range(0,3).Select(i=>new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile)
                {SkipEmptyExterior=i==1,LazyExterior=i==2,ObserveHatch=3}).ToArray();
            foreach(var owner in owners)
            {
                owner.Bind(Discharge.Passive,Hatch,height);
                owner.Set(1,new(0,31,0),1);
            }
            SmokeView? retained=null;
            for(int i=0;i<32;i++)
            {
                foreach(var f in owners)
                {
                    if(i==12)f.Bind(Discharge.Sealed,[],height);
                    if(i==20)f.Bind(Discharge.Passive,Hatch,height);
                    long a=Bytes(),t=Now();
                    f.Advance(.025);
                    long elapsed=Now()-t,bytes=Bytes()-a;
                    if(i is 0 or 1 or 12 or 20)
                        Log(new{kind="arrival",height,i,f.LazyExterior,f.SkipEmptyExterior,elapsed,bytes,f.ExteriorCells,f.Supply});
                }
                var v=owners[0].Publish();
                foreach(var f in owners.Skip(1))
                {
                    Same(v,f.Publish());
                    Check(f.Supply==owners[0].Supply,"backfeeding");
                }
                if(i==1)retained=owners[2].Publish();
            }
            Check(retained!.Ventilation!.Inventory>0&&owners[2].ExteriorStarts==1,"retained arrival");
        }
    }
}
