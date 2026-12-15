namespace SpatialLab.Thermal;

public readonly record struct ThermalEdit(GridPoint Cell, bool Occupied);

/// <summary>Exclusive Compact writer for callers that can group edits at their point of publication.</summary>
public sealed class ThermalGeometry
{
    private readonly OccupancyWorld _world = new(new(4,4,4,4));
    public OccupancyView Acquire() => _world.Acquire();

    public ThermalChange Apply(ReadOnlySpan<ThermalEdit> edits)
    {
        var before = Acquire();
        var cells = new GridPoint[edits.Length];
        try
        {
            for (int i = 0; i < edits.Length; i++)
            {
                var edit = edits[i];
                _world.StageCell(edit.Cell,edit.Occupied);
                cells[i] = edit.Cell;
            }
            return new(before,_world.Publish(),cells);
        }
        catch
        {
            _world.Discard();
            throw;
        }
    }
}

/// <summary>One transition. The writer captures both endpoints and every staged coordinate.</summary>
public sealed class ThermalChange
{
    internal OccupancyView Before { get; }
    public OccupancyView After { get; }
    private readonly GridPoint[] _cells;
    internal ReadOnlySpan<GridPoint> Cells => _cells;

    internal ThermalChange(OccupancyView before, OccupancyView after, GridPoint[] cells)
    {
        Before = before;
        After = after;
        _cells = cells;
    }
}
