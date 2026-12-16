using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Flow;

internal sealed partial class WindSweep(WindBox box, OccupancyView geometry, double speed, SweepOptions options, SweepWork work, ScalingProbe? probe=null,WindCapture? capture=null)
{
    private readonly int w = box.Width, h = box.Height, n = box.Area;
    private readonly ulong[] solids = new ulong[box.Height * box.Length];
    private readonly bool[] occupied = new bool[box.Length + 1];
    private readonly ulong[] halo = new ulong[box.Height];
    private readonly AirSample[] field = new AirSample[checked(box.Area * (probe?.Slab ?? box.Length))];
    private readonly double[] input = new double[box.Area], total = new double[box.Area];
    private readonly bool[] changed = new bool[box.Area];
    private readonly int[] distance = new int[box.Area], next = new int[box.Area], sizeAt = new int[probe?.Uniform==true?0:box.Area];
    private readonly int[] active = new int[box.Area];
    private readonly double[] sends = new double[box.Area * 4];
    private readonly bool uniform = probe?.Uniform==true;
    private readonly List<Tile> beams = new(probe?.Uniform==true?0:box.Area), pieces = new(probe?.Uniform==true?0:box.Area);
    private int Offset(int k)=>probe is {Stream:true} ? (k%probe.Slab)*n : k*n;
    private readonly record struct Tile(int Index, int Side);
    private const int Inf = 99;

    private sealed class Stop(string reason) : Exception(reason);
    public AirSample[] Build()
    {
        try
        {
            // Array payloads only, excluding headers, the published field and optional audit output.
            work.ScratchBytes = 8L*(solids.Length+halo.Length+3*exchange.Length)+occupied.Length+
                (2*8+1+4*4+4*8)*n + 8L*(beams.Capacity+pieces.Capacity+expiry.Length);
            work.ScratchBytes+=24L*liveRows.Length;
            if (options.Detail || options.Audit) work.Magnitudes = new long[6];
            long evidenceStart = options.Detail ? Stopwatch.GetTimestamp() : 0;
            for (int z = 0; z < box.Length; z += 8)
                for (int y = box.Y & ~7; y < box.Y + h; y += 8)
                    for (int x = box.X & ~7; x < box.X + w; x += 8) Classify(x,y,z,8);
            if (options.Detail) work.EvidenceTicks = Stopwatch.GetTimestamp()-evidenceStart;
            Array.Fill(input,speed);
            int initial = options.Layout == BeamLayout.Fine ? 1 : 8;
            for (int y = box.Y & -initial; !uniform && y < box.Y+h; y += initial)
                for (int x = box.X & -initial; x < box.X+w; x += initial) Cover(x,y,initial);
            if(capture!=null) foreach(var t in beams) capture.Emit(Mark.Inlet,t.Index,0,t.Side,before:speed);
            for (int k = 0; k < box.Length;)
            {
                if(probe!=null && k==0) probe.Initial=uniform?n:beams.Count;
                long visitsBefore = work.Visits, edgesBefore = work.Edges;
                if (options.Local)
                {
                    if(probe is {Capture:true}) probe.Plane=k;
                    long windowStart=options.Detail?Stopwatch.GetTimestamp():0;
                    mixing = options.Spread > 0 && OpenWindows(k);
                    if(options.Detail) work.WindowTicks+=Stopwatch.GetTimestamp()-windowStart;
                    work.Windows?.ObserveOpen(expiry,liveRows,k,w,filterWindows);
                    probe?.Influence?.Start(k,input,expiry);
                    if (occupied[k] || occupied[k+1] || mixing) Front(k);
                    else if(uniform)
                    {
                        int offset=Offset(k);
                        for(int i=0;i<n;i++) field[offset+i]=Value(0,0,input[i],changed[i]);
                        work.Writes+=n;
                        work.Gaps++;
                    }
                    else
                    {
                        foreach (var tile in beams) Continue(tile,k,k+1);
                        work.Gaps++;
                    }
                    if (options.Upstream > 0)
                    {
                        long beginCue=options.Detail?Stopwatch.GetTimestamp():0;
                        LocalCue(k);
                        if(options.Detail) work.CueTicks+=Stopwatch.GetTimestamp()-beginCue;
                    }
                    if(options.Audit)
                    {
                        if(filterExpiry && propagated.Any(end=>end!=0))
                            throw new InvalidOperationException("Unconsumed contribution");
                        TraceState();
                    }
                    TracePlane(k,k+1,visitsBefore,edgesBefore);
                    if(probe!=null) Observe(k);
                    k++;
                    continue;
                }
                if (options.Spread > 0 && k > 0 && occupied[k-1])
                    for (int y = 0; y < h; y++)
                        if ((solids[(k-1)*h+y] & ~solids[k*h+y]) != 0) { lastExit = k; break; }
                int age = k - lastExit + 1;
                if (!occupied[k] && !occupied[k+1] && options.Upstream > 0 && Anticipate(k))
                {
                    TracePlane(k,k+1,visitsBefore,edgesBefore);
                    if(probe!=null) Observe(k);
                    k++;
                    continue;
                }
                mixing = age <= options.Spread;
                if (occupied[k] || occupied[k+1] || mixing)
                {
                    long begin = options.Detail ? Stopwatch.GetTimestamp() : 0;
                    Front(k);
                    TracePlane(k,k+1,visitsBefore,edgesBefore);
                    if(probe!=null) Observe(k);
                    k++;
                    if (options.Detail) work.FrontTicks += Stopwatch.GetTimestamp()-begin;
                    continue;
                }
                int end = k+1;
                while (options.Upstream == 0 && end < box.Length && !occupied[end+1]) end++;
                long clearStart = options.Detail ? Stopwatch.GetTimestamp() : 0;
                foreach (var tile in beams) Continue(tile,k,end);
                if (options.Detail) work.ClearTicks += Stopwatch.GetTimestamp()-clearStart;
                work.Gaps += end-k;
                TracePlane(k,end,visitsBefore,edgesBefore);
                k = end;
            }
            if(capture!=null) foreach(var t in beams) capture.Emit(Mark.Outlet,t.Index,box.Length,t.Side,before:input[t.Index]);
            if(uniform) { foreach(double q in input) work.Outlet+=q; }
            else foreach (var tile in beams) work.Outlet += input[tile.Index]*tile.Side*tile.Side;
            foreach (int until in expiry) if (until != 0) work.Live++;
            return field;
        }
        catch (Stop stop)
        {
            capture?.Emit(Mark.Unknown,0,0);
            work.Failure = stop.Message;
            work.Unresolved = work.Prescribed;
            work.Capacity = work.Inaccessible = work.Outlet = 0;
            work.Supplied = work.Damped = work.EarlyRejected = work.Expanded = work.Transferred = 0;
            work.Planes.Clear();
            work.Routes.Clear();
            return [];
        }
    }

