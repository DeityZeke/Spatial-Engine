// Equal-volume orthogonal cells. Index = x * Z + z. A face belongs to the lower index.
// Terrain has a continuous open top row. Explicit graphs may have disconnected air.
sealed class SectionGrid
{
    public readonly int X,Z,N;
    public readonly double Dx,Dz;
    readonly int[] floor;
    readonly byte[]? graph;
    public bool Terrain=>graph==null;
    public long Bytes=>4L*floor.Length+(graph?.Length??0);
    public const byte Active=1,Right=2,Top=4;

    // The column builder transfers ownership. The internal solver only reads these heights.
    internal SectionGrid(int[] heights,int z,double dx,double dz)
    {
        X=heights.Length;Z=z;N=checked(X*z);Dx=dx;Dz=dz;
        if(X<1||Z<1||!(dx>0&&dz>0&&double.IsFinite(dx+dz)))throw new ArgumentException("grid");
        foreach(int h in heights)if(h<0||h>=z)throw new ArgumentException("no connected lid");
        floor=heights;
    }
    public static SectionGrid Flat(int x,int z,double dx,double dz)=>new(new int[x],z,dx,dz);
    public SectionGrid(int x,int z,double dx,double dz,ReadOnlySpan<byte> flags):this(new int[x],z,dx,dz)
    {
        if(flags.Length!=N)throw new ArgumentException("shape");
        graph=flags.ToArray();
        for(int i=0;i<N;i++)
        {
            if(graph[i]==0)continue;
            if(!Air(i)||graph[i]>7||East(i)&&(i+Z>=N||!Air(i+Z))||Up(i)&&(i%Z==Z-1||!Air(i+1)))
                throw new ArgumentException("invalid open face");
        }
    }
    public bool Air(int i)=>graph==null?i%Z>=floor[i/Z]:(graph[i]&Active)!=0;
    public bool East(int i)=>graph==null?i+Z<N&&Air(i)&&Air(i+Z):(graph[i]&Right)!=0;
    public bool Up(int i)=>graph==null?i%Z<Z-1&&Air(i):(graph[i]&Top)!=0;
    internal int Floor(int column)=>floor[column];

    // Only called at active donors. A terrain stencil needs one column division,
    // regardless of how many adjacent faces are checked.
    internal bool Centered(int i,int stride)
    {
        if(graph!=null)return stride==1?i%Z!=0&&Up(i-1)&&Up(i):i>=Z&&East(i-Z)&&East(i);
        int x=i/Z,z=i-x*Z;
        return stride==1?z>floor[x]&&z+1<Z:x>0&&x+1<X&&z>=floor[x-1]&&z>=floor[x+1];
    }

    public double Div(double[] u,double[] w,int i)=>
        (u[i]-(i<Z?0:u[i-Z]))/Dx+(w[i]-(i%Z==0?0:w[i-1]))/Dz;
}

// A caller may use indexed deadlines or explicit endpoints (e.g. whole ms / 1000d).
// No snapping. The endpoint difference is the duration consumed by all operators.
readonly record struct StepInterval(double Start,double End)
{
    public double Seconds=>End-Start;
    public static StepInterval Fixed(long index,double seconds)=>
        new(index*seconds,checked(index+1)*seconds);
    internal void Check(double nominal)
    {
        // Each rounded indexed endpoint contributes <= half an ulp of the later
        // endpoint. Beyond the first interval subtraction of nearby endpoints
        // is exact. Require at least 2^20 clock quanta per nominal interval.
        double spacing=BitIncrement(End)-End;
        if(!(Start>=0&&End>Start&&double.IsFinite(End)&&
            spacing<=nominal/1048576&&Abs(Seconds-nominal)<=spacing))
            throw new ArgumentException("invalid or unresolved movement interval");
    }
}

// Physical m/s, immutable after validation. Bare scalar consumes the nominal Dt.
sealed class Movement
{
    internal readonly SectionGrid Grid;
    readonly double[] u,w;
    public readonly double Dt;
    readonly double peakOutflow,peakDivergence;
    public long Bytes=>16L*Grid.N;
    public Movement(SectionGrid grid,ReadOnlySpan<double> east,ReadOnlySpan<double> up,double seconds)
    {
        Grid=grid;Dt=seconds;
        if(!(seconds>0&&double.IsFinite(seconds))||east.Length!=grid.N||up.Length!=grid.N)
            throw new ArgumentException("movement shape or time");
        u=east.ToArray();w=up.ToArray();
        for(int i=0;i<grid.N;i++)
        {
            double outflow=(Max(0,u[i])+Max(0,i<grid.Z?0:-u[i-grid.Z]))/grid.Dx+
                (Max(0,w[i])+Max(0,i%grid.Z==0?0:-w[i-1]))/grid.Dz;
            double divergence=Abs(grid.Div(u,w,i));
            peakOutflow=Max(peakOutflow,outflow);
            peakDivergence=Max(peakDivergence,divergence);
            if((!grid.East(i)&&u[i]!=0)||(!grid.Up(i)&&w[i]!=0)||
                !(divergence*seconds<=1e-10&&outflow*seconds<=.85))
                throw new ArgumentException("wall, divergence or donor CFL");
        }
    }
    internal void Apply(ScalarFlux field,StepInterval step)
    {
        // Rounded endpoints may make this interval slightly longer. Never
        // spend even one ulp beyond the original divergence or donor limits.
        step.Check(Dt);
        if(field.Grid!=Grid||peakDivergence*step.Seconds>1e-10||peakOutflow*step.Seconds>.85)
            throw new ArgumentException("movement support or stability");
        field.Advance(u,w,step.Seconds);
    }
    internal void Apply(ScalarFlux field)
    {
        if(field.Grid!=Grid)throw new ArgumentException("movement support");
        field.Advance(u,w,Dt);
    }
}
