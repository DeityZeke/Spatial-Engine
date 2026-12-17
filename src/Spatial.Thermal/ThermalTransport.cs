using System.Diagnostics;

namespace SpatialLab.Thermal;

// B = -1 is the declared reservoir. Axis is the signed outward normal at A.
internal readonly record struct AirFace(int A, int B, int Axis, double Q);

internal sealed class AirFlux
{
    internal readonly ThermalMap Map;
    internal readonly AirFace[] Active;
    internal readonly int Used;
    internal ReadOnlySpan<AirFace> Faces=>Active.AsSpan(0,Used);

    // Final consumer-owned buffer. No duplicate builder list for a dense sink.
    internal AirFlux(ThermalMap map,AirFace[] owned,int used,int inspected)
    {
        Map=map;Active=owned;Used=used;Inspected=inspected;
        long t=Stopwatch.GetTimestamp();
        var outgoing=new double[map.Capacity.Length];
        foreach(var f in Faces)
        {
            if(map.Occupied[f.A] || f.B>=0 && map.Occupied[f.B] ||
               !double.IsFinite(f.Q) || Math.Abs(f.Axis) is <1 or >3) throw new ArgumentException();
            if(f.Q>0) outgoing[f.A]+=f.Q;
            if(f.Q<0 && f.B>=0) outgoing[f.B]-=f.Q;
        }
        foreach(double rate in outgoing) MaxOut=Math.Max(MaxOut,rate);
        LimitTicks=Stopwatch.GetTimestamp()-t;
    }
    internal readonly double MaxOut;
    internal readonly int Inspected, Iterations;
    internal readonly double CorrectionSquared;
    internal readonly long LimitTicks;

    internal AirFlux(ThermalMap map, List<AirFace> faces, int inspected, bool correct = false)
    {
        Map = map;
        Inspected = inspected;
        int n = map.Capacity.Length;
        foreach (var f in faces)
            if (f.A < 0 || f.B < -1 || map.Occupied[f.A] || f.B >= 0 && map.Occupied[f.B] ||
                !double.IsFinite(f.Q) || Math.Abs(f.Axis) is < 1 or > 3)
                throw new ArgumentException("Invalid air interface.");
        if (correct) (Iterations, CorrectionSquared) = Project(faces,n);
        Active = faces.FindAll(f => f.Q != 0).ToArray();
        Used=Active.Length;
        long start = Stopwatch.GetTimestamp();
        var outgoing = new double[n];
        foreach (var f in Active)
        {
            if (f.Q > 0) outgoing[f.A] += f.Q;
            else if (f.B >= 0) outgoing[f.B] -= f.Q;
        }
        foreach (double rate in outgoing) MaxOut = Math.Max(MaxOut,rate);
        if (!double.IsFinite(MaxOut)) throw new ArithmeticException();
        LimitTicks = Stopwatch.GetTimestamp()-start;
    }

    // Diagnostic unit-flux projection. The exterior has fixed zero potential.
    static (int,double) Project(List<AirFace> faces, int n)
    {
        if (n > 131072) throw new ArgumentOutOfRangeException(nameof(n));
        var r = new double[n];
        var p = new double[n];
        var y = new double[n];
        foreach (var f in faces)
        {
            r[f.A] += f.Q;
            if (f.B >= 0) r[f.B] -= f.Q;
        }
        var d = (double[])r.Clone();
        int k = 0;
        double rr = 0, peak = 0;
        foreach (var v in r) { rr += v*v; peak = Math.Max(peak,Math.Abs(v)); }
        while (peak > 1e-12 && k < 800)
        {
            Array.Clear(y);
            foreach (var f in faces)
            {
                double delta = d[f.A] - (f.B < 0 ? 0 : d[f.B]);
                y[f.A] += delta;
                if (f.B >= 0) y[f.B] -= delta;
            }
            double dot = 0;
            for (int i=0;i<n;i++) dot += d[i]*y[i];
            if (!(dot > 0)) throw new ArithmeticException("Degenerate projection.");
            double alpha = rr/dot, next = 0;
            peak = 0;
            for (int i=0;i<n;i++)
            {
                p[i] += alpha*d[i];
                r[i] -= alpha*y[i];
                peak = Math.Max(peak,Math.Abs(r[i]));
                next += r[i]*r[i];
            }
            double beta = next/rr;
            for (int i=0;i<n;i++) d[i] = r[i]+beta*d[i];
            rr = next;
            k++;
        }
        double squared = 0;
        for (int i=0;i<faces.Count;i++)
        {
            var f = faces[i];
            double delta = p[f.A] - (f.B < 0 ? 0 : p[f.B]);
            squared += delta*delta;
            faces[i] = f with { Q = f.Q-delta };
        }
        if (!double.IsFinite(squared)) throw new ArithmeticException();
        return (k,squared);
    }
}