    private bool Inside(int x,int y,int z,int s) =>
        x >= box.X && x+s <= box.X+w && y >= box.Y && y+s <= box.Y+h && z+s <= box.Length;
    private bool Outside(int x,int y,int z,int s) =>
        x+s <= box.X || x >= box.X+w || y+s <= box.Y || y >= box.Y+h || z >= box.Length;

    private void Classify(int x,int y,int z,int s)
    {
        if (Outside(x,y,z,s)) return;
        if (Inside(x,y,z,s))
        {
            if (++work.Queries > (probe==null?1<<20:64000000)) throw new Stop("query budget");
            var grid = box.Cell(x,y,z);
            var state = RegionOccupancy.Unresolved;
            if (s == 1)
            {
                work.FineReads++;
                state = geometry.GetCell(grid) switch
                {
                    PointOccupancy.Empty => RegionOccupancy.Empty,
                    PointOccupancy.Occupied => RegionOccupancy.Full,
                    _ => throw new Stop("unavailable")
                };
            }
            else
            {
                var lattice = geometry.Lattice;
                var address = lattice.ResolveFinest(grid,lattice.MaxDepth-BitOperations.Log2((uint)s));
                var proof = geometry.Classify(address,maxWork:options.ProofBudget);
                if (proof.Stop == QueryStop.WorkBudget) throw new Stop("proof budget");
                state = proof.Occupancy;
            }
            if (state is RegionOccupancy.Empty or RegionOccupancy.Full)
            {
                work.Classified += s*s*s;
                if (state == RegionOccupancy.Empty) return;
                for (int k = z; k < z+s; k++)
                {
                    occupied[k] = true;
                    for (int j = y; j < y+s; j++) solids[k*h+j-box.Y] |= ((1UL<<s)-1) << (x-box.X);
                }
                return;
            }
        }
        int a = s/2;
        for (int i = 0; i < 8; i++) Classify(x+(i&1)*a,y+((i>>1)&1)*a,z+(i>>2)*a,a);
    }

