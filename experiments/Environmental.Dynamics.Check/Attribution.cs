extern alias immediate;

// Supplement only. Isolate publication and held-frame reads from occupancy and advancement.
// The third lane uses the same heights supplied directly, without constructing a spatial world.
static partial class Compare
{
    static void Attribution(string dir,int worker)
    {
        Case s=new("T1M3",Method:1,Mode:3);
        var prior=Baseline(s);
        var old=new immediate::Slice(prior,true);
        var live=new Slice(s,true);
        var mapped=new Slice(s,true,geometry:new(64,1,12,375,150,new int[64]));
        old.Advance(1800);live.Advance(1800);mapped.Advance(1800);
        Same(old.T,live.T,"direct");Same(old.T,mapped.T,"supplied");
        var h=old.Publish();var a=live.Publish();var b=mapped.Publish();
        const int reads=1<<20,copies=256;
        using var log=File.CreateText($"{dir}/attribution{worker}.csv");
        log.WriteLine("worker,rep,lane,readNs,readB,publishUs,publishB,collections0,collections2,sum");
        for(int rep=-1;rep<=3;rep++)
        {
            double? value=null;
            for(int j=0;j<3;j++)
            {
                int k=(worker+j+rep+1)%3;
                double check=0;
                int g0=GC.CollectionCount(0),g2=GC.CollectionCount(2);
                long bytes=Alloc(),t=GetTimestamp();
                switch(k)
                {
                    case 0:for(int i=0;i<reads;i++)check+=h.Read(prior,(i%31-15)*750,1650);break;
                    case 1:for(int i=0;i<reads;i++)check+=a.Read(s,(i%31-15)*750,1650);break;
                    case 2:for(int i=0;i<reads;i++)check+=b.Read(s,(i%31-15)*750,1650);break;
                }
                double ns=Ms(GetTimestamp()-t)*1e6/reads;
                long readB=Alloc()-bytes;
                bytes=Alloc();t=GetTimestamp();
                for(int i=0;i<copies;i++)
                {
                    object f=k==0?old.Publish():k==1?live.Publish():mapped.Publish();
                    GC.KeepAlive(f);
                }
                double us=Ms(GetTimestamp()-t)*1e3/copies;
                long allocation=(Alloc()-bytes)/copies;
                value??=check;Need(check==value,"reads");
                log.WriteLine($"{worker},{rep},{k},{ns},{readB},{us},{allocation},{GC.CollectionCount(0)-g0},{GC.CollectionCount(2)-g2},{check}");
            }
        }
    }
}
