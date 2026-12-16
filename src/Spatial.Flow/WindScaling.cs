using System.Diagnostics;
using System.Numerics;

namespace SpatialLab.Flow;

// Only the experimental scaling harness supplies this observer. A slab owns
// output slots, never the front, the obstacle masks or the recovery lifetime.
internal sealed class ScalingProbe(int slab,bool stream,bool uniform,bool capture,long start)
{
    internal readonly int Slab=slab;
    internal bool Structural {get;init;}
    internal InfluenceAudit? Influence {get;init;}
    internal Action<int,int[],double[]>? InspectWindow { get; init; }
    internal Action<int,AirSample[]>? FinalPlane { get; init; }
    internal readonly bool Stream=stream, Uniform=uniform, Capture=capture;
    internal readonly long Start=start;
    internal int Initial;
    internal long SplitTicks,ObserverTicks;
    internal ulong Hash=14695981039346656037UL;
    internal readonly List<FrontSample> Rows=[];
    internal AirSample[]? Reference;
    internal double MaxError;
    internal int[]? MergeAt;
    internal int Plane;
    internal long Resplits;
}

internal readonly record struct FrontSample(int K,int Active,int Units,int Smallest,int Open,int Still,int Uniform,
    int Peak,int Live,long Splits,long Merges,long Visits,long Sends,long Candidates,long Transfers,long Mixing,long Writes,
    double Flow,double Rejected,double Supplied,double Damped,double Sigma,double PeakSpeed,double Milliseconds);

internal sealed partial class WindSweep
{
    private void Observe(int k)
    {
        var p=probe!;
        if((k&15)==0 && Stopwatch.GetElapsedTime(p.Start).TotalSeconds>60) throw new Stop("elapsed limit");
        p.FinalPlane?.Invoke(k,field);
        p.InspectWindow?.Invoke(k,expiry,input);
        if(!p.Capture) return;
        long start=Stopwatch.GetTimestamp();
        TraceState();
        int units=uniform?n:0,smallest=uniform?1:8,area=uniform?n:0;
        foreach(var t in beams)
        {
            area+=t.Side*t.Side;
            smallest=Math.Min(smallest,t.Side);
            if(t.Side==1) units++;
        }
        if(area!=n) throw new InvalidOperationException("Partition area");
        int still=0,unchanged=0,open=0;
        double sum=0,squares=0,peak=0;
        var samples=field.AsSpan(Offset(k),n);
        for(int i=0;i<n;i++)
        {
            var a=samples[i];
            if(a.State==AirState.Unresolved || (a.State==AirState.Solid)!=Solid(i,k) ||
                (a.State==AirState.Solid && a.Velocity!=default) || !(a.Velocity.Length()<=4*speed+1e-6))
                throw new InvalidOperationException("Coverage or speed");
            if(p.Reference!=null)
            {
                var expected=p.Reference[k*n+i];
                if(a.State!=expected.State) throw new InvalidOperationException($"State mismatch {k} {i}");
                p.MaxError=Math.Max(p.MaxError,Vector3.Distance(expected.Velocity,a.Velocity));
            }
            if(a.State==AirState.Still) still++;
            if(a.State==AirState.Exposed && a.Velocity==Vector3.UnitZ) unchanged++;
            if(a.State!=AirState.Solid) open++;
            double q=a.Velocity.Z;
            sum+=q; squares+=q*q; peak=Math.Max(peak,q);
            void Mix(uint bits)=>p.Hash=unchecked((p.Hash^bits)*1099511628211UL);
            Mix((uint)a.State);
            Mix(BitConverter.SingleToUInt32Bits(a.Velocity.X));
            Mix(BitConverter.SingleToUInt32Bits(a.Velocity.Y));
            Mix(BitConverter.SingleToUInt32Bits(a.Velocity.Z));
        }
        var rejected=work.Inaccessible+work.Capacity;
        p.Rows.Add(new(k,work.OutletBeams,units,smallest,open,still,unchanged,work.PeakBeams,expiry.Count(u=>u>k),work.Splits,work.Merges,
            work.Visits,work.Sends,work.Candidates,work.Exchanges,work.MixingPlanes,work.Writes,
            work.Prescribed+work.Supplied-work.Damped-rejected,rejected,work.Supplied,work.Damped,
            Math.Sqrt(Math.Max(0,squares/n-sum*sum/n/n)),peak,(start-p.Start-p.ObserverTicks)*1000d/Stopwatch.Frequency));
        p.ObserverTicks+=Stopwatch.GetTimestamp()-start;
    }
}
