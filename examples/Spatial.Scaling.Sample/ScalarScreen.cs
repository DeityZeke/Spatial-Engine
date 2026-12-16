using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static object Cost(Solve a)
    {
        var w=a.Work;var p=a.Probe;var r=p.Rows;
        long t=Stopwatch.GetTimestamp();
        double? consume=a.View==null?null:a.Consume();
        double? sampleMs=consume==null?null:Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        return new{hash=p.Hash.ToString("X16"),state=w.TransitionHash.ToString("X16"),a.Ms,a.PublishMs,sampleMs,consume,
            a.Scratch,retained=a.View?.PayloadBytes??0,p.Initial,w.PeakBeams,w.OutletBeams,w.Splits,w.Merges,p.Resplits,
            w.Visits,w.Queries,w.FineReads,w.NeighborChecks,w.Sends,w.Candidates,w.Edges,w.Exchanges,w.Equal,w.Tiny,
            w.MixingPlanes,w.RestoringPlanes,w.Recovery,w.Modified,w.CueWrites,w.Lookups,w.Enumerated,w.Adjusted,
            w.MaskReads,w.MaskWrites,w.Starts,w.Resets,w.Expired,w.Cut,w.Live,w.Writes,w.Supplied,w.Damped,w.Prescribed,
            w.Capacity,w.Inaccessible,w.EarlyRejected,w.Unresolved,w.Transferred,w.Expanded,w.Outlet,a.Balance,
            uniform=r.Sum(x=>(long)x.Uniform)/(double)w.Writes,still=r.Sum(x=>(long)x.Still),
            active=r.Average(x=>x.Active),late=r.Skip(r.Count/2).Average(x=>x.Active),
            unitFraction=r.Sum(x=>(long)x.Units)/(double)w.Writes,maxLive=r.Max(x=>x.Live),liveSum=r.Sum(x=>(long)x.Live),
            init=Ms(w.InitializeTicks),geometry=Ms(w.EvidenceTicks),window=Ms(w.WindowTicks),
            discovery=Ms(w.CandidateTicks),pairs=Ms(w.PairTicks),restore=Ms(w.RestoreTicks),exchange=Ms(w.MixTicks),
            access=Ms(w.AccessTicks),routing=Ms(w.RoutingTicks),cue=Ms(w.CueTicks),split=Ms(p.SplitTicks),
            merge=Ms(w.MergeTicks),writesMs=Ms(w.WriteTicks),observer=Ms(p.ObserverTicks)};
    }

    record WakeStation(int Metres,double Flux,double Peak,double Rms,double Width,int Shelter,int Still,double[] Profile);
    record Behavior(double Opening,double Normal,double Peak,double Error,double Deviation,double Still,
        double Sharp,double Jump,int ReturnAt,WakeStation[] Planes);
    static Behavior Inspect(World s,Solve a,Solve reference)
    {
        var c=s.C; int n=c.W*c.H;
        double gap=0,peak=0,dev=0,error=0,jump=0;
        int lanes=0,still=0,turns=0,moving=0,air=0;
        List<WakeStation> stations=[];
        int[] offsets=[-3,-2,-1,0,1,2,3,4,8,16,32];
        int end=s.End;
        for(int k=0;k<c.L;k++)
        {
            double rms=0,moment=0,sum=0,top=0;
            int shadow=0,calm=0,count=0;
            double[] profile=new double[c.W];
            for(int i=0;i<n;i++)
            {
                int j=k*n+i,x=i%c.W;
                var val=a.Data[j];var v=val.Velocity;
                if(val.State==AirState.Solid) continue;
                air++; count++;
                double q=v.Z,d=Vector3.DistanceSquared(v,Vector3.UnitZ);
                profile[x]+=q;sum+=q;top=Math.Max(top,q);
                rms+=d; dev+=d;moment+=d*Math.Pow(x+.5-c.W/2d,2);
                error+=Vector3.DistanceSquared(v,reference.Data[j].Velocity);
                if(q<.5) shadow++;
                if(v.Length()<=.05f){calm++;still++;}
                if(k==8 && (c.Kind=="wall" && x==c.W/2 && i/c.W==c.H/2 ||
                    c.Kind=="posts" && x>=11 && x<21))
                {gap+=q;peak=Math.Max(peak,q);lanes++;}
                if(k==0 || a.Data[j-n].State==AirState.Solid) continue;
                var u=a.Data[j-n].Velocity;
                if(k>=end || c.Kind=="forest" && c.ForestEnd==0) jump=Math.Max(jump,Vector3.Distance(u,v));
                if(v.Length()>.05f && u.Length()>.05f)
                {moving++;if(Vector3.Dot(v,u)<.5*v.Length()*u.Length()) turns++;}
            }
            int offset=k-end+1;
            if(offsets.Contains(offset))
                stations.Add(new(offset,sum,top,Math.Sqrt(rms/Math.Max(1,count)),rms==0?0:Math.Sqrt(moment/rms),shadow,calm,profile));
        }
        int recovered=-1;
        for(int k=c.L-1;k>=end;k--)
        {
            var r=a.Probe.Rows[k];
            if(r.Uniform!=n || r.Active!=a.Probe.Initial) break;
            recovered=k-end+1;
        }
        return new(gap,gap/Math.Max(1,lanes),peak,Math.Sqrt(error/air),Math.Sqrt(dev/air),
            (double)still/air,(double)turns/Math.Max(1,moving),jump,recovered,stations.ToArray());
    }
    static string[] Verdict(Solve a,Solve reference,Behavior b,Behavior old)
    {
        List<string> reasons=[];
        if(Math.Abs(b.Opening-old.Opening)>.05*old.Opening || Math.Abs(b.Normal-old.Normal)>.1*old.Normal ||
           Math.Abs(b.Peak-old.Peak)>.1*old.Peak || old.Peak>=1.2 && b.Peak<1.2) reasons.Add("opening");
        if(b.Error>.35) reasons.Add("rms");
        if(b.Still>old.Still+.02) reasons.Add("still");
        if(b.Sharp>old.Sharp+.02) reasons.Add("turn");
        if(b.Jump>old.Jump+.5) reasons.Add("jump");
        if(reference.Work.Transferred>0 && a.Work.Transferred==0) reasons.Add("exchange");
        if(!old.Planes.Any(p=>p.Metres>0) && b.Deviation<.4*old.Deviation) reasons.Add("deviation");
        foreach(var (r,t) in old.Planes.Zip(b.Planes))
        {
            if(r.Metres is not (1 or 2) || r.Rms<=.05) continue;
            if(t.Rms<r.Rms*(r.Metres==1?.4:.2)) reasons.Add("wake"+r.Metres);
            if(r.Metres==2 && t.Width<.6*r.Width) reasons.Add("width");
        }
        return reasons.ToArray();
    }
    static object Motion(WindScene s,SweepOptions opt,bool smooth)
    {
        s.Bind(opt);
        WindTracks run=new(){Record=true,Interpolate=smooth};
        for(int i=0;i<3840;i++){run.Release(s.Box.Width==7);run.Advance(s);}
        Check(run.Unavailable==0 && run.AcceptedClosed==0 && run.AcceptedInvalid==0,"crossing");
        var cohort=run.Points.Take(run.Count).ToArray();
        return new{smooth,run.Count,run.Attempts,run.AcceptedClosed,run.AcceptedInvalid,run.Fallbacks,
            through=cohort.Count(p=>p.Passage>0&&!p.Exterior),bypass=cohort.Count(p=>p.Exterior),
            downstream=cohort.Count(p=>p.Probe>0),far=cohort.Count(p=>p.Far>0),
            sharp=run.Angles.Count(a=>a>60),trapped=cohort.Count(p=>p.Status=="trapped"),
            sum=cohort.Sum(p=>(double)p.Position.Z)};
    }
    static void RecoveryScreen()
    {
        List<object> results=[];
        HashSet<int> choices=[1,2,3,4,8];
        void ScreenOne(World s,WindScene? wall=null)
        {
            var c=s.C;
            var reference=new Solve(s,"E","A",spread:16);
            var old=Inspect(s,reference,reference);
            bool strengthen=false;
            void Run(int d,int div)
            {
                var a=new Solve(s,"E","A",spread:d,divisor:div);
                var exact=new Solve(s,"E","A",reference:a.Data,spread:d,filter:ScalarFilter.FXA,divisor:div);
                Same(a,exact);
                var b=Inspect(s,a,reference);
                var fail=Verdict(a,reference,b,old);
                if(div==0 && d is 2 or 3 && (a.Work.Expanded<.8*reference.Work.Expanded ||
                   b.Planes.Zip(old.Planes).Any(p=>p.First.Metres==2 && p.First.Width<.8*p.Second.Width))) strengthen=true;
                if(div==0 && (c.Name is "posts" or "dense" or "sparse") && fail.Length>0) choices.Remove(d);
                List<object> motion=[];
                if(wall!=null && div==0)
                    foreach(bool smooth in new[]{false,true})
                    {
                        var result=Motion(wall,a.Options,smooth);
                        Check(result.Equals(Motion(wall,exact.Options,smooth)),"matched trajectories");
                        motion.Add(result);
                    }
                var plain=new Solve(s,"E","A",capture:false,spread:d,divisor:div);
                Check(plain.Data.AsSpan().SequenceEqual(a.Data),"plain");
                results.Add(new{c.Name,d,div,pass=fail.Length==0,fail,b,motion,w=Cost(a),plainMs=plain.Ms});
            }
            foreach(int d in Distances) Run(d,0);
            if(c.Name is "wall" or "duct" or "checker16" or "posts")
            {
                Console.WriteLine($"{c.Name} spread loss {strengthen}");
                if(strengthen) foreach(int d in new[]{2,3}) foreach(int div in new[]{6,4}) Run(d,div);
            }
            Console.WriteLine(c.Name);
        }
        foreach(bool duct in new[]{false,true}) foreach(bool closed in new[]{false,true})
        {
            var s=WindScene.Wall(duct?3:5,shut:closed,length:48);
            ScreenOne(new((duct?"duct":"wall")+(closed?"Closed":""),s,duct),s);
        }
        foreach(var c in Case.Principal.Concat([Case.Posts("gap") with{Gap=1},Case.Posts("channel") with{Thickness=8},
            new Case("middle"),new("exit",Length:256,ForestEnd:128,Clearing:128),new("two",Length:384,ForestEnd:128,Clearing:128)]))
            ScreenOne(new(c));
        ScreenOne(new("shift",WindScene.Posts(shift:1),false,posts:true));
        Save("behavior",results);
        Save("choice",new{distance=choices.Count>0?choices.Min():3,passed=choices.Count>0,checks});
        Console.WriteLine($"Recovery checks {checks}");
    }
    static int ShortDistance=>(int)V(Load("choice"),"distance");
}
