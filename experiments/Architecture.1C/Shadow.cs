// A pair is issued only by publishing the two writers after the same staged prefix.
internal sealed class Shadow
{
    readonly Writer compact=new(Lane.A,Box.Small), native=new(Lane.E,Box.Small);
    internal sealed class Pairing(Page a,Page e)
    {
        internal Page A=>a;
        internal Page E=>e;
        internal Page Translate(OccupancyView source,N.OccupancyView target)
        {
            if(!a.Core.SharesPublicationWith(source) || !ReferenceEquals(e.Next,target))
                throw new InvalidOperationException("No paired observation");
            return e;
        }
    }
    internal Pairing Add(GridPoint p)
    {
        compact.Set(p,1);native.Set(p,1);
        var pair=new Pairing(compact.Publish(),native.Publish());
        for(int i=0;i<8;i++)
        {
            var o=Box.Small.At(i);
            Check(Gather.Direct(pair.A.Core,Origin(o))==pair.E.Read(o));
        }
        return pair;
    }
    internal static long Replay(bool challenge=false)
    {
        var owner=new Shadow();
        var first=owner.Add(new(7,7,7));
        var second=owner.Add(new(1,1,1));
        var a=first.Translate(first.A.Core,first.E.Next!);
        var b=second.Translate(second.A.Core,second.E.Next!);
        if(challenge)
        {
            var unrelated=new Shadow().Add(new(7,7,7));
            Check(unrelated.A.Core.Revision==first.A.Core.Revision && unrelated.E.Next!.Revision==a.Next!.Revision);
            Reject<InvalidOperationException>(()=>first.Translate(unrelated.A.Core,a.Next!));
            Reject<InvalidOperationException>(()=>first.Translate(first.A.Core,unrelated.E.Next!));
            Reject<InvalidOperationException>(()=>first.Translate(second.A.Core,a.Next!));
            Reject<InvalidOperationException>(()=>first.Translate(first.A.Core,b.Next!));
        }
        var h=Stock.Replay(Box.Small,first.A,second.A);
        var t=Trial.Replay(Box.Small,a,b);
        Check(h.Publish().Cells.SequenceEqual(t.Publish().Cells));
        return h.Count;
    }
}
