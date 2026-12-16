using System.Diagnostics;

namespace SpatialLab.Flow;

public readonly record struct WindPlane(int K, int Beams, int Area, int Units, int Fours, int Sixteens,
    int SixtyFours, long Visits, long Edges, double Supply, double Damping, double Rejected);

internal sealed partial class WindSweep
{
    private int lastExit = -100;
    private bool mixing;
    private readonly bool structural=probe?.Structural==true;
    private readonly double[] exchange = options.Spread == 0 ? [] : new double[box.Area];
    private readonly double[] cueX = options.Spread == 0 ? [] : new double[box.Area];
    private readonly double[] cueY = options.Spread == 0 ? [] : new double[box.Area];

    // Freeze the entire incoming plane. Each edge contributes two opposite ledger entries.
    private void Exchange(int k)
    {
        long start = options.Detail ? Stopwatch.GetTimestamp() : 0;
        ClearExchange();
        long cleared=work.Windows!=null?Stopwatch.GetTimestamp():0;
        bool diagnostic=options.Detail || options.Audit;
        work.MixingPlanes++;
        work.Scanned+=n;
        if(liveRows.Length==0) work.Candidates+=2*n-w-h;
        if (options.Local && !filterExpiry) expiry.CopyTo(propagated,0);
        if(work.Windows is {} profile) checked
        {
            profile.ClearTicks+=cleared-start;
            profile.CopyTicks+=Stopwatch.GetTimestamp()-cleared;
        }
        long eligibleBefore=work.Edges+work.Inactive;
        bool Eligible(int i) => !Solid(i,k) && !Solid(i,k+1);
        void Pair(int i,int j,double[] cue)
        {
            if (!Eligible(j)) return;
            if (options.Local && expiry[i]==0 && expiry[j]==0) { work.Inactive++; return; }
            work.Edges++;
            double difference = input[i]-input[j];
            // Structural sharing uses frozen upstream support, including equal fed
            // lanes. Never refresh a deadline from the current plane here.
            bool legacyTransfer=Math.Abs(difference)>1e-9;
            bool share=structural ? input[i]>0 || input[j]>0 : legacyTransfer;
            probe?.Influence?.Face(i,j,share);
            if (options.Local && share)
            {
                propagated[i]=Math.Max(propagated[i],expiry[j]);
                propagated[j]=Math.Max(propagated[j],expiry[i]);
            }
            if (structural ? difference==0 : !legacyTransfer)
            {
                if (difference==0) work.Equal++; else work.Tiny++;
                return;
            }
            double transfer = options.ExchangeDivisor==0 ? difference/8 : difference/options.ExchangeDivisor;
            if (diagnostic)
                work.Magnitudes[Math.Abs(transfer) switch { <=1e-9=>0, <=1e-6=>1, <=1e-3=>2, <=.01=>3, <=.1=>4, _=>5 }]++;
            if(probe?.Influence?.Transfer is {} perturb) transfer=perturb(k,i,j,transfer);
            capture?.Emit(Mark.Exchange,transfer>0?i:j,k,other:transfer>0?j:i,before:difference,after:Math.Abs(transfer));
            exchange[i] -= transfer;
            exchange[j] += transfer;
            cue[i] += transfer;
            cue[j] += transfer;
            work.Transferred += Math.Abs(transfer);
            work.Exchanges++;
        }
        long pairStart=options.Detail ? Stopwatch.GetTimestamp():0;
        if(liveRows.Length!=0)
        {
            Discover(k);
            if(options.Detail)
            {
                long now=Stopwatch.GetTimestamp();
                work.CandidateTicks+=now-pairStart;
                pairStart=now;
            }
            for(int y=0;y<h;y++)
            {
                ulong xEdges=ownersX[y],yEdges=ownersY[y];
                for(ulong owners=xEdges|yEdges;owners!=0;owners&=owners-1)
                {
                    int x=System.Numerics.BitOperations.TrailingZeroCount(owners);
                    int i=y*w+x;
                    if((xEdges&(1UL<<x))!=0) Pair(i,i+1,cueX);
                    if((yEdges&(1UL<<x))!=0) Pair(i,i+w,cueY);
                }
            }
        }
        else for (int i=0;i<n;i++)
        {
            if (!Eligible(i)) continue;
            if (i%w+1<w) Pair(i,i+1,cueX);
            if (i+w<n) Pair(i,i+w,cueY);
        }

        long restoreStart=options.Detail ? Stopwatch.GetTimestamp():0;
        long restored=work.Recovery;
        work.GeometryRejected+=2*n-w-h-(work.Edges+work.Inactive-eligibleBefore);
        Span<ulong> roof = stackalloc ulong[64];
        if (options.Local)
        {
            ulong cover=0;
            for (int y=h-1;y>=0;y--)
            {
                roof[y]=cover;
                cover|=solids[k*h+y];
            }
        }
        bool exposed = options.Exterior && !occupied[k];
        int remaining = options.Spread-(k-lastExit);
        double residual = 0;
        if(filterRecovery)
        {
            RecoveryRows();
            for(int y=0;y<h;y++)
                for(ulong lanes=ownersX[y];lanes!=0;lanes&=lanes-1)
                    Apply(y*w+System.Numerics.BitOperations.TrailingZeroCount(lanes),roof[y]);
        }
        else for(int i=0;i<n;i++) Apply(i,options.Local?roof[i/w]:0);

        void Apply(int i,ulong cover)
        {
            if (!Eligible(i)) return;
            if (options.Local)
            {
                int end=propagated[i];
                // Only eligible pair endpoints can receive a nonzero value.
                // Clear even when the incoming maximum does not extend self.
                if(filterExpiry && end!=0)
                {
                    propagated[i]=0;
                    if(work.Windows is {} stats) checked { stats.Contributions++; }
                }
                if (end>expiry[i])
                {
                    if (expiry[i]==0) work.Starts++; else work.Resets++;
                    if(filterWindows && expiry[i]==0)
                    {
                        liveRows[i/w]|=1UL<<(i%w);
                        work.MaskWrites++;
                    }
                    expiry[i]=end;
                }
                if (expiry[i]==0) return;
                remaining=expiry[i]-k;
                exposed=options.Exterior && (cover & (1UL<<(i%w)))==0;
            }
            double before = input[i], mixed = before+exchange[i];
            residual += mixed-before;
            if (before==0) work.Expanded += mixed;
            bool restore = exposed && mixed>0;
            double q = !restore ? mixed : remaining==1 ? speed : mixed+(speed-mixed)/remaining;
            if (q!=mixed)
            {
                work.Recovery++;
                if (exchange[i]==0 && cueX[i]==0 && cueY[i]==0) work.RecoveryOnly++;
                Event("recovery",i,k,mixed,q,remaining);
            }
            if (q > mixed) work.Supplied += q-mixed;
            else work.Damped += mixed-q;
            bool reset = restore && remaining==1;
            work.Windows?.Eligibility(i,remaining,exposed,restore,reset,changed[i],exchange[i]);
            probe?.Influence?.Recovery(i,expiry[i],exposed,restore,exchange[i],q-mixed);
            if (reset) cueX[i] = cueY[i] = 0;
            if (q==before && cueX[i]==0 && cueY[i]==0 && !(reset && changed[i])) return;
            work.Modified++;
            halo[i/w] |= 1UL << (i%w);
            input[i] = q;
            changed[i] = !reset;
        }
        work.ExchangeResidual += Math.Abs(residual);
        if(work.Recovery!=restored) work.RestoringPlanes++;
        if (options.Detail)
        {
            long now=Stopwatch.GetTimestamp();
            work.MixTicks+=now-start;
            work.PairTicks+=restoreStart-pairStart;
            work.RestoreTicks+=now-restoreStart;
        }
    }

