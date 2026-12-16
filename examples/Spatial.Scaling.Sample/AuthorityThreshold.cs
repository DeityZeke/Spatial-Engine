using SpatialLab.Flow;
using SpatialLab.Scaling;
internal static partial class Program
{
    static void AuthorityThreshold()
    {
        List<object> rows=[];
        foreach(int d in new[]{16,3})
        {
            var p=Eligibility.Pair(d);
            var low=new InfluenceRun(p,d,false,5e-10f);
            var high=new InfluenceRun(p,d,false,MathF.BitIncrement(5e-10f));
            Check(low.Normal(low.Data.Length-2).Z==0 && high.Normal(high.Data.Length-2).Z==MathF.BitIncrement(5e-10f),"G1 pair");
            Console.WriteLine($"Historical E{d} pair recovered");
        }
        foreach(int d in new[]{16,3})
        foreach(bool mirror in new[]{false,true})
        foreach(string kind in new[]{"exit","roof","renew","equal","fed"})
        {
            var s=Eligibility.Pair(d,mirror,kind=="roof",kind=="renew");
            foreach(double speed in new[]{Math.BitDecrement(5e-10),5e-10,Math.BitIncrement(5e-10),1d})
            foreach(int model in new[]{0,1,2})
            {
                // Internal boundary cases hold actual strength at one, vary only
                // already-fed streams at the second active plane.
                bool internalTest=kind is "equal" or "fed";
                double inlet=model==0 && !internalTest?speed:1;
                double scale=model==0 || internalTest?1:speed;
                var run=new InfluenceRun(s,d,model==2,inlet,a=>{
                    if(internalTest) a.Before=(k,input,_)=>{
                        if(k!=6) return;
                        input[mirror?1:0]=1e-9;
                        input[mirror?0:1]=kind=="equal"?1e-9:1e-9+2*speed;
                    };
                });
                int n=s.Box.Area;
                List<object> planes=[];
                for(int k=0;k<s.Box.Length;k++) for(int x=0;x<2;x++)
                {
                    int i=k*n+x;
                    var r=run.Audit.Points[i];
                    planes.Add(new{k,x,r.Incoming,r.Exchange,r.Face,r.Shared,r.OpenUntil,r.Until,r.Exposed,r.Restore,
                        remaining=Math.Max(0,r.Until-k),supply=Math.Max(0,r.Restoration),damping=Math.Max(0,-r.Restoration),
                        v=run.Normal(i),normal=run.Normal(i).Z*scale});
                    if(kind=="roof") Check(!r.Restore,"roof");
                }
                var w=run.Work;
                if(kind=="renew")
                {
                    var from=run.Audit.Points[(d+2)*n+(mirror?0:1)];
                    var to=run.Audit.Points[(d+2)*n+(mirror?1:0)];
                    bool share=model==2?from.Incoming>0 || to.Incoming>0:Math.Abs(from.Incoming-to.Incoming)>1e-9;
                    Check(to.OpenUntil==0 && from.OpenUntil==2*d+2 && to.Until==(share?from.OpenUntil:0)
                        && (inlet!=1 || share),"expiry renewal");
                }
                if(kind=="exit")
                {
                    bool active=model!=0 || speed>5e-10;
                    Check(run.Audit.Points[5*n].Shared==active,"cutoff");
                    Check(run.Normal(run.Data.Length-2+(mirror?1:0)).Z>0==active,"outlet");
                }
                rows.Add(new{d,mirror,kind,speed,model,inlet,scale,w.Tiny,w.Exchanges,w.Expired,w.Recovery,w.Supplied,w.Damped,planes});
            }
        }
        Save("thresholdA",rows);
        Console.WriteLine($"PASS threshold {checks}");
    }
}
