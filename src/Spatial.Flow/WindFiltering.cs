using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Flow;

[Flags]
internal enum ScalarFilter { F0=0, FX=1, FA=2, FXA=3 }

internal sealed partial class WindSweep
{
    private readonly bool filterCue=(options.Filter & ScalarFilter.FA)!=0;
    private readonly ulong[] liveRows=(options.Filter & ScalarFilter.FX)!=0 && options.Spread>0 ? new ulong[box.Height] : [];
    private readonly ulong[] ownersX=(options.Filter & ScalarFilter.FX)!=0 && options.Spread>0 ? new ulong[box.Height] : [];
    private readonly ulong[] ownersY=(options.Filter & ScalarFilter.FX)!=0 && options.Spread>0 ? new ulong[box.Height] : [];

    // Use the frozen expiry plane, before any transfers. Each edge belongs
    // to its smaller row-major index, including inactive owners of active neighbors.
    private void Discover(int k)
    {
        ulong valid=w==64?ulong.MaxValue:(1UL<<w)-1;
        ulong Open(int y)=>valid & ~(solids[k*h+y] | (k+1<box.Length?solids[(k+1)*h+y]:0));
        long possible=0,count=0;
        ulong upper=Open(0);
        for(int y=0;y<h;y++)
        {
            ulong here=upper;
            upper=y+1<h?Open(y+1):0;
            ulong right=here & (here>>1),up=here & upper;
            ulong live=liveRows[y];
            ownersX[y]=right & (live | (live>>1));
            ownersY[y]=up & (live | (y+1<h?liveRows[y+1]:0));
            possible+=BitOperations.PopCount(right)+BitOperations.PopCount(up);
            count+=BitOperations.PopCount(ownersX[y])+BitOperations.PopCount(ownersY[y]);
        }
        work.MaskReads+=h*(k+1<box.Length?2:1);
        work.MaskWrites+=2*h;
        work.Inactive+=possible-count;
        work.Candidates+=count;
    }

    private int Project(int k,int obstacle)
    {
        // Keep blocked intermediates at -1 for the accessibility pass.
        // A clear lane outside the projection is a legitimate distance-zero neighbor.
        Array.Clear(distance);
        int count=0;
        for(int y=0;y<h;y++)
        {
            ulong blocked=0;
            for(int z=k;z<obstacle;z++) blocked|=solids[z*h+y];
            ulong hits=solids[obstacle*h+y] & ~blocked;
            for(;blocked!=0;blocked&=blocked-1)
                distance[y*w+BitOperations.TrailingZeroCount(blocked)]=-1;
            for(;hits!=0;hits&=hits-1)
            {
                int i=y*w+BitOperations.TrailingZeroCount(hits);
                distance[i]=Inf;
                active[count++]=i;
            }
        }
        work.Lookups+=(obstacle-k+1)*h;
        work.Enumerated+=count;
        return count;
    }
    private void TraceState()
    {
        ulong h0=work.TransitionHash;
        for(int i=0;i<n;i++)
        {
            ulong bits=BitConverter.DoubleToUInt64Bits(input[i]);
            h0=unchecked((h0^bits)*1099511628211UL);
            h0=unchecked((h0^(ulong)(expiry.Length==0?0:expiry[i])^(changed[i]?1UL<<32:0))*1099511628211UL);
            if(input[i]<0) work.Negative++;
        }
        work.TransitionHash=h0;
    }
}
