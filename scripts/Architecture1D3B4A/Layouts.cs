using Spatial.Next;

static class Layouts
{
    // Independent mix as in 3B.1, extended to 32 route bits.
    public static uint Mix(GridPoint p)
    {
        static ulong Rotate(ulong v,int n)=>v<<n|v>>(64-n);
        unchecked {
            ulong h=(ulong)p.X*0x9E3779B185EBCA87UL ^ Rotate((ulong)p.Y*0xC2B2AE3D27D4EB4FUL,21)
                ^ Rotate((ulong)p.Z*0x165667B19E3779F9UL,42);
            h=(h^(h>>33))*0xFF51AFD7ED558CCDUL;
            return (uint)(h^(h>>33));
        }
    }
    public static GridPoint[] Make(string shape,int n)
    {
        var r=new GridPoint[n];
        int side=n==4096?64:256;
        var rng=new Random(5831);
        long x=0,t=1L<<38;
        for(int i=0;i<n;i++){
            GridPoint p=shape switch{
                "sheet"=>new(i/side,0,i%side),
                "two"=>new(i/64,i/32%2,i%32),
                "cube"=>new(i/256,i/16%16,i%16),
                "slab"=>new(i/1024,i/64%16,i%64),
                "column"=>new(0,i,0),
                "islands"=>new(i*107L,-i*31L,i*17L),
                "clusters"=>new((i/128)*4000L+i%16,i/16%8,-(i/128)*97L),
                "random"=>i==0?default:new(i,rng.Next(-5000,5000),rng.Next(-5000,5000)),
                "near" or "far"=>i<64?new(i,0,0):new(i+(shape=="far"?t:4096),0,0),
                "positive"=>new(i+t,t,t),"negative"=>new(i-t,-t,-t),
                "edges"=>new(i%2==0?-(1L<<47)+i:(1L<<47)-1-i,0,0),
                _=>new(i,0,0)
            };
            if(shape is "collision" or "prefix"){
                do{p=new(x++,0,0);}while((Mix(p)&(shape=="collision"?255:65535))!=0);
            }
            r[i]=p;
        }
        return r;
    }
    public static GridPoint Cell(GridPoint p)=>new(p.X*16,p.Y*16,p.Z*16);
}