internal sealed class AirWork
{
    internal readonly ThermalWork Thermal = new();
    internal long LimitTicks, TransportTicks;
    internal Action<AirFace,double,double>? Transfer;
}

public sealed partial class ThermalField
{
    private double _boundaryJ;
    internal double IncomingJ, OutgoingJ, IncomingM3, OutgoingM3;
    internal ThermalMap Materials => _map ?? throw new InvalidOperationException("Requires mapped materials.");
    internal double Celsius(int i) => ThermalGrid.ReferenceCelsius + _current[i]/Materials.Capacity[i];

    internal double Limit(AirFlux flux, double speed)
    {
        if (Materials != flux.Map) throw new InvalidOperationException("Stale air interfaces.");
        if (!(speed >= 0 && speed <= 40)) throw new ArgumentOutOfRangeException(nameof(speed));
        double h = Grid.CellMetres;
        return Math.Min(StableSeconds,0.8*h*h*h/(flux.MaxOut*speed));
    }

    internal int Transport(AirFlux flux, double speed, double seconds, double outside,
        double reference = ThermalGrid.ReferenceCelsius, AirWork? work = null)
    {
        long start = work == null ? 0 : Stopwatch.GetTimestamp();
        double bound = Limit(flux,speed);
        if (!(seconds >= 0 && double.IsFinite(seconds+SimulationSeconds) && outside >= -273.15 &&
            double.IsFinite(outside) && double.IsFinite(reference))) throw new ArgumentOutOfRangeException();
        if (speed == 0 || flux.Used == 0 || seconds == 0) return Advance(seconds,work?.Thermal);
        double count = Math.Ceiling(seconds/bound);
        if (!(count >= 1 && count <= MaxSubsteps)) throw new ArgumentOutOfRangeException(nameof(seconds));
        int steps = (int)count;
        if (seconds/steps > bound) steps++;
        double dt = seconds/steps;
        if (steps > MaxSubsteps || dt > bound || !(dt > 0)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (work != null) work.LimitTicks += Stopwatch.GetTimestamp()-start;
        double c = Materials.Empty.VolumetricCapacity;
        var capacities = Materials.Capacity;
        for (int k=0;k<steps;k++)
        {
            if (Advance(dt,work?.Thermal) != 1) throw new ArithmeticException("Inconsistent split.");
            if (work != null) start = Stopwatch.GetTimestamp();
            _current.CopyTo(_next,0);
            foreach (var f in flux.Faces)
            {
                double volume = f.Q*speed*dt;
                int donor = volume > 0 ? f.A : f.B;
                double offset = donor < 0 ? outside-reference :
                    _current[donor]/capacities[donor] + (ThermalGrid.ReferenceCelsius-reference);
                double energy = volume*c*offset;
                _next[f.A] -= energy;
                if (f.B >= 0) _next[f.B] += energy;
                else if (volume > 0) { OutgoingM3 += volume; OutgoingJ += energy; }
                else { IncomingM3 -= volume; IncomingJ -= energy; }
                work?.Transfer?.Invoke(f,volume,energy);
            }
            _boundaryJ = IncomingJ-OutgoingJ;
            if (!double.IsFinite(_boundaryJ)) throw new ArithmeticException("Nonfinite boundary.");
            foreach (double e in _next)
                if (!double.IsFinite(e)) throw new ArithmeticException("Nonfinite transport.");
            (_current,_next) = (_next,_current);
            if (work != null) work.TransportTicks += Stopwatch.GetTimestamp()-start;
        }
        return steps;
    }
}
