global using SpatialLab;
global using SpatialLab.Thermal;
global using SpatialLab.Smoke;
global using N = Spatial.Next;
using System.Security.Cryptography;

static partial class Checks
{
    static void Require(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException(reason);
    }

    static void Record(string label,string baseline,Action<BinaryWriter> run)
    {
        using var stream=new MemoryStream();
        using var output=new BinaryWriter(stream);
        patches.Clear();
        run(output);
        var bytes=stream.GetBuffer().AsSpan(0,(int)stream.Length);
        string actual=Convert.ToHexString(SHA256.HashData(bytes));
        // In historical diagnostics only, substitute oracle-owned coordinates
        // in a second transcript. The real failures still give a nonzero exit.
        foreach(var (offset,value) in patches)
            System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(bytes[offset..],value);
        string projected=Convert.ToHexString(SHA256.HashData(bytes));
        Console.WriteLine($"{label} raw {actual} oracle {projected}");
        if(actual!=baseline)Fail("digest",label,actual,baseline);
        else Console.WriteLine($"PASS {label} differential {actual}");
    }

    static int Main(string[] args)
    {
        if(args.Contains("--inventory"))
        {
            Inventory();
            return 0;
        }
        if(args is ["--diagnose",var path])
        {
            differences=File.CreateText(path);
            differences.WriteLine("group,id,actual,expected");
        }
        System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        Boundaries();
        Record("steps","C24ECA7F71D27CD49D62CC8B7BCDA262BB8CB75FEE745A441BECD5573ADC8786",Steps);
        Record("queries","741939F9144F1C3D4DEA5FE7577D5518EC92C4F741637A9B916777D42030FC49",Queries);
        Record("quarter","86E95D57FC4149D8F27278345511ACBD98BA4675F4A2255B3E4397ECCBACB664",Quarter);
        differences?.Dispose();
        Console.WriteLine($"Geometric and transcript failures {defects}");
        return defects==0?0:1;
    }

    static int defects;
    static StreamWriter? differences;
    static readonly List<(int offset,long value)> patches=[];
    static void Fail(string group,string id,string actual,string expected)
    {
        if(differences==null)throw new InvalidDataException($"{group} {id}: {actual} expected {expected}");
        differences.WriteLine($"{group},{id.Replace(", ","+")},{actual},{expected}");
        defects++;
    }

    // Enumerate every candidate cube, including misses. No initial-cell or crossing logic.
    readonly record struct Visit(GridPoint Cell,double In,double Out);
    static (double,double) Span(long p,long length,double origin,double d)
    {
        if(d==0) return origin>=p && origin<p+length ? (0,double.PositiveInfinity) : (1,0);
        long from=d>0?p:p+length, to=d>0?p+length:p;
        return ((from-origin)/d,(to-origin)/d);
    }
    static void Oracle(List<Visit> hits,VoxelRay r,GridBounds b,int shift)
    {
        hits.Clear();
        long h=1L<<shift;
        var o=r.Origin; var d=r.Direction;
        for(long x=b.Min.X;x<b.Max.X;x+=h)
        for(long y=b.Min.Y;y<b.Max.Y;y+=h)
        for(long z=b.Min.Z;z<b.Max.Z;z+=h)
        {
            var (a,u)=Span(x,h,o.X,d.X);
            var (e,v)=Span(y,h,o.Y,d.Y);
            var (f,w)=Span(z,h,o.Z,d.Z);
            double start=Math.Max(0,Math.Max(a,Math.Max(e,f)));
            double end=Math.Min(r.MaxParameter,Math.Min(u,Math.Min(v,w)));
            if(start<end)hits.Add(new(new(x/h,y/h,z/h),start,end));
        }
        hits.Sort((left,right)=>left.In.CompareTo(right.In));
    }

    // Exercise the actual Next DLL without granting access to its private types.
    static readonly Type Next=typeof(N.GridPoint).Assembly.GetType("Spatial.Next.CellRayStepper",true)!;
    static readonly System.Reflection.MethodInfo Clip=Next.GetMethod("Clip")!, Move=Next.GetMethod("MoveNext")!;
    static readonly System.Reflection.ConstructorInfo Construct=Next.GetConstructors().Single();
    internal static N.VoxelRay ConvertRay(VoxelRay r)=>new(new(r.Origin.X,r.Origin.Y,r.Origin.Z),
        new(r.Direction.X,r.Direction.Y,r.Direction.Z),r.MaxParameter);