    private void Cover(int x,int y,int s)
    {
        if (Outside(x,y,0,s)) return;
        if (Inside(x,y,0,s)) { beams.Add(new(x-box.X+(y-box.Y)*w,s)); return; }
        int a = s/2;
        Cover(x,y,a); Cover(x+a,y,a); Cover(x,y+a,a); Cover(x+a,y+a,a);
    }

    private void Visit()
    {
        if (++work.Visits > (probe==null?1<<22:64000000)) throw new Stop("beam budget");
    }

    private bool Solid(int i,int k) => k < box.Length && (solids[k*h+i/w] & (1UL<<(i%w))) != 0;

    private AirSample Value(double x,double y,double z,bool modified)
    {
        Vector3 v = box.World(new((float)x,(float)y,(float)z));
        static double Norm(Vector3 a) => Math.Sqrt((double)a.X*a.X+(double)a.Y*a.Y+(double)a.Z*a.Z);
        if (Norm(v) > 4*speed)
        {
            float m = MathF.Max(MathF.Abs(v.X),MathF.Max(MathF.Abs(v.Y),MathF.Abs(v.Z)));
            float Fix(float c) => Math.Abs(c) == m ? MathF.CopySign(MathF.BitDecrement(m),c) : c;
            v = new(Fix(v.X),Fix(v.Y),Fix(v.Z));
        }
        if (!(Norm(v) <= 4*speed)) throw new ArithmeticException();
        return new(v,v == default ? AirState.Still : modified ? AirState.Modified : AirState.Exposed);
    }

    private void Continue(Tile tile,int start,int end)
    {
        Visit();
        int i = tile.Index, s = tile.Side;
        long writeStart = options.Detail ? Stopwatch.GetTimestamp() : 0;
        capture?.Emit(Mark.Pass,i,start,s,before:input[i],steps:end-start);
        work.Windows?.Continuation(s);
        var sample = Value(0,0,input[i],changed[i]);
        for (int k = start; k < end; k++)
        {
            if (s == 1) field[Offset(k)+i] = sample;
            else for (int r = 0; r < s; r++) field.AsSpan(Offset(k)+i+r*w,s).Fill(sample);
        }
        work.Writes += (end-start)*s*s;
        if (options.Detail) work.WriteTicks += Stopwatch.GetTimestamp()-writeStart;
    }

    private void Split(Tile tile,int k)
    {
        Visit();
        int i = tile.Index, s = tile.Side;
        ulong bits = ((1UL<<s)-1) << (i%w);
        for (int r = i/w; r < i/w+s; r++)
        {
            if ((halo[r]&bits) == 0) continue;
            if (s == 1) break;
            if(probe?.MergeAt is {} merged && probe.Plane>0 &&
                merged[(s==2?0:s==4?n:2*n)+i]==probe.Plane) probe.Resplits++;
            if (work.Windows is {} stats && probe?.MergeAt is {} stamps)
                stats.Split(stamps,(s==2?0:s==4?n:2*n)+i,probe.Plane,i,s,solids,w,h);
            capture?.Emit(Mark.Split,i,k,s);
            work.Splits++;
            int a = s/2;
            Split(new(i,a),k); Split(new(i+a,a),k); Split(new(i+a*w,a),k); Split(new(i+a*w+a,a),k);
            return;
        }
        pieces.Add(tile);
    }

