using Sim=SpatialLab.Pilot.RoomHeat;
using Flow=SpatialLab.Pilot.RoomFlow;

// Build.ps1 emits a second driver compiled directly against the installed types.
internal static class Trial
{
    internal static Sim New(Box b,Page p,bool trace=false)
        =>new(4,b.Min,b.Max,p.ViewArg,finest:4,start:23,trace:trace);
    internal static Sim Start(Box b,Page p)
    {
        var h=New(b,p);
        h.Heater(1,b.Min.Offset(5,5,5),80);
        h.Advance(.125);
        return h;
    }

    internal static Sim Replay(Box b,Page a,Page next,Log? log=null)
    {
        var h=New(b,a,log!=null);
        Capture(h,a,log);
        h.Heater(1,b.Min.Offset(5,5,5),80);
        h.Advance(.125);
        Capture(h,a,log);
        h.Replace(next.ViewArg);
        Capture(h,next,log);
        h.Advance(.125);
        Capture(h,next,log);
        h.Remove(1);
        h.Replace(a.ViewArg);
        Capture(h,a,log);
        h.Advance(.125);
        Capture(h,a,log);
        return h;
    }

    static void Capture(Sim h,Page p,Log? log)
    {
        if(log==null) return;
        h.VerifyConnections();
        var view=h.Publish();
        log.Add(p,view,h.Identities().Select(i=>(i.P,i.H,i.Q,i.K)),h.MappedRates(),
            [h.Roots,h.Count,h.Branches,h.Steps,h.MaterialSplits,h.SourceSplits,h.TransferSplits,
             h.FixedSplits,h.Merges,h.Rebuilds,h.Contacts,h.Bindings,h.Streams,h.Idle],
            [h.Energy,h.Input,h.Imported,h.Exported,h.Boundary,h.Residual,h.Tolerance,h.Stable,
             h.Seconds,h.LastStep,h.MaxDisturbance],h.Classes,h.Reads,h.Ticks,h.EdgeBytes+h.ListBytes+h.ScratchBytes);
    }

    internal static long Run(Lane lane,Tape t,Log? log=null,History? save=null)
    {
        var w=new Writer(lane,t.Box);
        w.Apply(t.Initial);
        Page p=w.Publish();
        var h=New(t.Box,p,log!=null);
        Capture(h,p,log);
        h.Heater(1,t.Box.Min.Offset(5,5,5),80);
        var held=save??(t.Keep==0?null:new History(t.Keep));
        long result=0;
        for(int i=0;i<t.Edits.Length;i++)
        {
            if(t.Edits[i] is {} edits)
            {
                w.Apply(edits);
                p=w.Publish(t.Known);
                h.Replace(p.ViewArg);
                Capture(h,p,log);
            }
            if(t.Workshop && i==3) h.Heater(1,t.Box.Min.Offset(9,5,5),80);
            if(t.Workshop && i==6) h.Remove(1);
            h.Advance(.125);
            Capture(h,p,log);
            if((i+1)%t.Observe!=0) continue;
            var view=h.Publish();
            result+=BitConverter.DoubleToInt64Bits(view.Sample(t.Box.Min));
            held?.Push(p,view);
        }
        return result+h.Count+h.Steps+(held?.Consume(t.Box.Min)??0);
    }

    internal static void Settle(Lane lane,Log log)
    {
        var p=new Writer(lane,Box.Small).Publish();
        var h=New(Box.Small,p,true);
        h.Refine(default,4);
        for(int i=0;i<17;i++)
        {
            h.Advance(.125);
            Capture(h,p,log);
        }
    }

    internal static void Compatibility(Lane lane,Log log)
    {
        var b=Box.Small;
        var w=new Writer(lane,b);
        Page Add(Writer writer)
        {
            writer.Set(new(7,7,7),1);
            return writer.Publish();
        }
        var a=Add(w);
        var equal=Add(new Writer(lane,b));
        var h=Start(b,a);
        Flow Bind(Page p)=>new(p.ViewArg,4,[new(new(1,1,1),new(5,1,1),.05),
            new(new(5,1,1),new(1,1,1),.05)]) { Bounds=(b.Min,b.Max) };
        var valid=Bind(a);
        h.Bind(valid,1);
        Check(h.Streams==2);
        Reject<InvalidOperationException>(()=>h.Bind(Bind(equal),1));
        h.Advance(.125);
        Capture(h,a,log);
        w.Set(new(1,1,1),1);
        var next=w.Publish();
        h.Replace(next.ViewArg);
        Check(h.Streams==0);
        Reject<InvalidOperationException>(()=>h.Bind(valid,1));
        var fresh=Bind(next);
        h.Bind(fresh,1);
        Capture(h,next,log);
        // Last root unavailable. A different earlier root must not be committed.
        w.Set(new(1,1,1),0);
        w.Set(new(4,4,4),2);
        var gap=w.Publish();
        Reject<InvalidOperationException>(()=>h.Replace(gap.ViewArg));
        Reject<InvalidOperationException>(()=>New(b,gap));
        h.Bind(fresh,1);
        Capture(h,next,log);
        Reject<InvalidOperationException>(()=>h.Bind(Bind(gap),1));
        h.Bind(Bind(next),1);
        h.Advance(.125);
        Capture(h,next,log);
        Check(h.Input==30 && h.Streams==2);
    }
}
