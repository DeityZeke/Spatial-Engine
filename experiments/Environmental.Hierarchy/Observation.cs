using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

// Experiment-local immutable read. Native samples are cell-centred m/s,
// continuous samples interpolate within each room. No cross-wall support.
sealed class Field
{
    public static readonly Vector3 Origin=new(9.1875f,8.3125f,12.09375f);
    readonly int scale;
    readonly Vector3[] velocity=[];
    readonly double[] pressure=[];
    readonly FlowSource? flow;
    public long Bytes=>flow?.RawBackingBytes??20L*velocity.Length;
    public Field(Model m)
    {
        scale=m.Run.Scale;
        var a=m.a;
        velocity=new Vector3[a.Cells.Length];
        pressure=new double[velocity.Length];
        int j=0;
        foreach(int i in a.Cells)
        {
            velocity[j]=new((float)((a.U[i]+a.U[i-1])*.5),(float)((a.V[i]+a.V[i-a.Row])*.5),(float)((a.W[i]+a.W[i-a.Plane])*.5));
            pressure[j++]=1.2/m.Run.Scale/m.Run.Dt*a.P[i];
        }
    }
    public Field()
    {
        var lattice=new DomainLattice(3,3,3,3);
        Span<Vector3> axis=stackalloc Vector3[8];
        for(int i=0;i<8;i++) axis[i]=new Vector3(0,.025f*i,0);
        flow=FlowSource.Factorized(lattice,lattice.Resolve(new DomainPoint(0,0,0),0),new(.3f,0,.05f),x:new FlowAxisSamples(3,axis));
    }
    public static bool Contains(Vector3 p)
    {
        var q=p-Origin;
        return q.X>=0 && q.X<6 && q.Y>=0 && q.Y<2.5f && q.Z>=0 && q.Z<2;
    }
    int Index(int x,int y,int z)=>x+6*scale*(y+5*scale/2*z);
    public int NativeIndex(Vector3 p)
    {
        var q=(p-Origin)*scale;
        return Index((int)q.X,(int)q.Y,(int)q.Z);
    }
    public Vector3 Native(int index)=>velocity[index];
    public bool Difference(Vector3 from,Vector3 to,out double pa)
    {
        pa=0;
        if(flow!=null || !Contains(from) || !Contains(to) || (from.X<Origin.X+3)!=(to.X<Origin.X+3)) return false;
        pa=pressure[NativeIndex(to)]-pressure[NativeIndex(from)];
        return true;
    }

    public Vector3 Read(Vector3 p)
    {
        if(!Contains(p)) throw new ArgumentOutOfRangeException(nameof(p));
        var q=p-Origin;
        if(flow!=null) return flow.Sample(new DomainPoint(q.X,q.Y,q.Z));
        int start=q.X<3?0:3*scale;
        q=q*scale-new Vector3(.5f);
        float x=Math.Clamp(q.X,start,start+3*scale-1),y=Math.Clamp(q.Y,0,5*scale/2-1),z=Math.Clamp(q.Z,0,2*scale-1);
        int i=Index((int)x,(int)y,(int)z);
        int dx=x>=start+3*scale-1?0:1,dy=y>=5*scale/2-1?0:6*scale,dz=z>=2*scale-1?0:15*scale*scale;
        var a=velocity;
        float f=x-(int)x,g=y-(int)y;
        return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(a[i],a[i+dx],f),Vector3.Lerp(a[i+dy],a[i+dy+dx],f),g),
            Vector3.Lerp(Vector3.Lerp(a[i+dz],a[i+dz+dx],f),Vector3.Lerp(a[i+dz+dy],a[i+dz+dy+dx],f),g),z-(int)z);
    }

    public void Batch(ReadOnlySpan<Vector3> p,Span<Vector3> result)
    {
        for(int i=0;i<p.Length;i++) result[i]=Read(p[i]);
    }
}

// One occupied spatial association in the experiment. No per-iteration indexing.
sealed class Site
{
    readonly DomainLattice index;
    readonly CellAddress key;
    Field field;
    public Site(Field f,int exponent)
    {
        field=f;
        index=new DomainLattice(exponent-3,exponent,exponent,exponent);
        key=index.Resolve(new(9.1875,8.3125,12.09375),index.MaxDepth);
    }
    public Field Find(Vector3 p)
    {
        if(index.Resolve(new(p.X,p.Y,p.Z),index.MaxDepth)!=key||!Field.Contains(p)) throw new ArgumentOutOfRangeException(nameof(p));
        return field;
    }
    public bool Current(Field view)=>ReferenceEquals(view,field);
    public void Replace(Field next)=>field=next;
}

