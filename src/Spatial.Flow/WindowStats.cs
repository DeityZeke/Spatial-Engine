using System.Diagnostics;
using System.Numerics;

namespace SpatialLab.Flow;

// Opt-in only. Histograms refer to completed merge/split pairs at one
// aligned footprint and level. Unsplit merges are right censored.
internal sealed class WindowStats(int area,bool adaptive)
{
    public long Active,WindowVisits,RestoreVisits,WindowSkipRows,RestoreSkipRows,ClearedRows,Contributions;
    public long ClearTicks,CopyTicks,WindowMaskTicks,RecoveryMaskTicks;
    public long Eligible,Exposed,PositiveExposed,FinalSteps,ResetOnly;
    public ulong EligibilityHash;
    public long Continues,ContinuedCells,Repeated,KnownNext,KnownBeyond;
    public readonly long[] SplitLag=new long[2049];
    private readonly bool[] seen=adaptive?new bool[3*area]:[];

    internal void Mask(long start,ulong[] masks,bool restore)
    {
        long ticks=Stopwatch.GetTimestamp()-start;
        checked
        {
            if(restore) RecoveryMaskTicks+=ticks; else WindowMaskTicks+=ticks;
            foreach(ulong bits in masks)
                if(restore){ RestoreVisits+=BitOperations.PopCount(bits); if(bits==0) RestoreSkipRows++; }
                else { WindowVisits+=BitOperations.PopCount(bits); if(bits==0) WindowSkipRows++; }
        }
    }

    internal void ObserveOpen(int[] expiry,ulong[] live,int k,int w,bool filtered)
    {
        checked
        {
            if(!filtered) WindowVisits+=expiry.Length;
            for(int i=0;i<expiry.Length;i++)
            {
                if(expiry[i]>k) Active++;
                if(((live[i/w]>>(i%w))&1)!=(expiry[i]>k?1UL:0))
                    throw new InvalidOperationException("Stale live mask");
            }
        }
    }

    internal void Eligibility(int i,int remaining,bool exposed,bool restore,bool reset,bool changed,double delta)
    {
        checked
        {
            Eligible++;
            if(exposed) Exposed++;
            if(restore) PositiveExposed++;
            if(reset) FinalSteps++;
            if(reset && changed && delta==0) ResetOnly++;
        }
        EligibilityHash=unchecked((EligibilityHash^((ulong)(uint)i<<16)^(uint)remaining^
            (exposed?256UL:0)^(restore?512UL:0))*1099511628211UL);
    }

    internal void Continuation(int s)
    {
        checked { Continues++; ContinuedCells+=s*s; }
    }

    internal void Split(int[] stamps,int site,int k,int i,int s,ulong[] solids,int w,int h)
    {
        if(stamps[site]==0) return;
        int lag=k+1-stamps[site];
        stamps[site]=0;
        checked
        {
            SplitLag[lag]++;
            if(lag!=1) return;
            if(seen[site]) Repeated++;
            seen[site]=true;
            ulong bits=((1UL<<s)-1)<<(i%w);
            bits|=(bits<<1)|(bits>>1);
            for(int z=k;z<=k+1 && z*h<solids.Length;z++)
                for(int y=Math.Max(0,i/w-1);y<Math.Min(h,i/w+s+1);y++)
                    if((solids[z*h+y]&bits)!=0)
                    {
                        if(z==k) KnownNext++; else KnownBeyond++;
                        return;
                    }
        }
    }
}