    private AirSample Outgoing(int i,int k,double normal)
    {
        double x=cueX[i], y=cueY[i];
        bool Closed(int d)
        {
            int j=Neighbor(i,d);
            return j<0 || Solid(j,k) || Solid(j,k+1);
        }
        if (x!=0 && Closed(x<0?0:1)) x=0;
        if (y!=0 && Closed(y<0?2:3)) y=0;
        double transverse=x*x+y*y, budget=Math.Max(0,16*speed*speed-normal*normal);
        if (transverse>budget)
        {
            double f=Math.Sqrt(budget/transverse);
            x*=f;
            y*=f;
        }
        return Value(x,y,normal,changed[i]);
    }

    private void TracePlane(int start,int end,long visits,long edges)
    {
        if(uniform)
        {
            work.PeakBeams=work.OutletBeams=n;
            return;
        }
        work.OutletBeams = beams.Count;
        work.BeamPlanes += (end-start)*beams.Count;
        work.PeakBeams = Math.Max(work.PeakBeams,beams.Count);
        if (!options.Audit) return;
        int a=0,b=0,c=0,d=0;
        foreach (var tile in beams)
            switch(tile.Side)
            {
                case 1: a++; break;
                case 2: b++; break;
                case 4: c++; break;
                case 8: d++; break;
            }
        for(int k=start;k<end;k++)
            work.Planes.Add(new(k,beams.Count,a+4*b+16*c+64*d,a,b,c,d,
                k==start?work.Visits-visits:0,work.Edges-edges,work.Supplied,work.Damped,
                work.Inaccessible+work.Capacity+work.EarlyRejected));
    }
}
