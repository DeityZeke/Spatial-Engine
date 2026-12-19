using System.Globalization;
using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

enum Form { Raw, Runs, Sparse, Best, Inherit, Mean, Buckets, Centroid, Peaks, Still }

// Checkpoint arrays are private. No decoder retains the source or uses its value as a hint.
// A known shape and a zero background belong to this fixed experiment.
sealed class Image
{
    readonly Form kind;
    readonly int length;
    readonly double[] data;
    readonly int[] indices;
    public int Payload=>8*data.Length+4*indices.Length;
    public Form Kind=>kind;
    public int Records=>data.Length;

    public Image(ReadOnlySpan<double> x,Form form,int bucket=0)
    {
        if(x.IsEmpty)throw new ArgumentException("empty support");
        length=x.Length;
        indices=[];
        int runs=1,exceptions=0;
        if(form is Form.Best or Form.Inherit or Form.Runs or Form.Sparse)
        {
            long previous=BitConverter.DoubleToInt64Bits(x[0]);
            foreach(double v in x)
            {
                long bits=BitConverter.DoubleToInt64Bits(v);
                if(bits!=previous)runs++;
                if(bits!=0)exceptions++;
                previous=bits;
            }
            if(form==Form.Best)
                form=exceptions==0?Form.Inherit:12*Min(exceptions,runs)>=8*length?Form.Raw:
                    runs<=exceptions?Form.Runs:Form.Sparse;
        }
        kind=form;
        switch(form)
        {
            case Form.Inherit:
                if(exceptions!=0)throw new InvalidOperationException("independent state");
                data=[];return;
            case Form.Raw:data=x.ToArray();return;
            case Form.Runs:
                data=new double[runs];indices=new int[runs];
                int k=0;data[0]=x[0];
                for(int i=1;i<length;i++)
                    if(BitConverter.DoubleToInt64Bits(x[i])!=BitConverter.DoubleToInt64Bits(data[k]))
                    {
                        indices[k++]=i;data[k]=x[i];
                    }
                indices[k]=length;return;
            case Form.Sparse:
                data=new double[exceptions];indices=new int[exceptions];
                int j=0;
                for(int i=0;i<length;i++)
                    if(BitConverter.DoubleToInt64Bits(x[i])!=0){indices[j]=i;data[j++]=x[i];}
                return;
            case Form.Mean:case Form.Buckets:
                if(form==Form.Mean)bucket=length;
                if(bucket<=0||length%bucket!=0)throw new ArgumentException("bucket");
                data=new double[length/bucket];
                for(int i=0;i<length;i++)data[i/bucket]+=x[i];
                for(int i=0;i<data.Length;i++)data[i]/=bucket;
                return;
            case Form.Centroid:
                double mass=0,moment=0;
                for(int i=0;i<length;i++){mass+=x[i];moment+=x[i]*i;}
                data=[mass,moment];return;
            case Form.Peaks:
                // Preserve the largest 5% of the nonnegative scalar field, then
                // average only the unprotected cells. Break ties in physical order.
                int n=length/20;

                var work=x.ToArray();
                for(int i=0;i<length;i++){work[i]=-work[i];}
                Array.Sort(work);
                double cutoff=-work[n-1],sum=0;
                int ties=n;
                foreach(double v in x)if(v>cutoff)ties--;
                data=new double[n+1];indices=new int[n];
                int next=0;
                for(int i=0;i<length;i++)
                    if(x[i]>cutoff||x[i]==cutoff&&ties-- > 0){indices[next]=i;data[next++]=x[i];}
                    else sum+=x[i];
                data[n]=sum/(length-n);return;
            default:throw new ArgumentException(form.ToString());
        }
    }
    public void Restore(Span<double> result)
    {
        if(result.Length!=length)throw new ArgumentException("incompatible support");
        switch(kind)
        {
            case Form.Raw:data.CopyTo(result);return;
            case Form.Inherit:result.Clear();return;
            case Form.Peaks:case Form.Sparse:
                result.Fill(kind==Form.Peaks?data[^1]:0);
                for(int i=0;i<indices.Length;i++)result[indices[i]]=data[i];
                return;
            case Form.Runs:
                int start=0;
                for(int i=0;i<indices.Length;i++)
                {
                    result[start..indices[i]].Fill(data[i]);
                    start=indices[i];
                }
                return;
            case Form.Buckets:case Form.Mean:
                int count=length/data.Length;
                for(int i=0;i<data.Length;i++)result.Slice(i*count,count).Fill(data[i]);
                return;
            case Form.Centroid:
                // One bounded realization of the two moments. Interpolate between
                // the leftmost and rightmost feasible fills, never use hidden detail.
                double m=data[0],whole=Floor(m);
                double left=whole*(whole-1)/2+(m-whole)*whole;
                double span=m*(length-1)-2*left;
                double right=span<=1e-10?0:Clamp((data[1]-left)/span,0,1);
                for(int i=0;i<length;i++)
                    result[i]=(1-right)*Clamp(m-i,0,1)+right*Clamp(m-(length-1-i),0,1);
                return;
            default:throw new InvalidDataException();
        }
    }
}

static partial class Transit
{
    static string root="";
    static StreamWriter Csv(string name,string header)
    {
        var log=File.CreateText(Path.Combine(root,name+".csv"));log.WriteLine(header);return log;
    }
    internal static void Require(bool ok,string why)
    {
        if(!ok)throw new InvalidDataException(why);
    }
    internal static void Close(double actual,double expected,string why,double tolerance=1e-8)
        =>Require(Abs(actual-expected)<=tolerance*Max(1,Abs(expected)),$"{why} {actual} vs {expected}");
    static double Us(long ticks)=>ticks*1e6/Frequency;
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        root=args[0];Directory.CreateDirectory(root);
        using var timeout=new Timer(_=>Environment.FailFast("worker limit"),null,300000,Timeout.Infinite);
        switch(args[1])
        {
            case "pipe":Pipes();break;
            case "room":RoomsTest();break;
            case "time":Timings(int.Parse(args[2]));break;
            default:throw new ArgumentException(args[1]);
        }
    }
}