    private void Merge(int k)
    {
        Array.Clear(sizeAt);
        foreach (var t in beams) sizeAt[t.Index] = t.Side;
        for (int s = 1; s <= 4; s *= 2)
        {
            foreach (var t in beams)
            {
                int i = t.Index, x = i%w, y = i/w;
                if (sizeAt[i] != s || ((x+box.X)|(y+box.Y)) % (2*s) != 0 ||
                    x+2*s > w || y+2*s > h) continue;
                Visit();
                bool Same(int j) => sizeAt[j] == s && input[j] == input[i] && changed[j] == changed[i];
                if (!Same(i+s) || !Same(i+s*w) || !Same(i+s*w+s)) continue;
                for (int r = y; r < y+2*s; r++)
                    if (k+1 < box.Length && (solids[(k+1)*h+r] & (((1UL<<(2*s))-1)<<x)) != 0) goto blocked;
                sizeAt[i] = 2*s;
                sizeAt[i+s] = sizeAt[i+s*w] = sizeAt[i+s*w+s] = 0;
                if(probe?.MergeAt is {} merged) merged[(s==1?0:s==2?n:2*n)+i]=k+1;
                capture?.Emit(Mark.Merge,i,k+1,2*s);
                work.Merges++;
                blocked:;
            }
        }
        pieces.Clear();
        foreach (var t in beams)
            if (sizeAt[t.Index] != 0) pieces.Add(new(t.Index,sizeAt[t.Index]));
        beams.Clear();
        beams.AddRange(pieces);
    }

    private int Neighbor(int i,int d) => d switch
    {
        0 => i%w == 0 ? -1 : i-1, 1 => i%w == w-1 ? -1 : i+1,
        2 => i < w ? -1 : i-w, _ => i >= n-w ? -1 : i+w
    };

    private int Dist(int i,int d)
    {
        work.NeighborChecks++;
        int j = Neighbor(i,d);
        return j < 0 ? Inf : distance[j];
    }

    private void Gather(int i)
    {
        work.NeighborChecks += 4;
        double b = input[i];
        if(probe?.Influence is {Order:>0} audit)
        {
            Span<double> terms=stackalloc double[5];
            terms[0]=b;
            for(int slot=0;slot<4;slot++)
            {
                int d=box.Axis==1 && slot<2?slot^1:slot;
                int j=Neighbor(i,d);
                terms[slot+1]=j<0?0:sends[4*j+(d^1)];
            }
            b=audit.Fold(i,terms);
        }
        else for (int slot = 0; slot < 4; slot++)
        {
            int d = box.Axis == 1 && slot < 2 ? slot^1 : slot;
            int j = Neighbor(i,d);
            if (j >= 0) b += sends[4*j+(d^1)];
        }
        total[i] = b;
        if (b > input[i]) { changed[i] = true; work.Receivers++; }
    }

    private void Record(int i,int k,double passed)
    {
        if (options.Audit)
            work.Routes.Add(new(i%w+box.X,i/w+box.Y,k,distance[i],input[i],total[i],
                sends[i*4],sends[i*4+1],sends[i*4+2],sends[i*4+3],passed));
    }

