using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using SpatialLab;

namespace ChunkLab;

internal enum EncodingPolicy { C0, C1, C2, Hysteresis }
internal enum Travel { Direct, Clip, Coarse }

// Descriptor lives inside a directory entry. No mutable arrays escape the owner.
internal readonly partial struct Block
{
    private readonly Array? data;
    private readonly ulong[]? unknown;
    public readonly ushort Count;
    public readonly ushort Single;
    public readonly bool Holes;
    public bool Dense => data is ulong[];
    public bool Present => Count != 0 || unknown != null;
    public int Exceptions => Holes ? 4096 - Count : Count;
    public int GapBytes => unknown == null ? 0 : 512;
    public int Bytes => data is ushort[] a ? 2*a.Length : Dense ? 512 : 0;
    public string Kind => !Present ? "air" : Count == 0 ? "coverage" : Count == 4096 ? "full" :
        Dense ? "dense" : Holes ? "holes" : Count == 1 ? "single" : "sparse";

    internal Block(Array? payload, ulong[]? gaps, int count, bool holes, ushort one = 0)
    {
        data = payload;
        unknown = gaps;
        Count = checked((ushort)count);
        Holes = holes;
        Single = one;
    }

    internal static int Index(GridPoint p) => (int)((p.X & 15) | ((p.Y & 15)<<4) | ((p.Z & 15)<<8));
    internal PointOccupancy Point(int i)
    {
        bool hit = data is ulong[] bits ? (bits[i>>6] & (1UL<<i)) != 0 :
            Holes ^ (data is ushort[] a ? Array.BinarySearch(a,(ushort)i) >= 0 : Exceptions == 1 && i == Single);
        if (hit) return PointOccupancy.Occupied;
        return unknown != null && (unknown[i>>6] & (1UL<<i)) != 0 ? PointOccupancy.Nonresident : PointOccupancy.Empty;
    }

    // A row never crosses a word. Sparse descriptors reconstruct only requested positions.
    internal (ulong bits, ulong gaps) Row(int start,int length)
    {
        ulong mask = (1UL<<length)-1;
        ulong bits = 0;
        if (data is ulong[] words) bits = words[start>>6] >> (start&63);
        else
        {
            if (data is ushort[] a)
            {
                int k = Array.BinarySearch(a,(ushort)start);
                for (k = k<0 ? ~k : k; k<a.Length && a[k]<start+length; k++)
                    bits |= 1UL<<(a[k]-start);
            }
            else if (Exceptions == 1 && Single >= start && Single < start+length) bits = 1UL<<(Single-start);
            if (Holes) bits = ~bits;
        }
        ulong gaps = unknown == null ? 0 : unknown[start>>6] >> (start&63);
        return (bits & mask,gaps & mask);
    }

    internal sealed class Edit
    {
        private readonly ulong[] bits = new ulong[64];
        private ulong[]? gaps;
        private int count;
        private readonly bool wasDense;
        public Edit(Block before)
        {
            count = before.Count;
            wasDense = before.Dense;
            if (before.unknown != null) gaps = (ulong[])before.unknown.Clone();
            if (before.data is ulong[] plane) plane.CopyTo(bits,0);
            else
            {
                if (before.Holes) Array.Fill(bits,ulong.MaxValue);
                if (before.data is ushort[] a)
                    foreach (int i in a) bits[i>>6] ^= 1UL<<i;
                else if (before.Exceptions == 1) bits[before.Single>>6] ^= 1UL<<before.Single;
            }
        }

        public void Set(int i, PointOccupancy state)
        {
            ulong mask = 1UL<<i;
            ref ulong word = ref bits[i>>6];
            if ((word & mask)!=0) count--;
            word &= ~mask;
            if (gaps != null) gaps[i>>6] &= ~mask;
            if (state == PointOccupancy.Occupied) { word |= mask; count++; }
            if (state == PointOccupancy.Nonresident) (gaps ??= new ulong[64])[i>>6] |= mask;
        }

        // Freeze transfers ownership. The pending table drops this edit on successful publication.
        public Block Freeze(EncodingPolicy policy)
        {
            if (gaps != null && Array.TrueForAll(gaps,w=>w==0)) gaps = null;
            if (count is 0 or 4096) return new(null,gaps,count,count==4096);
            bool holes = policy >= EncodingPolicy.C2 && count > 2048;
            int n = holes ? 4096-count : count;
            int limit = policy == EncodingPolicy.Hysteresis && wasDense ? 224 : 256;
            if (policy == EncodingPolicy.C0 || n>=limit) return new(bits,gaps,count,false);
            ushort[]? a = n==1 ? null : new ushort[n];
            int cursor = 0;
            for (int w=0;w<64;w++)
            for (ulong b=holes ? ~bits[w] : bits[w];b!=0;b&=b-1)
            {
                ushort index = (ushort)(64*w+BitOperations.TrailingZeroCount(b));
                if (a == null) return new(null,gaps,count,holes,index);
                a[cursor++] = index;
            }
            return new(a,gaps,count,holes);
        }
    }
}

