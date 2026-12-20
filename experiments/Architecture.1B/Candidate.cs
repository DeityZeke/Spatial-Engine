#if OWN_NEXT
using NextLocal;
#else
using Boundary;
#endif
using N=Spatial.Next;

public static class NextPort
{
#if OWN_NEXT
    public static N.GridPoint Convert(long x,long y,long z) => Convert(new P3(x,y,z));
    static N.GridPoint Convert(P3 mm)
#else
    public static N.GridPoint Convert(P3 mm)
#endif
    {
        return new(Ops.Metres(mm.X),Ops.Metres(mm.Y),Ops.Metres(mm.Z));
    }
}
