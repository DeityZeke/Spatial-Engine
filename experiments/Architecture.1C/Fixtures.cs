global using SpatialLab;
global using SpatialLab.Thermal;
global using N=Spatial.Next;
global using static Proof;

internal enum Lane { A, Clone, B, C, D, E, F, G, H }
internal readonly record struct Pair(ulong Bits,ulong Gaps=0)
{
    internal ulong Require()=>Gaps==0?Bits:throw new InvalidOperationException("Unknown block");
}

internal readonly record struct Edit(GridPoint P,bool Solid=true);
internal sealed record Box(RoomPoint Min,int X,int Y,int Z)
{
    internal RoomPoint Max=>Min.Offset(16*X,16*Y,16*Z);
    internal int Size=>X*Y*Z;
    internal RoomPoint At(int i)=>Min.Offset(i%X*16,i/X%Y*16,i/(X*Y)*16);
    internal int Slot(GridPoint p)
    {
        long x=(p.X-Min.X/4)>>2,y=(p.Y-Min.Y/4)>>2,z=(p.Z-Min.Z/4)>>2;
        return (ulong)x<(uint)X && (ulong)y<(uint)Y && (ulong)z<(uint)Z ? (int)(x+X*(y+Y*z)) : -1;
    }
    internal GridPoint Cell(int i,int k=0)
    {
        var p=At(i);
        return new(p.X/4+k%4,p.Y/4+k/4%4,p.Z/4+k/16);
    }
    internal static Box Small=new(default,2,2,2), Medium=new(default,4,4,4),
        Mixed=new(new(-128,-128,-16),16,16,1);
    internal Edit[] Pattern(string scene)
    {
        List<Edit> edits=[];
        var random=new Random(17117);
        for(int i=0;i<Size;i++)
        for(int j=0;j<64;j++)
        {
            var p=Cell(i,j);
            bool solid=scene switch {
                "empty"=>false, "full"=>true, "rare"=>i%16==0 && j==1,
                "sparse"=>j==63, "alternating"=>(j&1)==0,
                "random"=>random.Next(4)==0,
                "surface"=>p.Y==0 || p.Y==Y*4-1 || p.X==0 || p.X==X*4-1 ||
                    p.Z==0 && !(p.X==3 && p.Y is 1 or 2) ||
                    p.Z==Z*4-1 && !(p.X==5 && p.Y==3),
                _=>throw new ArgumentException(scene)};
            if(solid) edits.Add(new(p));
        }
        return edits.ToArray();
    }
}

// Coordinate-keyed physical oracle. No dependency on the storage or visitor order.
internal sealed class Map
{
    readonly Dictionary<GridPoint,int> cells=[];
    internal void Put(GridPoint p,int value)=>cells[p]=value;
    internal Pair Expected(RoomPoint o)
    {
        ulong bits=0,gaps=0,bit=1;
        for(int z=0;z<4;z++)
        for(int y=0;y<4;y++)
        for(int x=0;x<4;x++,bit<<=1)
            switch(cells.GetValueOrDefault(new(o.X/4+x,o.Y/4+y,o.Z/4+z)))
            {
                case 1: bits|=bit; break;
                case 2: gaps|=bit; break;
            }
        return new(bits,gaps);
    }
}

internal static partial class Proof
{
    internal static void Check(bool ok,string label="unexpected state")
    {
        if(!ok) throw new InvalidDataException(label);
    }
    internal static void Reject<T>(Action action) where T:Exception
    {
        try {action();} catch(T){return;}
        throw new InvalidDataException("Expected "+typeof(T).Name);
    }
    internal static GridPoint Origin(RoomPoint p)
    {
        if(((p.X|p.Y|p.Z)&15)!=0) throw new ArgumentException("4 m alignment");
        return new(p.X/4,p.Y/4,p.Z/4);
    }
    internal static RoomPoint Ticks(GridPoint p)=>new(checked((int)(p.X*4)),checked((int)(p.Y*4)),checked((int)(p.Z*4)));
}