internal sealed partial class ChunkView
{
    internal readonly Dictionary<GridPoint,Block>?[] Table = new Dictionary<GridPoint,Block>?[256];
    internal Dictionary<GridPoint,int>? Summary;
    internal GridBounds? Envelope;
    internal readonly Travel Mode;
    internal readonly long Revision;
    internal ChunkView(Travel mode,long revision=0) { Mode=mode; Revision=revision; }
    internal static int Bucket(GridPoint key) => RootPartitioning.Index(key,RootDirectoryMode.Hash256);
    internal static GridPoint Key(GridPoint p) => new(p.X>>4,p.Y>>4,p.Z>>4);
    internal static GridPoint Coarse(GridPoint key) => new(key.X>>6,key.Y>>6,key.Z>>6);
    internal Block Find(GridPoint key) => Table[Bucket(key)]?.GetValueOrDefault(key) ?? default;
    internal IEnumerable<KeyValuePair<GridPoint,Block>> Entries()
    {
        foreach (var bucket in Table)
            if (bucket != null) foreach (var pair in bucket) yield return pair;
    }
#if LOCAL_LAYOUTS
    internal PointOccupancy GetCell(GridPoint p) => Find(Key(p)).Point(Address.Encode(Order,p));
#else
    internal PointOccupancy GetCell(GridPoint p) => Find(Key(p)).Point(Block.Index(p));
#endif

    internal (ulong bits,ulong gaps) Mask(GridPoint p)
    {
#if LOCAL_LAYOUTS
        if (Order>LocalOrder.LinearMeta) return Extract(p);
#endif
        ulong bits=0,gaps=0;
        var b=Find(Key(p));
        bool crosses = (p.X&15)>12 || (p.Y&15)>12 || (p.Z&15)>12;
        for (int i=0;i<64;i+=4)
        {
            var q=new GridPoint(p.X,p.Y+(i>>2&3),p.Z+(i>>4));
            for (int x=0;x<4;)
            {
                var r=q with { X=q.X+x };
                int length=Math.Min(4-x,16-(int)(r.X&15));
                var row=(crosses ? Find(Key(r)) : b).Row(Block.Index(r),length);
                bits |= row.bits<<(i+x);
                gaps |= row.gaps<<(i+x);
                x+=length;
            }
        }
        return (bits,gaps);
    }
    internal RegionResult Classify(GridPoint p,int size=8)
    {
        Validate(p,size);
#if LOCAL_LAYOUTS
        if (Order!=LocalOrder.Linear) return Inspect(p,size);
#endif
        var b=Find(Key(p));
        if (!b.Present) return default;
        ulong any=0,all=(1UL<<size)-1;
        int start=Block.Index(p);
        for(int z=0;z<size;z++)
        for(int y=0;y<size;y++)
        {
            var row=b.Row(start+256*z+16*y,size);
            if (row.gaps!=0) return new(RegionOccupancy.Unresolved,QueryStop.Nonresident);
            any|=row.bits; all&=row.bits;
        }
        return new(any==0 ? RegionOccupancy.Empty : all==(1UL<<size)-1 ? RegionOccupancy.Full : RegionOccupancy.Mixed,QueryStop.Complete);
    }
    private static void Validate(GridPoint p,int size)
    {
        if (size is not (4 or 8 or 16) || ((p.X|p.Y|p.Z)&(size-1))!=0) throw new ArgumentException("Aligned region required");
    }
    internal OccupiedCells Copy(GridPoint p,Span<GridPoint> output,int size=8)
    {
        Validate(p,size);
#if LOCAL_LAYOUTS
        if (Order>LocalOrder.LinearMeta) return OrderedCopy(p,output,size);
#endif
        var b=Find(Key(p));
        int written=0;
        bool gap=false;
        for(int z=0;z<size;z++)
        for(int y=0;y<size;y++)
        {
            var row=b.Row(Block.Index(p)+256*z+16*y,size);
            gap |= row.gaps!=0;
            for(ulong w=row.bits;w!=0;w&=w-1)
            {
                if (written==output.Length) return new(written,OccupancyRegionStop.OutputCapacity,gap);
                output[written++]=new(p.X+BitOperations.TrailingZeroCount(w),p.Y+y,p.Z+z);
            }
        }
        return new(written,OccupancyRegionStop.Complete,gap);
    }
}

