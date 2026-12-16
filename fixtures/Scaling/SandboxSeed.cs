namespace SpatialLab.Scaling;

// One seed for the interactive sandbox and its independent traversal reader.
internal static class SandboxSeed
{
    public static bool Workshop(GridPoint p) => p.X is >= -14 and <= -2 && p.Z is >= -9 and <= 6;
    public static bool PumpHouse(GridPoint p) => p.X is >= 7 and <= 18 && p.Z is >= -14 and <= -5;
    public static int Ground(GridPoint p)
    {
        if (p.X >= 20) return p.X >= 27 ? 4 : 2;
        if (p.X < -19 && p.Z < -10) return p.Z < -22 ? 4 : 2;
        if (p.Z < -20) return 2;
        return 0;
    }

    public static bool Seed(GridPoint p)
    {
        long x = p.X, y = p.Y, z = p.Z;
        if (x is >= -6 and <= 5 && z is >= 10 and <= 16 && y is >= -5 and <= -2) return false;
        if (x is >= -2 and <= 1 && z is >= 17 and <= 23)
        {
            long step = Math.Min(0, z - 23);
            return y <= step;
        }
        if (y <= Ground(p)) return true;
        if (Workshop(p))
        {
            if (y == 8) return true;
            if (y is >= 1 and < 8 && (x is -14 or -2 || z is -9 or 6))
                return !(y is 4 or 5 && ((z is -9 or 6 && x is -11 or -10 or -6 or -5) || (x == -2 && z is 1 or 2)));
        }
        if (PumpHouse(p))
        {
            if (y == 6 || (y is 7 or 8 or 9 && x is 15 or 16 && z is -12 or -11)) return true;
            if (y is >= 1 and < 6 && (x is 7 or 18 || z is -14 or -5))
                return !(z == -5 && (y <= 3 && x is 11 or 12 || y == 4 && x is 8 or 16));
        }
        return (y == 1 && (x == -1 && z == 11 || x == 7 && z == 9)) ||
               (x is -18 or 5 && z is >= 2 and <= 6 && y <= 2) ||
               (z == 19 && x is >= 5 and <= 9 && y <= 1);
    }
}
