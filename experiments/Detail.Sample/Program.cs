using Detail;
using SpatialLab;
using static SpatialLab.PointOccupancy;
var writer=new Writer();
writer.Set(default,Occupied);
for(int x=0;x<4;x++)writer.Replace(new(x*256,0,0),6,Empty);
var open=writer.Publish();
var local=open.Resolve(default);
writer.Set(default,Occupied);
var shut=writer.Publish();
var bounds=new GridBounds(new(-16,-16,-16),new(16,16,16));
var ray=new VoxelRay(new(-1,.125,.125),new(1,0,0),3);
if(open.Cast(bounds,ray).Proof!=RayProof.Miss||shut.Cast(bounds,ray).Proof!=RayProof.Hit||
    open.ReadMask(default,6).Solid!=~15UL||open.ReadMask(default,4).Mixed!=1||
    local.Read(default)!=Empty||shut.Refined)throw new InvalidDataException();
Console.WriteLine("PASS shared ticks, immutable opening, independent material resolution and traversal");
