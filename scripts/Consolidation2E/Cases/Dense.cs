using System.Reflection;
using Spatial.Activity;
using SpatialLab.Smoke;

namespace Baseline;
static partial class Program
{
    static void Register(string group)
    {
        switch(group)
        {
            case "dense": Dense(); break;
            case "objects": Objects(); break;
            case "ownership": Ownership(); Options(true); break;
            case "options": Options(false); break;
            default: throw new ArgumentException(group);
        }
    }

    static void Pair(string scene,string model,string op,Func<long> action,Action? reset=null)
    {
        Add(scene,model,op,1,action,reset);
        Add(scene,model+"-dup",op,1,action,reset);
    }

    static readonly string[] Lanes=["Fine","S3","Local","Native"];
    static readonly MethodInfo Seed=typeof(SmokeField).GetMethod("Seed",BindingFlags.Instance|BindingFlags.NonPublic)!;
    static Cell Local(Site p)=>new(p.X+16,p.Y,p.Z+16);

    // The same arbitrary distribution enters the test-only historical seed and the public plume seed.
    sealed class State
    {
        public readonly SmokeField? Fine;
        public readonly Plume? Blocks;
        public SmokeView? View;
        public Observation? Map;
        public State(string lane,SmokeView? start)
        {
            if(lane=="Fine")
            {
                Fine=new(SmokeMode.Fine){Decay=.02};
                if(start!=null)
                    Seed.Invoke(Fine,[(Func<Site,double>)(p=>{start.Read(p,out var c);return c.Mass*64;})]);
            }
            else
            {
                Blocks=new(new(8,4),adaptive:lane=="Native"){
                    Application=lane=="S3"?Execution.Full:Execution.Mask,Decay=.02,
                    Access=lane=="S3"?Acquisition.Point:Acquisition.Neighborhood,
                    Publishing=lane=="S3"?Publication.Copy:Publication.Pages, NativeLayers=lane=="Native"};
                if(start!=null)foreach(var x in start.Cells)if(x.Mass>0)Blocks.Seed(Local(x.P),x.Mass);
            }
        }
        public void Advance()
        {
            if(Fine!=null)Fine.Advance(.025);else Blocks!.Step();
        }
        public void Sources(int tick)
        {
            if(tick is 1 or 18 or 120)
            {
                int x=tick==1?2:9;
                Fine?.Set(1,new(x-16,2,-14),2); Fine?.Set(2,new(-9,2,-14),1);
                Blocks?.Set(1,new(x,2,2),2); Blocks?.Set(2,new(7,2,2),1);
            }
            if(tick is 80 or 128)
                for(int i=1;i<=2;i++){Fine?.Remove(i);Blocks?.Remove(i);}
        }
        public long Observe()
        {
            if(Fine!=null)View=Fine.Publish();else Map=Blocks!.Publish();
            return BitConverter.DoubleToInt64Bits(Read(new(-14,2,-14)));
        }
        public double Read(Site p)
        {
            if(View==null)return Map!.Read(Local(p))!.Value;
            View.Read(p,out var c);return c.Mass;
        }
    }

    static void Verify(State s,SmokeView gold,string model,int tick)
    {
        double worst=0,total=0;
        foreach(var c in gold.Cells)
        {
            double m=s.Read(c.P),err=Math.Abs(m-c.Mass);
            Check(m>=0&&double.IsFinite(m)&&err<=1e-10+1e-9*c.Mass,"cell "+c.P);
            worst=Math.Max(worst,err);total+=m;
        }
        double residual=s.Blocks is {} b ? total+b.Dissipated-b.Issued:s.View!.Ledger.Residual;
        Check(Math.Abs(residual)<1e-8 && Math.Abs(total-gold.Ledger.Current)<1e-8,"mass");
        var f=s.Blocks;
        Log(new{kind="agreement",tick,model,total,residual,worst,wet=f?.Active,records=f?.Values??s.Fine!.Records,
            visits=f?.Visits??s.Fine!.Evaluations,transfers=f?.Transfers??s.Fine!.Transfers,
            applied=f?.Applied,native=f?.NativeBlocks,expanded=f?.Refinements,collapsed=f?.Collapses,payload=f?.Payload});
    }
    static void Dense()
    {
        var all=Lanes.Select(m=>new State(m,null)).ToArray();
        var held=new List<(Observation view,double mass)>();
        for(int i=0;i<=128;i++)
        {
            if(i>0)foreach(var s in all){s.Sources(i);s.Advance();}
            if(i is not (0 or 12 or 32 or 48 or 79 or 112 or 120 or 128))continue;
            foreach(var s in all)s.Observe();
            var gold=all[0].View!;
            for(int j=0;j<Lanes.Length;j++)Verify(all[j],gold,Lanes[j],i);
            var view=all[2].Map!;
            held.Add((view,view.Read(new(2,2,2))!.Value));
            if(i is not (0 or 12 or 32 or 79 or 112))continue;
            var oracle=new State("Fine",gold);
            oracle.Advance();oracle.Observe();
            string scene="tick"+i;
            foreach(string model in Lanes)
            {
                State s=new(model,gold);
                s.Advance();s.Observe();Verify(s,oracle.View!,model,i+1);
                void Restore()=>s=new(model,gold);
                Pair(scene,model,"observe",()=>{s.Advance();return s.Observe();},Restore);
                if(i is 12 or 112)Pair(scene,model,"step",()=>{s.Advance();return s.Blocks?.Transfers??s.Fine!.Transfers;},Restore);
            }
        }
        foreach(var t in held)Check(t.view.Read(new(2,2,2))==t.mass,"held");
        foreach(var model in Lanes)
        foreach(var stride in new[]{1,8})
        {
            long Cycle()
            {
                var s=new State(model,null);
                long sum=0;
                for(int i=1;i<=16;i++)
                {
                    s.Sources(i);s.Advance();
                    if(i%stride==0)sum^=s.Observe();
                }
                return sum;
            }
            Pair("twin16",model,stride==1?"40Hz":"5Hz",Cycle);
        }
    }

    static long Heap(){GC.Collect();GC.WaitForPendingFinalizers();return GC.GetTotalMemory(true);}
    static void Ownership()
    {
        var seed=new State("Fine",null);
        for(int i=0;i<=112;i++)
        {
            if(i>0){seed.Sources(i);seed.Advance();}
            if(i is not (0 or 12 or 32 or 79 or 112))continue;
            seed.Observe();
            foreach(var m in worker==1?Lanes:Lanes.Reverse())Measure(m,seed.View!,i);
        }
        GC.KeepAlive(seed);
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Measure(string model,SmokeView start,int tick)
    {
        var before=Heap();
        var s=new State(model,start);s.Advance();
        var live=Heap();
        s.Observe();
        var current=Heap();
        var history=new object[8];
        long bytes=Bytes();
        for(int i=0;i<8;i++)
        {
            history[i]=(object?)s.View??s.Map!;s.Advance();s.Observe();
        }
        bytes=Bytes()-bytes;
        long held=Heap();
        GC.KeepAlive(history);
        Array.Clear(history);
        long released=Heap();
        GC.KeepAlive(s);
        Log(new{kind="ownership",tick,model,live=live-before,current=current-before,
            held=held-before,released=released-before,traffic=bytes});
    }
}
