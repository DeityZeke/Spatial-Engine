internal sealed record Tape(Box Box,Edit[] Initial,Edit[]?[] Edits,int Observe=1,int Keep=0,
    bool Known=true,bool Workshop=false)
{
    internal static Tape Cadence(int every)
    {
        Edit[]?[] changes=new Edit[100][];
        for(int i=1;every>0 && i<=100;i++)
            if(i%every==0) changes[i-1]=[new(new(1,1,1),i/every%2==1)];
        return new(Box.Small,[new(new(7,7,7))],changes,10);
    }
    internal static Tape Shop(int keep=0)
    {
        Box b=new(default,3,3,3);
        GridPoint door=new(3,1,0),top=new(3,2,0),panel=new(5,4,4);
        return new(b,b.Pattern("surface"),[
            [new(door),new(top)],[new(panel),new(new(5,5,4))],
            [new(door,false),new(top,false)],[new(panel,false),new(new(5,5,4),false)],
            [new(door),new(door,false)],[new(new(5,3,11))],
            [new(door),new(top)],[new(door,false),new(top,false),new(new(5,3,11),false)],
            null,null],Keep:keep,Workshop:true);
    }

    internal static Tape Change(string name,int roots=64,int shift=0,int remote=0)
    {
        Box b=new(new(shift,0,0),roots/4,2,2);
        Edit Cell(int i,int k=0,bool solid=true)=>new(b.Cell(i,k),solid);
        Edit[] changes=name switch {
            "noop"=>[], "cancel"=>[Cell(0),Cell(0,0,false)], "one"=>[Cell(0)],
            "few"=>[Cell(0),Cell(0,1),Cell(0,2)], "seam"=>[Cell(0,3),Cell(1)],
            "eight"=>Enumerable.Range(0,8).Select(i=>Cell(i*roots/8)).ToArray(),
            "all" or "unknown"=>Enumerable.Range(0,roots).Select(i=>Cell(i)).ToArray(),
            "remote"=>[new(new(-20000,4000,6000))], _=>throw new ArgumentException(name)};
        Edit[] initial=[Cell(roots-1,63),..Enumerable.Range(0,remote).Select(i=>new Edit(new(10000+32*i,0,0)))];
        return new(b,initial,[changes],Known:name!="unknown");
    }
}

internal sealed class History(int capacity)
{
    readonly (Page Geometry,RoomView View)[] entries=new (Page,RoomView)[capacity];
    int n;
    internal void Push(Page p,RoomView v)=>entries[n++%capacity]=(p,v);
    internal long Consume(RoomPoint sample)
    {
        long result=0;
        foreach(var (p,v) in entries.AsSpan(0,Math.Min(n,capacity)))
        {
            result+=BitConverter.DoubleToInt64Bits(v.Sample(sample));
            GC.KeepAlive(p);
        }
        return result;
    }
}
