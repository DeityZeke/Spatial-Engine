using Micro;
using SpatialLab;
using static SpatialLab.PointOccupancy;

var scene=new Writer();
var wind=new ScalarWriter(default,4096,Enumerable.Range(0,64).Select(i=>i/4%4).ToArray());
var heat=new ScalarWriter(default,256,Enumerable.Repeat(20,64).ToArray());
var ambient=new ScalarWriter(default,4096,Enumerable.Repeat(5,64).ToArray());
scene.Set(new(1,0,0),Occupied);
var before=scene.Publish();
var coarse=wind.Acquire();
var original=heat.Acquire();
GridPoint probe=new(257,258,259);
var address=Addressing.Grid.ResolveFinest(probe,6);
scene.Replace(address,Occupied);
if(scene.Acquire()!=before||before.Classify(default,4).Occupancy!=RegionOccupancy.Mixed)throw new Exception();
var after=scene.Publish();
heat.Set(21,42);
var hot=heat.Publish();
if(before.At(probe).Value!=Empty||after.At(probe).Value!=Occupied||after.Logical(address).Occupancy!=RegionOccupancy.Full
    ||original.At(probe)!=20||hot.At(probe)!=42||ambient.Acquire().At(probe)!=5||coarse.At(probe)!=0
    ||coarse.At(new(0,4096,0))!=1||wind.Acquire()!=coarse||scene.Acquire()!=after)throw new Exception();
Console.WriteLine($"PASS shared ticks {probe}, occupancy {after.At(probe)}, heat {hot.At(probe)}, wind {coarse.At(probe)}");