    static void Steps(BinaryWriter log)
    {
        var hits=new List<Visit>();
        int cases=0,visits=0,miss=0,axis=0;
        void Test(VoxelRay r,int shift=0,long center=0,int half=2)
        {
            cases++;
            long lo=center-((long)half<<shift),hi=center+((long)half<<shift);
            GridBounds b=new(new(lo,lo,lo),new(hi,hi,hi));
            Oracle(hits,r,b,shift);
            bool clipped=CellRayStepper.Clip(r,b,out var range);
            object?[] args=[ConvertRay(r),new N.GridBounds(new(lo,lo,lo),new(hi,hi,hi)),null];
            bool n=(bool)Clip.Invoke(null,args)!;
            var nr=(N.RayInterval)args[2]!;
            void Times(RayInterval actual,double start,double end)
            {
                log.Write(actual.Enter);log.Write(actual.Exit);
                if(BitConverter.DoubleToInt64Bits(actual.Enter)!=BitConverter.DoubleToInt64Bits(start) ||
                   BitConverter.DoubleToInt64Bits(actual.Exit)!=BitConverter.DoubleToInt64Bits(end))
                    throw new Exception($"Interval bits {cases} {r} {actual} {start} {end}");
            }
            log.Write(clipped);
            Times(range,nr.Enter,nr.Exit);
            if(n!=clipped || clipped!=(hits.Count!=0))throw new Exception($"Clip {cases} {r}");
            if(!clipped){miss++;return;}
            var basic=new CellRayStepper(r,b,shift,range);
            var signs=new RayPreparation(RayOptions.PreparedSigns,r.Direction).Stepper(r,b,shift,range);
            var prep=RayPreparation.ForTree(RayOptions.HierarchyAxis,r.Direction);
            if(prep.UsesHierarchyAxis)axis++;
            var preferred=prep.TreeStepper(r,b,shift,range);
            var other=Construct.Invoke([args[0],args[1],shift,nr]);
            object?[] values=[null,null];
            GridPoint previous=default;
            for(int i=0;i<=hits.Count;i++)
            {
                bool more=basic.MoveNext(out var cell,out var t);
                bool ready=signs.MoveNext(out var sc,out var st);
                bool fast=preferred.MoveNext(out var fc,out var ft);
                bool alt=(bool)Move.Invoke(other,values)!;
                var nc=(N.GridPoint)values[0]!;
                var nt=(N.RayInterval)values[1]!;
                log.Write(more);
                if(more!=(i<hits.Count)||more!=ready||more!=fast||more!=alt||
                   cell!=sc||cell!=fc||cell!=new GridPoint(nc.X,nc.Y,nc.Z))
                    throw new Exception($"Step {cases}:{i} {r} {cell}");
                Times(t,nt.Enter,nt.Exit); Times(st,t.Enter,t.Exit); Times(ft,t.Enter,t.Exit);
                if(!more)break;
                if(hits[i]!=new Visit(cell,t.Enter,t.Exit))
                {
                    var expected=hits[i].Cell;
                    Require(t.Enter==hits[i].In&&t.Exit==hits[i].Out,"moving interval");
                    Fail("steps",$"{cases}/{i}/s{shift}",Point(cell),Point(expected));
                    int offset=(int)log.BaseStream.Position;
                    patches.Add((offset,expected.X));
                    patches.Add((offset+8,expected.Y));
                    patches.Add((offset+16,expected.Z));
                }
                log.Write(cell.X);log.Write(cell.Y);log.Write(cell.Z);
                log.Write(i==0?0:(previous.X!=cell.X?1:0)|(previous.Y!=cell.Y?2:0)|(previous.Z!=cell.Z?4:0));
                previous=cell;
                visits++;
            }
        }

        var random=new Random(17117);
        double Pos()=>random.Next(-24,25)/8d;
        double Dir()=>random.Next(-6,7)/3d;
        for(int i=0;i<100000;i++)
        {
            int shift=i%11;
            double h=1<<shift;
            var d=new DomainPoint(Dir(),Dir(),Dir());
            if(d==default)d=new(1,0,0);
            Test(new(new(Pos()*h,Pos()*h,Pos()*h),d,random.NextDouble()*10*h),shift);
        }

        foreach(int shift in new[]{0,1,2,4,10,20,30})
        foreach(long mid in new[]{0L,1L<<40,-(1L<<40),N.GridPoint.Limit-(2L<<shift),-N.GridPoint.Limit+(2L<<shift)})
        foreach(double o in new[]{(double)mid,Math.BitDecrement(mid),Math.BitIncrement(mid),mid-(2L<<shift),mid+(2L<<shift)})
        foreach(int x in new[]{-1,0,1})
        foreach(int y in new[]{-1,0,1})
        foreach(int z in new[]{-1,0,1})
        {
            if((x|y|z)==0)continue;
            foreach(double end in new[]{0d,double.Epsilon,1L<<shift,8L<<shift})
                Test(new(new(o,o,o),new(x,y==0?-0d:y,z),end),shift,mid);
        }
        foreach(double near in new[]{Math.BitIncrement(1d),Math.BitDecrement(1d)})
        foreach(int sign in new[]{-1,1})
        {
            Test(new(default,new(sign,near,1),4));
            Test(new(default,new(near,1,sign),4));
            Test(new(default,new(1,sign,near),4));
        }
        Console.WriteLine($"Rays {cases}, rejected {miss}, visits {visits}, specialized axes {axis}");
        Require(cases==118212&&visits==151580,"ray coverage");
    }
}
