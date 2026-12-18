using SpatialLab;
using Ordinary;

var lattice=new DomainLattice(4,4,4,4);
foreach(bool sorted in new[]{false,true}){
    var writer=new Writer(sorted,mode:Travel.Coarse);
    GridPoint p=new(-1,0,0);
    writer.Set(p,PointOccupancy.Occupied);
    var before=writer.Publish();
    writer.Set(p,PointOccupancy.Nonresident);
    var after=writer.Publish();
    var region=lattice.GetFinestBounds(lattice.ResolveFinest(p,2));
    if(before.GetCell(p)!=PointOccupancy.Occupied||after.GetCell(p)!=PointOccupancy.Nonresident||
        before.Mask(region.Min)!=(8UL,0UL)||after.Mask(region.Min)!=(0UL,8UL))throw new InvalidDataException();
}
Console.WriteLine("PASS shared ticks and signed region masks across immutable publications");
