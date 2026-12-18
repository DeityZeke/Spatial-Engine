using Spatial.Next;
using System.Numerics;

namespace Spatial.Activity;

public readonly record struct Cell(int X,int Y,int Z)
{
    public Cell Key(int edge)=>new(X & -edge,Y & -edge,Z & -edge);
    internal int Offset(int e)=> (X&(e-1))+e*((Z&(e-1))+e*(Y&(e-1)));
    internal Cell At(int i,int e)=>new(X+i%e,Y+i/(e*e),Z+i/e%e);
    public Cell Move(int axis,int n)=>axis switch {0=>new(X+n,Y,Z),1=>new(X,Y+n,Z),_=>new(X,Y,Z+n)};
}

public readonly record struct Region(int Metres,int Scale,OccupancyView? Geometry=null)
{
    public int Side=>Metres*Scale;
    public long Potential=>(long)Side*Side*Side;
    public PointOccupancy State(Cell p)
    {
        if((uint)p.X>=Side||(uint)p.Y>=Side||(uint)p.Z>=Side)return PointOccupancy.Nonresident;
        return Geometry?.GetCell(new(p.X/Scale,p.Y/Scale,p.Z/Scale))??PointOccupancy.Empty;
    }
}

internal sealed class Brick(int e)
{
    internal double[] Data=new double[e*e*e];
    internal readonly double[] Delta=new double[e*e*e];
    internal readonly ulong[] Mask=new ulong[e*e*e/64];
    internal int Count;
    internal double Get(int i)=>Value(Data,i,e);
    internal static double Value(double[] a,int i,int edge)=>a.Length==1?a[0]:a.Length==edge?a[i/(edge*edge)]:a[i];

    internal void Expand()
    {
        if(Data.Length==Delta.Length)return;
        var a=new double[Delta.Length];
        for(int i=0;i<a.Length;i++)a[i]=Get(i);
        Data=a;
    }

    internal void Store(int i,double value)
    {
        if(value<0||!double.IsFinite(value))throw new ArithmeticException("Invalid inventory");
        ulong bit=1UL<<(i&63);
        ref ulong mask=ref Mask[i>>6];
        if(value>0)
        {
            if((mask&bit)==0){mask|=bit;Count++;}
        }
        else if((mask&bit)!=0){mask&=~bit;Count--;}
        Data[i]=value;
    }

    internal bool Compress()
    {
        if(Count==0||Count%(e*e)!=0)return false;
        bool same=true;
        for(int i=1;i<Data.Length;i++)
        {
            if(i%(e*e)!=0&&Data[i]!=Data[i-1])return false;
            same&=Data[i]==Data[0];
        }
        var a=new double[same?1:e];
        for(int i=0;i<a.Length;i++)a[i]=Data[i*e*e];
        Data=a;
        return true;
    }
}

/// <summary>Immutable inventory only. Time is acquired separately, even on payload reuse.</summary>
public sealed class Observation
{
    readonly Dictionary<Cell,double[]> pages;
    public Region Region {get;}
    public int Edge {get;}
    public long Revision {get;}
    public long Values {get;}
    public int Blocks=>pages.Count;
    internal Observation(Region region,int edge,long revision,Dictionary<Cell,Brick> source)
    {
        Region=region; Edge=edge; Revision=revision;
        pages=new(source.Count);
        foreach(var (p,b) in source)
        {
            pages.Add(p,(double[])b.Data.Clone());
            Values+=b.Data.Length;
        }
    }

    public double? Read(Cell p)=>Region.State(p)!=PointOccupancy.Empty?null:
        pages.TryGetValue(p.Key(Edge),out var d)?Brick.Value(d,p.Offset(Edge),Edge):0;
    public IEnumerable<(Cell Key,int Values)> Layout()
    {
        foreach(var (p,d) in pages)yield return (p,d.Length);
    }
    public IEnumerable<(Cell P,double Mass)> Inventory()
    {
        foreach(var (p,d) in pages)
        for(int i=0;i<Edge*Edge*Edge;i++)
        {
            double m=Brick.Value(d,i,Edge);
            if(m>0)yield return (p.At(i,Edge),m);
        }
    }
    public void Export(Cell start,int edge,Span<double> dst)
    {
        if(edge<=0||checked(edge*edge*edge)!=dst.Length)throw new ArgumentException();
        for(int i=0;i<dst.Length;i++)dst[i]=Read(start.At(i,edge))??double.NaN;
    }
}
