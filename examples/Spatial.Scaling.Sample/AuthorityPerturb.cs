using System.Numerics;
using SpatialLab.Scaling;
using SpatialLab.Flow;
internal static partial class Program
{
    // Compare sites independently of dictionary enumeration and sweep order.
    readonly record struct Decision(Mark Role,int K,int Lane,int Other,int Side);
    static HashSet<Decision> Decisions(InfluenceRun run,bool major=false,bool flip=false)
    {
        var set=new HashSet<Decision>();
        var b=run.Box;
        int Map(int lane,int side)=>!flip || lane<0?lane:lane+b.Width-2*(lane%b.Width)-side;
        foreach(var e in run.Trace.Records)
        {
            if(e.Role is not (Mark.Send or Mark.Exchange or Mark.Merge or Mark.Split)) continue;
            if(major && (e.Role is Mark.Merge or Mark.Split || e.After<.01*run.Work.Prescribed/b.Area)) continue;
            set.Add(new(e.Role,e.K,Map(e.I,e.Side),Map(e.Other,1),e.Side));
        }
        return set;
    }

    static void AuditBalance(InfluenceRun r,double injected=0)
    {
        Check(r.Work.AreaError==0 && Math.Abs(r.Residual+injected)<=1e-8*Math.Max(1,r.Work.Prescribed),
            $"ledger {r.Residual} injected {injected}");
        double limit=4*r.Work.Prescribed/r.Box.Area;
        foreach(var a in r.Data)
        {
            var v=a.Velocity;
            if(!(a.State!=AirState.Unresolved && (double)v.X*v.X+(double)v.Y*v.Y+(double)v.Z*v.Z<=limit*limit))
                throw new InvalidDataException("coverage or speed");
        }
    }
    static void AuthorityPerturb()
    {
        List<object> rows=[];
        foreach(string name in new[]{"south","reverse","posts","wall","cancel","sealed"})
        foreach(int d in new[]{16,3})
        foreach(bool structural in new[]{false,true})
        {
            var scene=name switch{
                "south"=>WebCase.Original(-3),"reverse"=>WebCase.Original(-1),
                "cancel"=>WebFixtures.Make("closed"),_=>WebFixtures.Make(name)};
            var b=scene.Box;
            var original=new InfluenceRun(scene,d,structural);
            var baseSet=Decisions(original);
            var baseMajor=Decisions(original,true);
            // Choose a flowing, through-open location on a nonzero exchange
            // well above the perturbation, already being refined to unit cells.
            var eligible=original.Trace.Records.FirstOrDefault(e=>e.Role==Mark.Exchange && e.After>.001 &&
                original.Audit.Points[e.K*b.Area+e.I].Incoming>.05 && original.Audit.Points[e.K*b.Area+e.Other].Incoming>.05);
            if(eligible.Role!=Mark.Exchange)
                eligible=original.Trace.Records.FirstOrDefault(e=>e.Role==Mark.Exchange && e.After>.001);
            void Test(string kind,double delta=0,int order=0)
            {
                double applied=0,net=0;
                int plane=name=="cancel"?7:eligible.K;
                int lane=name=="cancel"?b.Area/2:eligible.I;
                bool pair=kind=="difference";
                var run=new InfluenceRun(scene,d,structural,1,a=>{
                    a.Order=order;
                    if(kind is "input" or "difference")
                        a.Before=(k,q,_)=>{
                            if(k!=plane) return;
                            double Change(int i,double adjustment)
                            {
                                double old=q[i];
                                if(old<=.0001) throw new InvalidDataException("Unfed perturbation");
                                q[i]+=adjustment;
                                net+=q[i]-old;
                                return Math.Abs(q[i]-old);
                            }
                            applied=Change(lane,delta);
                            if(pair) applied=Math.Max(applied,Change(eligible.Other,-delta));
                        };
                    if(kind=="transfer") a.Transfer=(k,i,j,t)=>{
                        if(k!=eligible.K || Math.Min(i,j)!=Math.Min(eligible.I,eligible.Other) ||
                            Math.Max(i,j)!=Math.Max(eligible.I,eligible.Other)) return t;
                        double changed=t+delta;
                        applied=Math.Abs(changed-t);
                        return changed;
                    };
                });
                AuditBalance(run,net);
                double peak=0,sum=0,restorePeak=0;
                int first=-1,last=-1,meaningful=-1,bits=0,state=0,still=0,activity=0,expiry=0,restore=0,newly=0,leak=0;
                for(int i=0;i<run.Data.Length;i++)
                {
                    var old=original.Data[i];var v=run.Data[i];
                    if(name=="sealed" && i/b.Area>8 && v.Velocity!=default) leak++;
                    var left=original.Audit.Points[i];var right=run.Audit.Points[i];
                    if(left.Until!=right.Until) expiry++;
                    if((left.Until>i/b.Area)!=(right.Until>i/b.Area)) activity++;
                    if(left.Restore!=right.Restore)
                    {
                        restore++;
                        if(right.Restore) newly++;
                        restorePeak=Math.Max(restorePeak,Math.Abs(left.Restoration-right.Restoration));
                    }
                    if(!WebField.Equal(old,v)) bits++;
                    if(old.State!=v.State) state++;
                    if((old.State==AirState.Still)!=(v.State==AirState.Still)) still++;
                    double e=Vector3.Distance(old.Velocity,v.Velocity);
                    if(e>0){if(first<0) first=i/b.Area;last=i/b.Area;}
                    if(e>1e-5 && meaningful<0) meaningful=i/b.Area;
                    peak=Math.Max(peak,e);
                    sum+=e*e;
                }
                var diff=Decisions(run);diff.SymmetricExceptWith(baseSet);
                var major=Decisions(run,true);major.SymmetricExceptWith(baseMajor);
                int merges=diff.Count(x=>x.Role==Mark.Merge),splits=diff.Count(x=>x.Role==Mark.Split);
                var w=run.Work;
                if(kind=="repeat") Check(bits+expiry+restore+diff.Count==0 &&
                    original.Trace.Records.SequenceEqual(run.Trace.Records),"repeat determinism");
                if(delta!=0) Check(applied>0,"perturbation missed");
                bool gated=name!="cancel" && Math.Abs(delta)<=1e-12;
                rows.Add(new{name,d,structural,kind,order,delta,applied,net,plane,lane,peak,rms=Math.Sqrt(sum/run.Data.Length),
                    gain=applied>0?peak/applied:0,bits,state,still,activity,expiry,restore,newly,restorePeak,
                    first,last,meaningful,reach=first<0?-1:last-plane,major=major.Count,routes=diff.Count-merges-splits,merges,splits,leak,
                    supply=w.Supplied-original.Work.Supplied,damping=w.Damped-original.Work.Damped,gated,
                    pass=peak<=1e-5 && leak==0 && major.Count==0 && newly<run.Data.Length*.01 && restorePeak<=1e-5});
            }
            Test("repeat");
            for(int order=1;order<=4;order++) Test("order",order:order);
            foreach(double value in new[]{1e-14,1e-12,1e-10,1e-9,1e-8,1e-6})
            foreach(double delta in new[]{value,-value})
            {
                if(name=="cancel" || eligible.Role==Mark.Exchange) Test("input",delta);
                if(name=="cancel" || eligible.Role!=Mark.Exchange) continue;
                if(original.Audit.Points[eligible.K*b.Area+eligible.Other].Incoming>.05) Test("difference",delta);
                Test("transfer",delta);
            }
            Save("perturb",rows);
            Console.WriteLine($"PASS {name} E{d} structural={structural} rows={rows.Count}");
        }
    }
}
