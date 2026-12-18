using System.Diagnostics;
using static HeatRoom.Room;

namespace HeatRoom;

// Cell temperatures are K above ambient. Each velocity lives on the
// positive face of a cell. Pressure is scaled by dt / (rho * H).
sealed class Flow(Room room, double dt, bool insulated = false)
{
    public const double Ambient = 20, TargetRise = 4, MaximumPower = 1800;
    public const double Capacity = 1.2 * 1005 * H*H*H; // J/K per air cell
    public const double LinerCapacity = 1000 * H*H;   // J/K per surface
    public const double Film = 2.5, Outside = 0.45;   // W/(m² K)
    const double Viscosity = 0.012, Diffusivity = 0.010; // effective m²/s

    public readonly double[] T = new double[Size], Wall = new double[room.WallContacts.Length];
    public readonly double[] U = new double[Size], V = new double[Size], W = new double[Size];
    readonly double[] a = new double[Size], b = new double[Size], c = new double[Size];
    readonly double[] pressure = new double[Size], divergence = new double[Size], change = new double[Size];
    public double InputJ, LostJ, ToWallW, OutsideW, MaxWeight, MaxDivergence;
    public long MomentumTime, ProjectionTime, TransportTime, SurfaceTime;
    public int Sweeps;

    public void Step(double power)
    {
        long start = Stopwatch.GetTimestamp();
        Predict(U, a, 1, room.Faces[0]);
        Predict(V, b, Row, room.Faces[1]);
        Predict(W, c, Plane, room.Faces[2]);
        double buoyancy = dt * 9.81 / (273.15 + Ambient);
        foreach (int i in room.Faces[1])
            b[i] += buoyancy * 0.5 * (T[i]+T[i+Row]);
        long predicted = Stopwatch.GetTimestamp();
        Project();
        long projected = Stopwatch.GetTimestamp();

        Array.Clear(change);
        Transfer(U, 1, room.Faces[0]);
        Transfer(V, Row, room.Faces[1]);
        Transfer(W, Plane, room.Faces[2]);
        long transported = Stopwatch.GetTimestamp();

        ToWallW = OutsideW = 0;
        if (!insulated)
        {
            for (int j = 0; j < Wall.Length; j++)
            {
                int i = room.WallContacts[j];
                double intoWall = Film * H*H * (T[i]-Wall[j]);
                double outwards = Outside * H*H * Wall[j];
                change[i] -= dt * intoWall / Capacity;
                Wall[j] += dt * (intoWall-outwards) / LinerCapacity;
                ToWallW += intoWall;
                OutsideW += outwards;
            }
        }
        InputJ += power * dt;
        LostJ += OutsideW * dt;
        foreach (int i in room.Heater) change[i] += power * dt / (room.Heater.Length * Capacity);
        foreach (int i in room.Air) T[i] += change[i];
        long done = Stopwatch.GetTimestamp();
        MomentumTime = predicted-start;
        ProjectionTime = projected-predicted;
        TransportTime = transported-projected;
        SurfaceTime = done-transported;
    }

    // Explicit upwind momentum and viscous mixing. Interpolate transverse
    // velocities to the face being advanced. Unstored boundary values are zero.
    void Predict(double[] f, double[] next, int d, int[] faces)
    {
        foreach (int i in faces)
        {
            double u = (U[i]+U[i-1]+U[i+d]+U[i+d-1])*0.25;
            double v = (V[i]+V[i-Row]+V[i+d]+V[i+d-Row])*0.25;
            double w = (W[i]+W[i-Plane]+W[i+d]+W[i+d-Plane])*0.25;
            if (dt/H * (Math.Abs(u)+Math.Abs(v)+Math.Abs(w)+6*Viscosity/H) >= 1)
                throw new InvalidDataException("Unstable momentum transport");
            double center = f[i];
            double transport = u*(u>0 ? center-f[i-1] : f[i+1]-center)
                             + v*(v>0 ? center-f[i-Row] : f[i+Row]-center)
                             + w*(w>0 ? center-f[i-Plane] : f[i+Plane]-center);
            double lap = f[i+1]+f[i-1]+f[i+Row]+f[i-Row]+f[i+Plane]+f[i-Plane]-6*center;
            next[i] = center + dt/H * (Viscosity/H*lap - transport);
        }
    }

    // Warm-start a Neumann Poisson solve. Solid pressure slots stay zero,
    // so the diagonal counts only connected neighbors.
    void Project()
    {
        foreach (int i in room.Air)
            divergence[i] = a[i]-a[i-1]+b[i]-b[i-Row]+c[i]-c[i-Plane];
        var p = pressure;
        for (Sweeps = 1; Sweeps <= 100; Sweeps++)
        {
            double error = 0;
            foreach (int i in room.Air)
            {
                double rhs = p[i-1]+p[i+1]+p[i-Row]+p[i+Row]+p[i-Plane]+p[i+Plane]-divergence[i];
                double correction = rhs*room.InverseDegree[i] - p[i];
                p[i] += 1.7*correction;
                error = Math.Max(error, Math.Abs(correction));
            }
            if (error < 1e-7) break;
        }
        if (Sweeps > 100) throw new InvalidDataException("Pressure solve failed");
        foreach (int i in room.Faces[0]) U[i] = a[i]+p[i]-p[i+1];
        foreach (int i in room.Faces[1]) V[i] = b[i]+p[i]-p[i+Row];
        foreach (int i in room.Faces[2]) W[i] = c[i]+p[i]-p[i+Plane];

        MaxWeight = MaxDivergence = 0;
        foreach (int i in room.Air)
        {
            double div = U[i]-U[i-1]+V[i]-V[i-Row]+W[i]-W[i-Plane];
            MaxDivergence = Math.Max(MaxDivergence, Math.Abs(div)/H);
            double outward = Math.Max(0,U[i])+Math.Max(0,-U[i-1])+Math.Max(0,V[i])
                           + Math.Max(0,-V[i-Row])+Math.Max(0,W[i])+Math.Max(0,-W[i-Plane]);
            MaxWeight = Math.Max(MaxWeight, dt/H*(outward + 6*Diffusivity/H) + dt*3*Film*H*H/Capacity);
        }
        if (!(MaxWeight < 1 && MaxDivergence < 1e-5))
            throw new InvalidDataException($"Unstable transport {MaxWeight} or divergence {MaxDivergence}");
    }

    void Transfer(double[] speed, int d, int[] faces)
    {
        foreach (int i in faces)
        {
            int j = i+d;
            double flux = speed[i]*(speed[i] > 0 ? T[i] : T[j]) + Diffusivity/H*(T[i]-T[j]);
            double amount = dt/H * flux;
            change[i] -= amount;
            change[j] += amount;
        }
    }
}

