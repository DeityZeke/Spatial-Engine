// Physical cell sizes in metres. Origins and occupancy ownership stay at the acquisition boundary.
sealed class ColumnGeometry
{
    readonly int[] levels;
    readonly (int X,int Y,int Z,double Dx,double Dz) grid;
    public ColumnGeometry(int x,int y,int z,double dx,double dz,ReadOnlySpan<int> heights)
    {
        if(x<=0||y<=0||z<=0||!(dx>0&&dz>0&&double.IsFinite(dx+dz))||checked(x*y)!=heights.Length)
            throw new ArgumentException("Invalid column grid");
        foreach(int h in heights) if(h<0||h>=z) throw new ArgumentException("Column needs open air");
        grid=(x,y,z,dx,dz);
        levels=heights.ToArray();
    }
    public void Require(int x,int y,int z,double dx,double dz,int surfaceLayers)
    {
        if(grid!=(x,y,z,dx,dz)||levels.Max()>z-surfaceLayers)
            throw new ArgumentException("Grid or heating depth mismatch");
    }
    public int Height(int column)=>levels[column];
    public long Bytes=>4L*levels.Length;
}

// Regular observation axes have distinct representable boundaries in world metres.
static class ObservationAxis
{
    public static int Cell(double point,double lower,double upper,double pitch,int count)
    {
        if(!(point>=lower&&point<upper))return -1;
        // Subtracting the origin or dividing by pitch can round onto the next
        // face. Classify against the original world coordinate, including at zero.
        int i=Min((int)((point-lower)/pitch),count-1);
        if(i>0&&point<lower+i*pitch)return i-1;
        if(i+1<count&&point>=lower+(i+1)*pitch)return i+1;
        return i;
    }
}

static class PairFlux
{
    // Upwind derivative on collocated components. This is NOT a conservative scalar update.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static void Advect(double[] component,double[] change,int i,int j,double f)
    {
        int receiver=f>=0?j:i;
        change[receiver]+=f*(component[i]-component[j]);
    }

    // Caller supplies either a zeroed increment or an initialized destination.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static void Move(double[] source,double[] change,int i,int j,double f)
    {
        double a=f*(f>=0?source[i]:source[j]);
        change[i]-=a;change[j]+=a;
    }
}
