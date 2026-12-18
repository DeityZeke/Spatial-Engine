namespace Baseline;

static partial class Program
{
    static void Mutate()
    {
        foreach(var m in Orders)
        foreach(int count in new[]{1,64,256}){
            var w=Roots(m,4096);
            var ps=Enumerable.Range(0,count).Select(i=>new GridPoint(16*i,1,0)).ToArray();
            bool fill=false;
            long Stage(){
                fill=!fill;
                foreach(var p in ps)w.Set(p,fill?Occupied:Empty);
                return count;
            }
            long Publish()=>w.Read(true).Revision;
            long Visible(){Stage();return Publish();}
            var old=w.Read();
            Visible();
            Check(ps.All(p=>w.Read().GetCell(p)==Occupied&&old.GetCell(p)==Empty),"historical");
            Log(new{kind="batch",m,count,last=w.Writer?.Last});
            string scene="batch"+count;
            if(count==1)Timed(scene,m,"acquire",1,()=>w.Read().Revision,true);
            Timed(scene,m,"stage",1,Stage,true,()=>Publish());
            Timed(scene,m,"publish",1,Publish,true,()=>Stage());
            Timed(scene,m,"visible",1,Visible,true);
        }
    }
    static void Steady()
    {
        foreach(int n in Sizes.Reverse())
        foreach(var m in worker%2==0?Pair.Reverse():Pair)
        foreach(string op in new[]{"visible","retained","stream","ring"}){
            var w=Roots(m,n,op!="retained");
            var held=new Observation[8];int i=0;
            long Edit(){
                var next=(++i&1)==1?Occupied:Empty;
                if(op=="ring")held[i&7]=w.Read();
                w.Set(new(1,0,0),next);
                if(op=="stream")w.Set(new(-16,0,0),next);
                return w.Read(true).Revision;
            }
            Check(Edit()>0&&Edit()>0&&w.Read().GetCell(new(1,0,0))==Empty,"edit");
            Log(new{kind="movement",n,m,op,w.Slots,w.Writer!.Last});
            if(n==65536)Sample(op,m,Edit,1024);
            Timed("sites"+n,m,op,1,Edit,true);
        }
        Live();
    }
    static void Sample(string scene,string m,Func<long> action,int count)
    {
        var ticks=new long[count];
        long loh=Loh(),ws=Host.WorkingSet64;
        var cpu=Host.TotalProcessorTime;
        var pause=GC.GetTotalPauseDuration();
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        long b=Bytes(),start=Now();
        for(int k=0;k<count;k++){long t=Now();sink^=action();ticks[k]=Now()-t;}
        long elapsed=Now()-start,traffic=Bytes()-b;
        double ms=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        Array.Sort(ticks);
        Log(new{kind="synchronous",scene,m,count,elapsed,traffic,ms,ws,after=Host.WorkingSet64,loh,lastLoh=Loh(),
            pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,gen0=GC.CollectionCount(0)-g0,
            gen1=GC.CollectionCount(1)-g1,gen2=GC.CollectionCount(2)-g2,
            p50=ticks[count/2],p95=ticks[(count*95-1)/100],p99=ticks[(count*99-1)/100],max=ticks[^1]});
    }
    static void Lifetime(){
        foreach(int n in Sizes)
        foreach(var m in Pair){
            long Life(){
                var w=Roots(m,n);
                long r=0;
                for(int i=0;i<32;i++){
                    w.Set(new(i,1,0),Occupied);
                    r+=(int)w.Read(true).GetCell(new(i,1,0));
                }
                for(int i=0;i<256;i++)w.Set(new(-16*(i+1),0,0),Occupied);
                var old=w.Read(true);
                for(int i=-256;i<n;i++)w.Set(new(i*16,0,0),Empty);
                for(int i=0;i<32;i++)w.Set(new(i,1,0),Empty);
                return r+w.Read(true).Revision+(int)old.GetCell(new(-16,0,0));
            }
            Timed("sites"+n,m,"construct",1,()=>Roots(m,n).Read().Revision,true);
            Timed("sites"+n,m,"lifetime",1,Life,true);
        }
    }
}
