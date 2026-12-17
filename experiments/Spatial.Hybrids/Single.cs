namespace Tuned;

public sealed partial class Writer
{
    // The fast entry point uses the same pending patches, even if a second edit follows.
    public void SetOne(GridPoint p,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        var patch=Change(Addressing.Region(p));
        var t=patch.Basis;
        if(t.Extra!=null)patch.ClearChildren(p);
        if(patch.Bits==null&&t.N==1&&t.Unknown==null){
            var b=patch.Bits=new ulong[64];
            if(t.Holes)Array.Fill(b,ulong.MaxValue);
            b[t.Single>>6]^=1UL<<t.Single;
            patch.Scratch+=512;
        }
        patch.Set(Addressing.Index(p),state);
    }

    public View PublishOne()
    {
        if(staged.Count!=1)return Publish();
        var cursor=staged.Values.GetEnumerator();
        cursor.MoveNext();
        var p=cursor.Current;
        var t=p.Freeze(packing);
        var old=current.Table[p.Bucket]??[];
        int at=View.Search(old,p.Key);
        bool existed=at>=0;
        if(!existed)at=~at;
        int length=old.Length+(t.Present?1:0)-(existed?1:0);
        var next=(Entry[]?[])current.Table.Clone();
        var entries=new Entry[length];
        old.AsSpan(0,at).CopyTo(entries);
        if(t.Present)entries[at]=new(p.Key,t);
        old.AsSpan(at+(existed?1:0)).CopyTo(entries.AsSpan(at+(t.Present?1:0)));
        next[p.Bucket]=length==0?null:entries;
        var v=new View(next,checked(current.Revision+1),current.Mode);
        var info=t.Info;
        Last=new(1,length,info.Payload+info.Coverage+20*info.Overrides,p.Scratch,v.Mode==Discovery.Direct?0:v.Measure().Regions);
        Discard();
        Volatile.Write(ref current,v);
        return v;
    }
}
