using System.Diagnostics;
using System.Numerics;

namespace SpatialLab.Flow;

[Flags]
internal enum WindowMode { FXA=0, R=1, E=2, W=4, C=R|E|W }

internal sealed partial class WindSweep
{
    private readonly bool filterRecovery=(options.Windows & WindowMode.R)!=0;
    private readonly bool filterExpiry=(options.Windows & WindowMode.E)!=0;
    private readonly bool filterWindows=(options.Windows & WindowMode.W)!=0;
    private ulong dirty;

    // Before discovery, X owner storage is free. No non-live lane can
    // become active here except at a solid-to-air transition.
    private bool AdvanceWindows(int k)
    {
        long t=work.Windows!=null?Stopwatch.GetTimestamp():0;
        for(int y=0;y<h;y++)
        {
            int row=k*h+y;
            ownersX[y]=liveRows[y] | (k==0?0:solids[row-h] & ~solids[row]);
        }
        work.Windows?.Mask(t,ownersX,false);
        bool any=false;
        for(int y=0;y<h;y++)
        {
            ulong live=0,solid=solids[k*h+y],prior=k==0?0:solids[(k-1)*h+y];
            for(ulong lanes=ownersX[y];lanes!=0;lanes&=lanes-1)
            {
                int x=BitOperations.TrailingZeroCount(lanes);
                ulong bit=1UL<<x;
                ref int end=ref expiry[y*w+x];
                if(end!=0 && end<=k){ end=0; work.Expired++; }
                if((solid&bit)!=0)
                {
                    if(end!=0){ end=0; work.Cut++; }
                    continue;
                }
                if((prior&bit)!=0){ end=k+options.Spread; work.Starts++; }
                if(end>k) live|=bit;
            }
            liveRows[y]=live;
            any|=live!=0;
        }
        work.MaskWrites+=2L*h;
        return any;
    }

    // Every nonzero contribution is at an owner or its positive neighbor.
    // Reuse ownersX only after all frozen pairs have been consumed.
    private void RecoveryRows()
    {
        long t=work.Windows!=null?Stopwatch.GetTimestamp():0;
        for(int y=0;y<h;y++)
        {
            ulong right=ownersX[y],up=ownersY[y];
            if((right|up)!=0) dirty|=1UL<<y;
            if(up!=0) dirty|=1UL<<(y+1);
            ownersX[y]=liveRows[y]|right|(right<<1)|up|(y>0?ownersY[y-1]:0);
        }
        work.MaskWrites+=h;
        work.Windows?.Mask(t,ownersX,true);
    }

    private void ClearExchange()
    {
        int rows=h;
        if(!filterRecovery || BitOperations.PopCount(dirty)==h)
        {
            Array.Clear(exchange);
            Array.Clear(cueX);
            Array.Clear(cueY);
        }
        else
        {
            rows=BitOperations.PopCount(dirty);
            for(ulong bits=dirty;bits!=0;bits&=bits-1)
            {
                int i=BitOperations.TrailingZeroCount(bits)*w;
                Array.Clear(exchange,i,w);
                Array.Clear(cueX,i,w);
                Array.Clear(cueY,i,w);
            }
        }
        dirty=0;
        if(work.Windows is {} stats) checked { stats.ClearedRows+=rows; }
    }
}
