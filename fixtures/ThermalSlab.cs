using SpatialLab;
using SpatialLab.Thermal;

internal sealed class ThermalSlab
{
    internal static readonly ThermalMaterial Air = new(1000,100), Block = new(4000,50);
    internal static readonly ThermalMaterial Atmospheric = new(1.1614*1007,.0263), Concrete = new(2240*900,1.95);
    internal static readonly DomainBounds Source = new(new(-4,0,0),new(0,4,4));
    internal static readonly DomainPoint Probe = new(-.5,1.5,1.5);
    internal readonly ThermalGrid Grid;
    internal readonly OccupancyWorld World = new(new(4,4,4,4));
    internal readonly ThermalMaterial Empty, Solid;
    internal readonly bool Mapped;

    internal ThermalSlab(int h, string trace)
    {
        Grid = new(new(-32,-8,-32),64/h,32/h,64/h,h);
        (Empty,Solid) = trace == "physical" ? (Atmospheric,Concrete) : (Air,Block);
        Mapped = trace != "homogeneous";
        if (!Mapped) return;
        for (int z = -32; z < 32; z+=4)
        for (int y = -8; y < 24; y+=4)
            World.StageRegion(World.Lattice.ResolveFinest(new(0,y,z),2),OccupancyAuthority.Occupied);
        World.Publish();
    }

    internal OccupancyView Door(bool closed)
    {
        World.StageRegion(World.Lattice.ResolveFinest(default,2),closed ? OccupancyAuthority.Occupied : OccupancyAuthority.Empty);
        return World.Publish();
    }

    internal ThermalField Create()
    {
        var field = Mapped ? new ThermalField(Grid,World.Acquire(),Empty,Solid) : new ThermalField(Grid);
        int h = Grid.CellMetres, id = 0;
        for (int z = 0; z < 4; z+=h)
        for (int y = 0; y < 4; y+=h)
        for (int x = -4; x < 0; x+=h)
            field.RegisterSource(++id,new(x+.5,y+.5,z+.5),100*h*h*h);
        return field;
    }
}
