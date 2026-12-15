using System.Numerics;
using SpatialLab.Flow;

namespace SpatialLab.Downstream;

public sealed class WindScene
{
    public readonly WindBox Box;
    public readonly OccupancyWorld World;
    public readonly ActiveFlowObservation Flow;
    public DownstreamWind Wind = new();
    public OccupancyView Geometry { get; private set; }
    public DownstreamView View => Wind.Acquire()!;
    public SweepWork? Last;
    public bool Closed { get; private set; }

    public WindScene(WindBox box, float speed = 1, int depth = 6)
    {
        Box = box;
        var lattice = new DomainLattice(depth,depth,depth,depth);
        World = new(lattice);
        var source = FlowSource.Uniform(lattice,box.World(new(0,0,speed)));
        Flow = new ActiveLocalFlow(new LocalFlowField(new FlowField(source,0,4,4))).Acquire();
        Geometry = World.Acquire();
    }
    public static WindScene Wall(int radius = 5, int gap = 0, int axis = 3, float speed = 1,
        int wall = 3, bool twin = false, bool shut = false,int length = 17)
    {
        WindScene s = new(new(-radius,-radius,2*radius+1,2*radius+1,length,axis),speed);
        for (int y = -wall; y <= wall; y++)
        for (int x = -wall; x <= wall; x++)
            if (shut || y != 0 || (x != gap && (!twin || x != -gap))) s.Put(x,y,8,true);
        s.Closed = shut;
        s.Publish();
        return s;
    }

    public static WindScene Posts(int gap=2,int depth=1,int shift=0,int height=8,float speed=1)
    {
        WindScene scene=new(new(0,0,32,8,48),speed);
        foreach(int x in new[]{13-gap,15+shift,17+gap})
        for(int y=0;y<height;y++)
        for(int z=8;z<8+depth;z++)
        {
            scene.Put(x,y,z,true);
            scene.Put(x+1,y,z,true);
        }
        scene.Publish();
        return scene;
    }

    public static readonly (int X,int Y,int Z)[] Holes = [(9,8,12),(32,16,32),(51,23,51)];
    public static WindScene Sparse(int count = 3,int depth = 6)
    {
        WindScene s = new(new(0,0,64,32,64),depth:depth);
        for (int a = 0; a < count; a++)
        {
            var (cx,cy,z) = Holes[a];
            int r = a == 1 ? 4 : 3;
            for (int y = -3; y <= 3; y++)
            for (int x = -r; x <= r; x++)
                if (x != 0 || y != 0) s.Put(cx+x,cy+y,z,true);
        }
        s.Publish();
        return s;
    }

    public void Put(int x,int y,int z,bool solid) => World.StageCell(Box.Cell(x,y,z),solid);
    public void Publish() => Geometry = World.Publish();
    public void Toggle(int screen = 1)
    {
        var (x,y,z) = Box.Length != 64 ? (0,0,8) : Holes[screen];
        Put(x,y,z,Closed = !Closed);
        Publish();
    }
    public DownstreamView Bind(SweepOptions options) => Wind.Bind(Geometry,Flow,Box,options,out Last);
    public AirSample At(int x,int y,int z)
    {
        var a = View.Sample(Box.World(new(x+.5f,y+.5f,z+.5f)));
        return a with { Velocity = Box.Local(a.Velocity) };
    }
}
