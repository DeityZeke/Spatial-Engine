using Spatial.Next;
using Spatial.Objects;
using Spatial.Volumes;
using Spatial.Observations;

// Two jambs on the plane x=105..145 mm. The horizontal slit is offset from zero.
var world = new OccupancyWorld();
var objects = new ObjectIndex();
var registry = new VolumeRegistry();
var air = new ChannelId(1);
var width = new Quantity<int>(air,"Clear aperture","mm");
var lifetime = Guid.NewGuid();
var west = registry.Register(1,new(-1000,0,-1000,150,2000,1000),[new(1,1)]);
var east = registry.Register(1,new(100,0,-1000,1000,2000,1000));
Box aperture = new(105,0,100,145,2000,660);
var a = registry.RegisterPort(west,aperture);
var b = registry.RegisterPort(east,aperture);
var door = registry.Connect(a,b,new(1));
registry.SetChannel(west,air,11);
registry.SetChannel(east,air,12);
registry.SetPortChannel(a,new(air,13));
registry.SetPortChannel(b,new(air,14));
registry.SetPath(door,new(air,15,Direction.Outgoing));

var first = Publish(1,100,660);
var second = Publish(2,120,660);
Point probe = new(120,800,110);
Require(first.Sample.Read(probe).Value==560 && second.Sample.Read(probe).Value==0);
Require(first.Grid==second.Grid && first.Grid.GetCell(new(0,0,0))==PointOccupancy.Occupied);
Require(first.Sample.Check(second.View,second.Sample,width,2,1)==Status.Incompatible);
Require(first.View.Query(aperture,[])==2 && second.View.Query(aperture,[])==2);
Require(second.View.QueryRoutes(west,air,[],Direction.Outgoing)==1 &&
        second.View.QueryRoutes(east,air,[],Direction.Outgoing)==0);
registry.SetState(door,new(0));
Require(registry.Publish().QueryRoutes(west,air,[],Direction.Outgoing)==0);
Require(first.View.QueryRoutes(west,air,[],Direction.Outgoing)==1);

// A separate 560 mm square chimney centred at the origin. All four 500 mm
// tiles touch masonry, yet the centre line passes through the bore.
var flue = new OccupancyWorld();
for (int x=-1; x<=0; x++)
for (int z=-1; z<=0; z++)
    if (Math.Max(Math.Abs(x*500),Math.Abs((x+1)*500))>280 ||
        Math.Max(Math.Abs(z*500),Math.Abs((z+1)*500))>280)
        flue.Set(new(x,0,z),PointOccupancy.Occupied);
var coarse = flue.Publish().Cast(new(new(-16,-16,-16),new(16,16,16)),new(new(.02,-1,.02),new(0,1,0),3));
Require(coarse.Proof==RayProof.Hit && Math.Abs(.02*500)<280);
Console.WriteLine("PASS offset 40 mm panels, overlapping volumes, one-way path, retained observation, 560 mm chimney");

(OccupancyView Grid, VolumeView View, Observation<int> Sample) Publish(int revision,int lo,int hi)
{
    Box left=new(105,0,-1000,145,2000,lo), right=new(105,0,hi,145,2000,1000);
    objects.Set(1,left);
    objects.Set(2,right);
    var pieces=objects.Publish();
    for(int z=-2; z<2; z++)
    for(int y=0; y<4; y++)
    {
        var tile=new Box(0,y*500,z*500,500,(y+1)*500,(z+1)*500);
        world.Set(new(0,y,z),pieces.Query(tile,[])>0 ? PointOccupancy.Occupied : PointOccupancy.Empty);
    }
    registry.SetGeometry(west,[new(1,revision)]);
    var view=registry.Publish();
    return (world.Publish(),view,new(view,west,width,11,lifetime,revision,revision,new Slit(lo,hi)));
}

static void Require(bool ok)
{
    if (!ok) throw new InvalidDataException();
}

sealed record Slit(int Lo,int Hi) : IField<int>
{
    public Reading<int> Read(Point p) => p.X is >=105 and <145
        ? new(p.Z>=Lo && p.Z<Hi ? Hi-Lo : 0) : Reading<int>.Absent(Status.Outside);
}