internal sealed partial class ChunkWriter(EncodingPolicy policy,Travel mode=Travel.Direct)
{
    private ChunkView current=new(mode);
    private readonly Dictionary<GridPoint,Block.Edit> pending=new();
    internal int Changed, Copied, Promotions, Demotions, Rescans;
    internal long CopiedPayload, FrozenPayload;
    internal int Capacity => pending.Capacity;
    internal ChunkView Acquire() => Volatile.Read(ref current);
    internal void Discard() => pending.Clear();
    internal void Set(GridPoint p,PointOccupancy state)
    {
        const long max=DomainLattice.MaxFinestCoordinateExclusive;
        if (p.X < -max || p.Y < -max || p.Z < -max || p.X >= max || p.Y >= max || p.Z >= max)
            throw new ArgumentOutOfRangeException(nameof(p));
        if (state is not (PointOccupancy.Occupied or PointOccupancy.Empty or PointOccupancy.Nonresident))
            throw new ArgumentOutOfRangeException(nameof(state));
        var k=ChunkView.Key(p);
        if (!pending.TryGetValue(k,out var edit)) pending.Add(k,edit=new(current.Find(k)));
#if LOCAL_LAYOUTS
        edit.Set(Address.Encode(current.Order,p),state);
#else
        edit.Set(Block.Index(p),state);
#endif
    }
    private static void Expand(ChunkView v,GridPoint k)
    {
        var lo=new GridPoint(k.X*16,k.Y*16,k.Z*16);
        var hi=new GridPoint(lo.X+16,lo.Y+16,lo.Z+16);
        v.Envelope=v.Envelope is GridBounds b ?
            new(new(Math.Min(lo.X,b.Min.X),Math.Min(lo.Y,b.Min.Y),Math.Min(lo.Z,b.Min.Z)),
                new(Math.Max(hi.X,b.Max.X),Math.Max(hi.Y,b.Max.Y),Math.Max(hi.Z,b.Max.Z))) : new(lo,hi);
    }
    internal ChunkView Publish()
    {
        if (pending.Count==0) return current;
        var next=new ChunkView(mode,checked(current.Revision+1)){
#if LOCAL_LAYOUTS
            Order=current.Order,
#endif
            Envelope=current.Envelope,Summary=current.Summary};
        current.Table.CopyTo(next.Table,0);
        bool rescan=false;
        Changed=pending.Count;
        Copied=Promotions=Demotions=Rescans=0;
        CopiedPayload=FrozenPayload=0;
        foreach(var (k,edit) in pending)
        {
            int i=ChunkView.Bucket(k);
            var old=current.Find(k);
            var b=edit.Freeze(policy);
            CopiedPayload+=old.Bytes+old.GapBytes;
            FrozenPayload+=b.Bytes+b.GapBytes;
            if (b.Dense && !old.Dense) Promotions++;
            if (!b.Dense && old.Dense) Demotions++;
            if (ReferenceEquals(next.Table[i],current.Table[i]))
            {
                var bucket=current.Table[i];
                Copied+=bucket?.Count??0;
                next.Table[i]=bucket==null ? new() : new(bucket);
            }
            var dest=next.Table[i]!;
            if (b.Present) dest[k]=b;
            else dest.Remove(k);
            if (mode==Travel.Direct || b.Present==old.Present) continue;
            if (b.Present) Expand(next,k);
            else if (current.Envelope is GridBounds box &&
                (k.X*16==box.Min.X || k.Y*16==box.Min.Y || k.Z*16==box.Min.Z ||
                 k.X*16+16==box.Max.X || k.Y*16+16==box.Max.Y || k.Z*16+16==box.Max.Z)) rescan=true;
            if (mode!=Travel.Coarse) continue;
            if (ReferenceEquals(next.Summary,current.Summary))
                next.Summary=current.Summary==null ? new() : new(current.Summary);
            var group=ChunkView.Coarse(k);
            int count=checked(next.Summary!.GetValueOrDefault(group)+(b.Present ? 1 : -1));
            if (count==0) next.Summary!.Remove(group);
            else next.Summary![group]=count;
        }
        if (rescan)
        {
            next.Envelope=null;
            foreach (var pair in next.Entries()) { Expand(next,pair.Key); Rescans++; }
        }
        pending.Clear();
        Volatile.Write(ref current,next);
        return next;
    }
}
