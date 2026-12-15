using System.Numerics;

namespace SpatialLab.Refinement;

internal readonly record struct Direction(int X,int Y,int Z)
{
    public int Axes => Math.Abs(X)+Math.Abs(Y)+Math.Abs(Z);
    public int At(int i) => i==0?X:i==1?Y:Z;
    public Direction Reverse => new(-X,-Y,-Z);
    public string Compass => (Z<0?"N":Z>0?"S":"")+(X<0?"W":X>0?"E":"")+(Y>0?"↑":Y<0?"↓":"");
}

internal readonly record struct Entry(ulong X,ulong Y,ulong Z)
{
    // Morton planes use bits 0,3 for X, 1,4 for Y and 2,5 for Z.
    private static readonly ulong[] Faces=Build();
    public ulong Union => X|Y|Z;
    public int Cells => BitOperations.PopCount(Union);
    public int Patches => BitOperations.PopCount(X)+BitOperations.PopCount(Y)+BitOperations.PopCount(Z);
    public double Projection => Patches/Math.Sqrt(Patches/16.0);
    private static ulong[] Build()
    {
        ulong[] result=new ulong[6];
        for(int i=0;i<64;i++) for(int axis=0;axis<3;axis++)
        {
            int v=(i>>axis)&9;
            if(v is 0 or 9) result[axis*2+(v==0?0:1)]|=1UL<<i;
        }
        return result;
    }
    public static Entry For(Direction d)
    {
        static ulong Word(int a,int s)=>s==0?0:Faces[a*2+(s>0?0:1)];
        return new(Word(0,d.X),Word(1,d.Y),Word(2,d.Z));
    }
    public static int Index(int x,int y,int z) =>
        (x&1)|((y&1)<<1)|((z&1)<<2)|((x&2)<<2)|((y&2)<<3)|((z&2)<<4);

    // Exact half-unit DDA for signed unit components. Forward cell owns a tie.
    // Test incident side cells separately so a zero-width crack cannot admit a ray.
    public static (GridPoint Exit,bool Blocked,int Visited) Trace(GridPoint start,Direction d,ulong solid=0)
    {
        int[] p=[(int)start.X,(int)start.Y,(int)start.Z];
        int[] cell=new int[3];
        int visited=0;
        for(int a=0;a<3;a++) cell[a]=(p[a]-(d.At(a)<0?1:0))>>1;
        bool Inside()=>cell.All(v=>v is >=0 and <4);
        while(Inside())
        {
            visited++;
            if((solid & (1UL<<Index(cell[0],cell[1],cell[2])))!=0)
                return (new(p[0],p[1],p[2]),true,visited);
            int step=2;
            for(int a=0;a<3;a++) if(d.At(a)!=0 && (p[a]&1)!=0) step=1;
            int tied=0;
            for(int a=0;a<3;a++)
            {
                p[a]+=step*d.At(a);
                if(d.At(a)!=0 && (p[a]&1)==0) tied|=1<<a;
            }
            for(int mask=(tied-1)&tied;mask!=0;mask=(mask-1)&tied)
            {
                int Next(int a)=>cell[a]+(((mask>>a)&1)*d.At(a));
                int x=Next(0),y=Next(1),z=Next(2);
                if((uint)x<4 && (uint)y<4 && (uint)z<4 &&
                    (solid & (1UL<<Index(x,y,z)))!=0) return(new(p[0],p[1],p[2]),true,visited);
            }
            for(int a=0;a<3;a++) if((tied&(1<<a))!=0) cell[a]+=d.At(a);
        }
        return(new(p[0],p[1],p[2]),false,visited);
    }
}
