namespace Spatial.Carrier;

/// <summary>Positive rate leaves A. B = -1 is exterior. Zero conductance fixes the signed rate.</summary>
public readonly record struct Face(int A, int B, double Conductance, double Rate);

/// <summary>Immutable, volume-balanced face observation. Cell indexing and physical units belong to the caller.</summary>
public sealed class BalancedFlux
{
    private readonly Face[] faces;
    public ReadOnlySpan<Face> Faces => faces;
    public int CellCount { get; }
    public int Components { get; }
    public int Iterations { get; }
    public double InitialResidual { get; }
    public double Residual { get; }

    public BalancedFlux(int cellCount, ReadOnlySpan<Face> input)
    {
        if (cellCount is < 1 or > 131072) throw new ArgumentOutOfRangeException(nameof(cellCount));
        CellCount = cellCount;
        faces = input.ToArray();
        foreach (var f in faces)
            if ((uint)f.A >= cellCount || f.B < -1 || f.B >= cellCount || f.A == f.B ||
                !double.IsFinite(f.Rate) || !(f.Conductance >= 0 && double.IsFinite(f.Conductance)))
                throw new ArgumentException("Invalid carrier face", nameof(input));
        (Components, Iterations, InitialResidual, Residual) = Balance(cellCount, faces);
    }

    // Sandbox.5B PortProjection, restricted to explicit faces with no additional imposed cell terms.
    // Keep the historical solve order and residual checks for comparability.
    private static (int, int, double, double) Balance(int count, Face[] edges)
    {
        const int cap = 1400;
        int[] parent = new int[count];
        for (int i = 0; i < count; i++) parent[i] = i;
        int Root(int a)
        {
            while (parent[a] != a) a = parent[a] = parent[parent[a]];
            return a;
        }
        foreach (var f in edges)
        {
            if (!double.IsFinite(f.Rate) || !double.IsFinite(f.Conductance) || f.Conductance < 0) throw new ArithmeticException();
            if (f.Conductance > 0 && f.B >= 0) parent[Root(f.A)] = Root(f.B);
        }
        var open = new bool[count];
        var size = new int[count];
        var sum = new double[count];
        int components = 0;
        for (int i = 0; i < count; i++)
        {
            int root = Root(i);
            parent[i] = root; // Path halving alone can leave intermediate parents in the ledger.
            if (size[root]++ == 0) components++;
        }
        foreach (var f in edges)
        {
            if (f.B < 0 && f.Conductance > 0) open[parent[f.A]] = true;
            if (f.Conductance != 0) continue;
            sum[parent[f.A]] += f.Rate;
            if (f.B >= 0) sum[parent[f.B]] -= f.Rate;
        }
        for (int i = 0; i < count; i++)
            if (!open[i] && Math.Abs(sum[i]) > 1e-10)
                throw new InvalidOperationException("Incompatible component");
        double[] r = new double[count], p = new double[count], y = new double[count];
        double Residual()
        {
            Array.Clear(r);
            foreach (var f in edges)
            {
                r[f.A] += f.Rate;
                if (f.B >= 0) r[f.B] -= f.Rate;
            }
            double max = 0;
            foreach (double v in r) max = Math.Max(max, Math.Abs(v));
            return max;
        }
        double before = Residual(), peak = before, rr = 0;
        var d = (double[])r.Clone();
        foreach (double v in r) rr += v * v;
        int iterations = 0;
        while (peak > 1e-11 && iterations < cap)
        {
            Array.Clear(y);
            foreach (var f in edges)
            {
                double t = f.Conductance * (d[f.A] - (f.B < 0 ? 0 : d[f.B]));
                y[f.A] += t;
                if (f.B >= 0) y[f.B] -= t;
            }
            double dot = 0;
            for (int i = 0; i < count; i++) dot += d[i] * y[i];
            if (!(dot > 0)) throw new ArithmeticException("Singular direction");
            double alpha = rr / dot, next = 0;
            peak = 0;
            for (int i = 0; i < count; i++)
            {
                p[i] += alpha * d[i];
                r[i] -= alpha * y[i];
                peak = Math.Max(peak, Math.Abs(r[i]));
                next += r[i] * r[i];
            }
            for (int i = 0; i < count; i++) d[i] = r[i] + next / rr * d[i];
            rr = next;
            iterations++;
        }
        if (!(peak <= 1e-11)) throw new InvalidOperationException("Iteration cap");
        // Choose the gauge only after solving. Never change an imposed rate.
        Array.Clear(sum);
        for (int i = 0; i < count; i++) sum[parent[i]] += p[i];
        for (int i = 0; i < count; i++)
            if (!open[parent[i]]) p[i] -= sum[parent[i]] / size[parent[i]];
        for (int i = 0; i < edges.Length; i++)
        {
            var f = edges[i];
            if (f.Conductance > 0) edges[i] = f with { Rate = f.Rate - f.Conductance * (p[f.A] - (f.B < 0 ? 0 : p[f.B])) };
        }
        double after = Residual();
        if (!(after <= 1e-9)) throw new InvalidOperationException("Unverified balance");
        return (components, iterations, before, after);
    }
}