    private void Front(int k)
    {
        Array.Clear(halo);
        for (int y = 0; y < h; y++)
        {
            ulong pair = solids[k*h+y] | (k+1 < box.Length ? solids[(k+1)*h+y] : 0);
            ulong bits = pair | (pair<<1) | (pair>>1);
            for (int r = Math.Max(0,y-1); r <= Math.Min(h-1,y+1); r++) halo[r] |= bits;
        }
        if (mixing) Exchange(k);
        if(!uniform)
        {
            long splitStart=probe?.Capture==true?Stopwatch.GetTimestamp():0;
            pieces.Clear();
            foreach (var t in beams)
                if (options.Layout == BeamLayout.Fine) pieces.Add(t);
                else Split(t,k);
            beams.Clear();
            beams.AddRange(pieces);
            if(probe!=null)
            {
                work.PeakBeams=Math.Max(work.PeakBeams,beams.Count);
                if(probe.Capture) probe.SplitTicks+=Stopwatch.GetTimestamp()-splitStart;
            }
        }
        Array.Fill(distance,Inf);
        Array.Clear(sends);
        int count = 0, area = 0;
        for(int j=0;j<(uniform?n:beams.Count);j++)
        {
            var t=uniform?new Tile(j,1):beams[j];
            int i = t.Index;
            area += t.Side*t.Side;
            if ((halo[i/w] & (1UL<<(i%w))) == 0)
            {
                if(uniform)
                {
                    field[Offset(k)+i]=Value(0,0,input[i],changed[i]);
                    work.Writes++;
                }
                else Continue(t,k,k+1);
                continue;
            }
            if (t.Side != 1) throw new InvalidOperationException();
            work.Writes++;
            if (Solid(i,k))
            {
                capture?.Emit(Mark.Solid,i,k,before:input[i]);
                work.Inaccessible += input[i];
                input[i] = 0;
                changed[i] = true;
                field[Offset(k)+i] = new(default,AirState.Solid);
                continue;
            }
            work.Masks++;
            active[count++] = i;
            if (!Solid(i,k+1)) distance[i] = 0;
        }
        work.AreaError = Math.Max(work.AreaError,Math.Abs(area-n)/(double)n);
        work.Cells += count;
        if (options.Schedule == -1) Array.Reverse(active,0,count);
        else if (options.Schedule > 0) new Random(options.Schedule).Shuffle(active.AsSpan(0,count));
        long routingStart = options.Detail ? Stopwatch.GetTimestamp() : 0;
        for (int r = 1; r <= options.Reach; r++)
        {
            bool updated = false;
            for (int a = 0; a < count; a++)
            {
                int i = active[a];
                next[i] = distance[i];
                if (distance[i] != Inf) continue;
                work.Updates++;
                for (int d = 0; d < 4; d++)
                    if (Dist(i,d) == r-1) { next[i] = r; updated = true; break; }
            }
            if (!updated) break;
            for (int a = 0; a < count; a++) distance[active[a]] = next[active[a]];
        }
        if(options.Detail) work.AccessTicks+=Stopwatch.GetTimestamp()-routingStart;
        for (int r = options.Reach; r > 0; r--)
        for (int a = 0; a < count; a++)
        {
            int i = active[a];
            if (distance[i] != r) continue;
            Gather(i);
            int branches = 0;
            for (int d = 0; d < 4; d++) if (Dist(i,d) == r-1) branches++;
            int dx = 0, dy = 0;
            for (int d = 0; d < 4; d++)
            {
                if (Dist(i,d) != r-1) continue;
                work.Sends++;
                sends[4*i+d] = total[i]/branches;
                capture?.Emit(Mark.Send,i,k,other:Neighbor(i,d),before:total[i],after:sends[4*i+d],steps:r);
                if (d < 2) dx += d == 0 ? -1 : 1;
                else dy += d == 2 ? -1 : 1;
            }
            double limit = Math.Min(total[i],4*speed);
            work.TangentClip += total[i]-limit;
            if (dx == 0 && dy == 0) work.Cancellation += total[i];
            field[Offset(k)+i] = Value(limit*dx/branches,limit*dy/branches,0,true);
        }
        for (int a = 0; a < count; a++)
        {
            int i = active[a];
            double passed = 0;
            if (distance[i] == 0)
            {
                Gather(i);
                passed = Math.Min(total[i],4*speed);
                work.Capacity += total[i]-passed;
                field[Offset(k)+i] = mixing ? Outgoing(i,k,passed) : Value(0,0,passed,changed[i]);
            }
            else
            {
                if (distance[i] == Inf)
                {
                    work.Inaccessible += input[i];
                    total[i] = input[i];
                    field[Offset(k)+i] = new(default,AirState.Still);
                }
                changed[i] = true;
            }
            capture?.Emit(distance[i]==0?Mark.Lane:distance[i]==Inf?Mark.Stop:Mark.Interrupt,
                i,k,before:total[i],after:passed,steps:distance[i]);
            Record(i,k,passed);
            input[i] = passed;
        }
        long mergeStart = options.Detail ? Stopwatch.GetTimestamp() : 0;
        if (options.Layout == BeamLayout.Merge) Merge(k);
        if (options.Detail)
        {
            work.RoutingTicks += mergeStart-routingStart;
            work.MergeTicks += Stopwatch.GetTimestamp()-mergeStart;
        }
    }
}
