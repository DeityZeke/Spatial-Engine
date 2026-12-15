using SpatialLab;
using SpatialLab.Thermal;

internal static class ThermalSlice
{
    public static ThermalGrid Grid(int h) => new(new(-32,-8,-32),64/h,32/h,64/h,h);
    public static readonly DomainPoint Left = new(-9.5,2.5,.5), Right = new(10.5,2.5,.5);

    public static void Prepare(ThermalView view, Span<double> temperatures)
    {
        var grid = view.Grid;
        int i = 0;
        for (int z = 0; z < grid.Depth; z++)
        for (int x = 0; x < grid.Width; x++)
            temperatures[i++] = view.Sample(new(-32 + (x+.5)*grid.CellMetres, Left.Y, -32 + (z+.5)*grid.CellMetres));
    }
}
