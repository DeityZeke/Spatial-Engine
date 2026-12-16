namespace SpatialLab.Flow;

public readonly record struct WindEvent(string Kind, GridPoint Cell, double Before, double After, int Steps);

internal sealed partial class WindSweep
{
    // Exclusive plane indices. Propagation across a face uses the old plane for both ends.
    private readonly int[] expiry = options.Local && options.Spread > 0 ? new int[box.Area] : [];
    private readonly int[] propagated = options.Local && options.Spread > 0 ? new int[box.Area] : [];

    private bool OpenWindows(int k)
    {
        if (filterWindows) return AdvanceWindows(k);
        bool any = false;
        if(liveRows.Length!=0) Array.Clear(liveRows);
        for (int i=0; i<n; i++)
        {
            if (expiry[i] != 0 && expiry[i] <= k) { expiry[i]=0; work.Expired++; }
            if (Solid(i,k))
            {
                if (expiry[i]!=0) { expiry[i]=0; work.Cut++; }
                continue;
            }
            if (k>0 && Solid(i,k-1))
            {
                expiry[i]=k+options.Spread;
                work.Starts++;
            }
            any |= expiry[i]>k;
            if(liveRows.Length!=0 && expiry[i]>k)
            {
                liveRows[i/w]|=1UL<<(i%w);
                work.MaskWrites++;
            }
        }
        return any;
    }

    private void Event(string kind,int i,int k,double before,double after,int steps)
    {
        capture?.Emit(kind=="cue"?Mark.Cue:Mark.Restore,i,k,before:before,after:after,steps:steps);
        if (options.Audit) work.Events.Add(new(kind,box.Cell(box.X+i%w,box.Y+i/w,k),before,after,steps));
    }

    // Reuse the front's distance and queue storage after normal offers have advanced.
    // A lane behind an intervening wall cannot seed or participate in a path.
    private void LocalCue(int k)
    {
        for (int d=1; d<=options.Upstream && k+d+1<box.Length; d++)
        {
            int obstacle=k+d+1;
            if (!occupied[obstacle]) continue;
            int count=filterCue?Project(k,obstacle):0;
            if(!filterCue) for (int i=0; i<n; i++)
            {
                distance[i]=0;
                for (int z=k; z<=obstacle; z++)
                {
                    work.Lookups++;
                    if (!Solid(i,z)) continue;
                    if (z==obstacle)
                    {
                        distance[i]=Inf;
                        active[count++]=i;
                    }
                    else distance[i]=-1;
                    break;
                }
            }
            for (int r=1; r<=options.Reach; r++)
            {
                bool update=false;
                for (int a=0; a<count; a++)
                {
                    int i=active[a];
                    if (distance[i]!=Inf) continue;
                    for (int f=0; f<4; f++)
                    {
                        if (Dist(i,f)!=r-1) continue;
                        distance[i]=r;
                        update=true;
                        break;
                    }
                }
                if (!update) break;
            }
            for (int a=0; a<count; a++)
            {
                int i=active[a];
                if (distance[i]==Inf) continue;
                work.EligibleApproach++;
                var prior=field[Offset(k)+i];
                var v=box.Local(prior.Velocity);
                if (v.Z<=0) continue;
                int dx=0,dy=0,paths=0;
                for (int f=0; f<4; f++)
                {
                    if (Dist(i,f)!=distance[i]-1) continue;
                    paths++;
                    if (f<2) dx+=f==0?-1:1;
                    else dy+=f==2?-1:1;
                }
                double blend=1.0/(1<<d), amount=blend*v.Z/paths;
                var sample=Value(v.X*(1-blend)+amount*dx,v.Y*(1-blend)+amount*dy,v.Z*(1-blend),true);
                field[Offset(k)+i]=sample;
                work.CueWrites++;
                if (sample.Velocity==prior.Velocity) continue;
                work.Adjusted++;
                Event("cue",i,k,v.Z,box.Local(sample.Velocity).Z,d);
            }
        }
    }
}
