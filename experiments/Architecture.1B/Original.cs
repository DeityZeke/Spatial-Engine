#if OWN_CORE
using OriginalLocal;
#else
using Boundary;
#endif
using C=SpatialLab;

public static class OriginalPort
{
#if OWN_CORE
    public static C.GridPoint Convert(long x,long y,long z) => Convert(new P3(x,y,z));
    static C.GridPoint Convert(P3 mm)
#else
    public static C.GridPoint Convert(P3 mm)
#endif
    {
        return new(Ops.Metres(mm.X),Ops.Metres(mm.Y),Ops.Metres(mm.Z));
    }
}
