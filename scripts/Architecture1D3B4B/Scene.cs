using Spatial.Next;
static class Scene
{
    public static GridPoint Cell(GridPoint key)=>new(key.X*16,key.Y*16,key.Z*16);
    public static GridPoint[] Rect(int x,int y,int z,long dx=0,long dy=0,long dz=0)=>
        (from i in Enumerable.Range(0,x) from j in Enumerable.Range(0,y) from k in Enumerable.Range(0,z)
         select new GridPoint(i+dx,j+dy,k+dz)).ToArray();
    public static GridPoint[] Layout(string name,int n){
        int side=(int)Math.Sqrt(n);
        return name switch{
            "sheet"=>Rect(side,1,side),
            "two"=>Rect(64,2,32),
            "cube"=>Rect(16,16,16),
            "line"=>Rect(n,1,1),
            "column"=>Rect(1,n,1),
            "thin"=>Rect(n/4,1,4),
            "vertical"=>Rect(1,64,64),
            "hollow"=>Rect(16,16,16).Where(p=>p.X is 0 or 15||p.Y is 0 or 15||p.Z is 0 or 15).ToArray(),
            "diagonal"=>Enumerable.Range(0,n).Select(i=>new GridPoint(i,-i,i*3)).ToArray(),
            "stack"=>[..Rect(32,2,32),..Rect(32,2,32,0,40)],
            "tower"=>[..Rect(side,1,side),new(1,99,1)],
            "basement"=>[..Rect(side,1,side),new(1,-99,1)],
            "outlier"=>[..Rect(side,1,side),new(10000,99,10000)],
            "settlements"=>[..Rect(side,1,side),..Rect(side,1,side,1L<<38)],
            _=>Layouts.Make(name,n)
        };
    }
    public static long AxisOf(GridPoint k,int i)=>i==0?k.X:i==1?k.Y:k.Z;
    public static GridBounds? Oracle(IEnumerable<GridPoint> keys){
        long[] lo=[long.MaxValue,long.MaxValue,long.MaxValue],hi=[long.MinValue,long.MinValue,long.MinValue];
        foreach(var k in keys)for(int i=0;i<3;i++){
            long x=AxisOf(k,i);
            lo[i]=Math.Min(x,lo[i]);hi[i]=Math.Max(x,hi[i]);
        }
        return lo[0]==long.MaxValue?null:new(Cell(new(lo[0],lo[1],lo[2])),Cell(new(hi[0]+1,hi[1]+1,hi[2]+1)));
    }
    public static int Mask(GridPoint p,GridBounds? b){
        if(!b.HasValue)return 0;
        int m=0;
        for(int i=0;i<3;i++){
            long x=AxisOf(p,i)*16;
            if(x==AxisOf(b.Value.Min,i))m|=1<<(2*i);
            if(x+16==AxisOf(b.Value.Max,i))m|=2<<(2*i);
        }
        return m;
    }
    public static void Require(bool ok,string where){if(!ok)throw new InvalidDataException(where);}
}