static partial class Lab
{
    // Deterministic moving probes depend only on spatial velocity observations.
    static Vector3 Consume(Field view,Vector3[] points,Vector3[] scratch)
    {
        view.Batch(points,scratch);
        Vector3 total=default;
        foreach(var v in scratch) total+=v;
        return total;
    }
    static Vector3 sink;
    static void Samples()
    {
        using var csv=Csv("sampling","source,operation,trial,calls,samples,us,bytes,payload,checksum");
        using var world=Csv("world","exponent,cells,steps,iterations,levelsB,modelB,hash,checksum");
        const int count=512;
        var points=new Vector3[count];
        var scratch=new Vector3[count];
        for(int i=0;i<count;i++)
            points[i]=Field.Origin+new Vector3(.1f+5.8f*i/count,1.2f+.93f*MathF.Sin(.07f*i),1+.76f*MathF.Cos(.11f*i));
        var run=Case.All[0];
        foreach(string kind in new[]{"Tuned","Warm","AHFF"})
        {
            var m=kind=="AHFF"?null:Create(run,Enum.Parse<Pathway>(kind));
            if(m!=null) for(int i=0;i<500;i++) m.Advance(run.Input(i));
            Field Publish()=>m==null?new():new(m);
            var field=Publish();
            var site=new Site(field,6);
            var prepared=site.Find(points[0]);
            var indices=new int[count];
            Vector3 sum=Consume(prepared,points,scratch);
            for(int i=0;i<count;i++)
            {
                var p=points[i];
                if(Vector3.Distance(site.Find(p).Read(p),scratch[i])>1e-5f) throw new InvalidDataException("Batch");
                if(m==null)
                {
                    if(Vector3.Distance(scratch[i],new Vector3(.3f,.025f*(int)(p.X-Field.Origin.X),.05f))>1e-5f)
                        throw new InvalidDataException("AHFF");
                }
                else
                {
                    indices[i]=field.NativeIndex(p);
                    var local=(p-Field.Origin)*4; var center=Field.Origin+(new Vector3((int)local.X,(int)local.Y,(int)local.Z)+new Vector3(.5f))/4;
                    if(Vector3.Distance(field.Native(indices[i]),field.Read(center))>1e-5f)
                        throw new InvalidDataException("Centre");
                }
            }
            if(field.Difference(points[0],points[1],out _)!=(m!=null) || field.Difference(points[0],points[^1],out _))
                throw new InvalidDataException("Pressure scope");
            void Measure(string name,int repeats,int size,Func<Vector3> action)
            {
                for(int j=0;j<10;j++) sink=action();
                for(int k=0;k<5;k++)
                {
                    long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
                    Vector3 v=default;
                    for(int j=0;j<repeats;j++) v+=action();
                    double us=Us(GetTimestamp()-t);
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
                    sink=v;
                    csv.WriteLine($"{kind},{name},{k},{repeats},{size*repeats},{us},{bytes},{field.Bytes},{sink.Length()}");
                }
            }
            Field retained=prepared;
            Measure("publish",32,0,()=>{retained=Publish();return default;});
            Measure("prepare",8192,0,()=>{retained=site.Find(points[0]);return default;});
            Measure("batch",128,count,()=>Consume(prepared,points,scratch));
            Measure("prepared",128,count,()=>{Vector3 v=default;foreach(var p in points)v+=prepared.Read(p);return v;});
            Measure("discovered",128,count,()=>{Vector3 v=default;foreach(var p in points)v+=site.Find(p).Read(p);return v;});
            if(m!=null) Measure("native",128,count,()=>{Vector3 v=default;foreach(int i in indices)v+=field.Native(i);return v;});
            Measure("endToEnd",32,count,()=>{site.Replace(Publish());return Consume(site.Find(points[0]),points,scratch);});
            GC.KeepAlive(retained);
            if(m!=null) m.Advance(run.Input(500));
            site.Replace(Publish());
            if(site.Current(prepared)||Consume(prepared,points,scratch)!=sum) throw new InvalidDataException("History");
            try {site.Find(Field.Origin+new Vector3(6,0,0));throw new InvalidDataException("Open upper bound");}
            catch(ArgumentOutOfRangeException){}
        }
        foreach(int exponent in new[]{6,20})
        {
            var m=Create(run,Pathway.Warm);
            int iters=0;
            var site=new Site(new Field(m),exponent);
            for(int i=0;i<500;i++){m.Advance(run.Input(i));iters+=m.Iterations;}
            site.Replace(new Field(m));
            var sum=Consume(site.Find(points[0]),points,scratch);
            world.WriteLine($"{exponent},{run.Cells},500,{iters},{m.Grid!.Total},{m.Backing},{m.Hash():X16},{sum.Length()}");
        }
    }
}
