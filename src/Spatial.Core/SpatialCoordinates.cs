namespace SpatialLab;

public readonly record struct GridPoint(long X, long Y, long Z);

public readonly record struct DomainPoint(double X, double Y, double Z);

public readonly record struct CellAddress(GridPoint Root, GridPoint Local, int Depth);

public readonly record struct GridBounds(GridPoint Min, GridPoint Max);

public readonly record struct DomainBounds(DomainPoint Min, DomainPoint Max);

public enum SizeRounding
{
    NoCoarser,
    NoFiner,
    Nearest
}
