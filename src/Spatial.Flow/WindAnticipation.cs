namespace SpatialLab.Flow;

internal sealed partial class WindSweep
{
    // Only on clear upstream planes. The first intervening obstacle plane ends the window.
    private bool Anticipate(int k)
    {
        int f = k+1;
        while (f < box.Length-1 && f-k <= options.Upstream && !occupied[f+1]) f++;
        if (f >= box.Length-1 || f-k > options.Upstream) return false;
        for (int i = 0; i < n; i++)
        {
            distance[i] = Solid(i,f+1) ? Inf : 0;
            work.Lookups++;
        }
        for (int r = 1; r <= options.Reach; r++)
        {
            for (int i = 0; i < n; i++)
            {
                next[i] = distance[i];
                if (distance[i] != Inf) continue;
                work.Updates++;
                for (int d = 0; d < 4; d++)
                {
                    work.Lookups++;
                    if (Dist(i,d) == r-1) { next[i] = r; break; }
                }
            }
            next.CopyTo(distance,0);
        }

        Array.Clear(sends);
        double a = 1.0/(1<<(f-k));
        // Reuse next as a departure mask. All intervening cross sections are proved empty.
        for (int i = 0; i < n; i++)
        {
            int mask = 0;
            if (distance[i] is > 0 and < Inf)
                for (int d = 0; d < 4; d++) if (Dist(i,d) == distance[i]-1) mask |= 1<<d;
            next[i] = mask;
            if (options.BlendOnly || mask == 0) continue;
            for (int d = 0; d < 4; d++)
            {
                if ((mask & (1<<d)) == 0) continue;
                sends[4*i+d] = input[i]*a/System.Numerics.BitOperations.PopCount((uint)mask);
                work.EarlySent += sends[4*i+d];
                work.EarlySends++;
            }
        }
        for (int i = 0; i < n; i++)
        {
            Visit();
            int mask = next[i];
            double blend = mask == 0 ? 0 : a;
            input[i] *= options.BlendOnly ? 1 : 1-blend;
            Gather(i);
            double passed = Math.Min(total[i],4*speed);
            work.EarlyRejected += total[i]-passed;
            int branches = System.Numerics.BitOperations.PopCount((uint)mask);
            double scale = passed*blend/Math.Max(1,branches);
            int dx = ((mask>>1)&1)-(mask&1), dy = ((mask>>3)&1)-((mask>>2)&1);
            changed[i] |= mask != 0;
            field[k*n+i] = Value(dx*scale,dy*scale,passed*(1-blend),changed[i]);
            work.Writes++;
            input[i] = passed;
        }
        return true;
    }
}
