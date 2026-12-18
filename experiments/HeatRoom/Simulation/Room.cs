using Spatial.Next;
using static Spatial.Next.PointOccupancy;

namespace HeatRoom;

// Positive y is up. The extra ring holds solid cells and zero normal velocities.
sealed class Room
{
    public const int X = 16, Y = 10, Z = 12, Row = X + 2, Plane = Row * (Y + 2);
    public const int Size = Plane * (Z + 2), Count = X * Y * Z;
    public const double H = 0.25;
    public static int At(int x, int y, int z) => x + 1 + Row * (y + 1) + Plane * (z + 1);

    public readonly OccupancyView Shell;
    public readonly int[] Air, Heater;
    public readonly int[][] Faces; // lower cell of each open pair
    public readonly int[] WallContacts; // one entry per exposed face
    public readonly double[] InverseDegree = new double[Size];

    public Room()
    {
        var world = new OccupancyWorld();
        for (int z = -1; z <= Z; z++)
        for (int y = -1; y <= Y; y++)
        for (int x = -1; x <= X; x++)
            if (x is -1 or X || y is -1 or Y || z is -1 or Z)
                world.Set(new(x, y, z), Occupied);
        Shell = world.Publish();

        // Compile the fixed observation once. Pressure, transport and wall heat
        // exchange must all see exactly the same open/closed faces.
        bool[] open = new bool[Size];
        for (int z = -1; z <= Z; z++)
        for (int y = -1; y <= Y; y++)
        for (int x = -1; x <= X; x++)
            open[At(x,y,z)] = Shell.GetCell(new(x,y,z)) switch
            {
                Empty => true,
                Occupied => false,
                _ => throw new InvalidDataException("Unresolved geometry")
            };

        List<int> air = [], heater = [], walls = [];
        List<int>[] faces = [[], [], []];
        int[] stride = [1, Row, Plane];
        for (int z = 0; z < Z; z++)
        for (int y = 0; y < Y; y++)
        for (int x = 0; x < X; x++)
        {
            int i = At(x,y,z);
            if (!open[i]) continue;
            air.Add(i);
            if (y == 0 && x is >= 3 and < 7 && z is >= 4 and < 8 && !open[i-Row])
                heater.Add(i);
            int degree = 0;
            for (int axis = 0; axis < 3; axis++)
            {
                int d = stride[axis];
                if (open[i+d]) { faces[axis].Add(i); degree++; }
                else walls.Add(i);
                if (open[i-d]) degree++;
                else walls.Add(i);
            }
            InverseDegree[i] = 1.0 / degree;
        }
        Air = air.ToArray();
        Heater = heater.ToArray();
        WallContacts = walls.ToArray();
        Faces = faces.Select(f => f.ToArray()).ToArray();
        if (Air.Length != Count || Heater.Length != 16 || WallContacts.Length != 2*(X*Y+Y*Z+X*Z)
            || Faces.Sum(f => f.Length) * 2 + WallContacts.Length != 6*Count)
            throw new InvalidDataException("Incorrect enclosure or source support");
    }
}
