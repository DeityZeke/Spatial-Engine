namespace Rooms;

// Published 16^3 classifications. Every replacement produces a new immutable root.
enum Encoding { Uniform, Sparse, Packed, Direct }
sealed class BlockIds
{
    readonly Encoding kind;
    readonly int bits;
    readonly ushort[] keys=[],values=[];
    readonly ulong[] words=[];
    // Logical header includes encoding, bit width, lengths and offsets (24 B).
    public int Payload=>24+2*(keys.Length+values.Length)+8*words.Length;
    public BlockIds(ushort[] input,Encoding encoding)
    {
        kind=encoding;
        if(kind==Encoding.Direct){values=(ushort[])input.Clone();return;}
        if(kind==Encoding.Uniform)
        {
            if(input.Any(x=>x!=input[0]))throw new ArgumentException("Not uniform");
            values=[input[0]];return;
        }
        if(kind==Encoding.Sparse)
        {
            int count=input.Count(x=>x!=0);
            keys=new ushort[count];values=new ushort[count];
            for(int i=0,j=0;i<input.Length;i++)if(input[i]!=0){keys[j]=(ushort)i;values[j++]=input[i];}
            return;
        }
        var codes=new Dictionary<ushort,int>();
        foreach(var id in input) codes.TryAdd(id,codes.Count);
        values=new ushort[codes.Count];
        foreach(var item in codes)values[item.Value]=item.Key;
        bits=1;
        while(1<<bits<values.Length)bits++;
        words=new ulong[(input.Length*bits+63)/64];
        for(int i=0;i<input.Length;i++)
        {
            ulong v=(ulong)codes[input[i]];
            int start=i*bits/64,shift=i*bits%64;
            words[start]|=v<<shift;
            if(shift+bits>64)words[start+1]|=v>>(64-shift);
        }
    }
    public ushort Read(int i)
    {
        if(kind==Encoding.Uniform)return values[0];
        if(kind==Encoding.Direct)return values[i];
        if(kind==Encoding.Sparse)
        {
            int j=Array.BinarySearch(keys,(ushort)i);
            return j<0?(ushort)0:values[j];
        }
        int start=i*bits/64,shift=i*bits%64;
        ulong v=words[start]>>shift;
        if(shift+bits>64)v|=words[start+1]<<(64-shift);
        return values[v&((1UL<<bits)-1)];
    }
    public BlockIds Replace(ushort id)
    {
        var input=new ushort[4096];
        for(int i=0;i<4096;i++)input[i]=Read(i);
        input[0]=id;
        return new(input,kind==Encoding.Uniform?Encoding.Packed:kind);
    }
}

static partial class Bench
{
    static void Palette()
    {
        using var csv=Csv("palette","distinct,rare,kind,bytes,create,allocated,sequential,random,replace,expand,expandedB,updateAlloc,check");
        var rng=new Random(613);
        int[] ordered=Enumerable.Range(0,4096).ToArray(),shuffled=ordered.ToArray();
        rng.Shuffle(shuffled);
        foreach(int d in new[]{1,2,4,16,64,256,4096,-4})
        {
            var input=ordered.Select(i=>(ushort)(d<0&&i>=32?0:i%Math.Abs(d))).ToArray();
            rng.Shuffle(input);
            foreach(var kind in Rotate(Enum.GetValues<Encoding>(),Math.Abs(d)))
            {
                if(d!=1&&kind==Encoding.Uniform)continue;
                var b=new BlockIds(input,kind);
                long Read(int[] order)
                {
                    long sum=0;
                    for(int r=0;r<16;r++)foreach(int i in order)sum+=b.Read(i);
                    return sum;
                }
                long expected=Read(ordered);
                var updated=b.Replace(60000);
                for(int i=0;i<input.Length;i++)
                    Check(input[i]==b.Read(i)&&updated.Read(i)==(i==0?60000:input[i]),"immutable palette");
                long start=Bytes(),t=System.Diagnostics.Stopwatch.GetTimestamp();
                for(int i=0;i<16;i++)b=new(input,kind);
                double build=Us(System.Diagnostics.Stopwatch.GetTimestamp()-t)/16;
                long alloc=(Bytes()-start)/16;
                t=System.Diagnostics.Stopwatch.GetTimestamp();
                long seq=Read(ordered);
                double sequential=Us(System.Diagnostics.Stopwatch.GetTimestamp()-t)/16;
                t=System.Diagnostics.Stopwatch.GetTimestamp();
                long random=Read(shuffled);
                double shuffle=Us(System.Diagnostics.Stopwatch.GetTimestamp()-t)/16;
                Check(seq==expected&&random==expected,"palette lookup");
                start=Bytes();t=System.Diagnostics.Stopwatch.GetTimestamp();
                for(int i=0;i<16;i++)updated=b.Replace(input[1]);
                double replace=Us(System.Diagnostics.Stopwatch.GetTimestamp()-t)/16;
                GC.KeepAlive(updated);
                t=System.Diagnostics.Stopwatch.GetTimestamp();
                for(int i=0;i<16;i++)updated=b.Replace(60000);
                double expand=Us(System.Diagnostics.Stopwatch.GetTimestamp()-t)/16;
                long update=(Bytes()-start)/32;
                csv.WriteLine($"{Math.Abs(d)},{d<0},{kind},{b.Payload},{build},{alloc},{sequential},{shuffle},{replace},{expand},{updated.Payload},{update},{expected}");
            }
        }
    }
}
