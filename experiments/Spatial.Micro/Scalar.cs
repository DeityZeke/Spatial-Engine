namespace Micro;

public enum ScalarPacking { Axes, Cubic, Dense }

// One independent, aligned 4x4x4 field. Coordinates are in the shared finest ticks.
public sealed class ScalarView
{
    private readonly int[] data;
    public GridPoint Origin {get;}
    public int Step {get;}
    public int Axes {get;}
    public int Bytes=>4*data.Length;
    public long Revision {get;}
    internal ScalarView(GridPoint origin,int step,int[] values,ScalarPacking packing,long revision)
    {
        Origin=origin;Step=step;Revision=revision;
        Axes=packing==ScalarPacking.Dense?7:Detect(values);
        if(packing==ScalarPacking.Cubic&&Axes!=0)Axes=7;
        data=new int[1<<(2*BitOperations.PopCount((uint)Axes))];
        for(int i=0;i<64;i++)data[Offset(i)]=values[i];
    }
    public static int Detect(ReadOnlySpan<int> a)
    {
        if(a.Length!=64)throw new ArgumentException();
        int mask=0;
        for(int i=1;i<64&&mask!=7;i++){
            if(a[i]!=a[i&~3])mask|=4;
            if(a[i]!=a[i&~12])mask|=2;
            if(a[i]!=a[i&~48])mask|=1;
        }
        return mask;
    }
    private int Offset(int i)
    {
        int k=(Axes&1)==0?0:i>>4;
        if((Axes&2)!=0)k=4*k+((i>>2)&3);
        if((Axes&4)!=0)k=4*k+(i&3);
        return k;
    }
    public int Get(int i)=> (uint)i<64?data[Offset(i)]:throw new ArgumentOutOfRangeException(nameof(i));
    public int At(GridPoint tick)
    {
        int Axis(long p,long start){
            long d=checked(p-start);
            return d>=0&&d<4L*Step?(int)(d/Step):throw new ArgumentOutOfRangeException(nameof(tick));
        }
        return Get(Axis(tick.X,Origin.X)+4*Axis(tick.Y,Origin.Y)+16*Axis(tick.Z,Origin.Z));
    }
}

public sealed class ScalarWriter
{
    private readonly ScalarPacking packing;
    private ScalarView current;
    private int[]? pending;
    public ScalarWriter(GridPoint origin,int step,ReadOnlySpan<int> initial,ScalarPacking packing=ScalarPacking.Axes)
    {
        if(initial.Length!=64||!int.IsPow2(step)||step>1<<20||!Enum.IsDefined(packing))throw new ArgumentException();
        this.packing=packing;
        current=new(origin,step,initial.ToArray(),packing,0);
    }
    public ScalarView Acquire()=>Volatile.Read(ref current);
    public void Set(int i,int value)
    {
        if((uint)i>=64)throw new ArgumentOutOfRangeException(nameof(i));
        if(pending==null){
            pending=new int[64];
            for(int j=0;j<64;j++)pending[j]=current.Get(j);
        }
        pending[i]=value;
    }
    public ScalarView Publish()
    {
        if(pending==null)return current;
        var v=new ScalarView(current.Origin,current.Step,pending,packing,checked(current.Revision+1));
        pending=null;
        Volatile.Write(ref current,v);
        return v;
    }
}
