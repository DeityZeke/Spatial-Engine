using SpatialLab;
using Tuned;
using static SpatialLab.PointOccupancy;

GridPoint cell=new(-1,1,0),tick=new(-1024,1024,0);
var change=Addressing.Grid.ResolveFinest(tick,6);
void Inspect(Func<GridPoint,PointOccupancy> read)
{
    if(read(cell)!=Occupied||read(default)!=Empty)throw new Exception("support");
}
void PairTest<T>(bool sorted) where T:struct,ILocal<T>
{
    var owner=new Pair<T>(sorted);
    owner.Set(cell,Occupied);
    var held=owner.Publish();
    owner.Set(cell,Nonresident);
    if(owner.Publish().GetCell(cell)!=Nonresident||held.Aligned(new(-4,0,0)).OccupiedBits!=128)throw new Exception();
    Inspect(held.GetCell);
}
foreach(bool sorted in new[]{false,true}){
    PairTest<Nested>(sorted);PairTest<Ranked>(sorted);
}
var original=new Micro.Writer();
original.Set(cell,Occupied);
Inspect(original.Publish().GetCell);
var w=new Writer(mode:Discovery.Coarse);
w.SetOne(cell,Occupied);
var first=w.PublishLocal();
Inspect(first.ReadDense);
original.Replace(change,Empty);w.Direct(change,Empty);
var view=w.PublishLocal();
if(original.Publish().At(tick).Value!=Empty||view.At(tick).Value!=Empty||first.At(tick).Value!=Occupied)
    throw new Exception("fine opening");
var hit=view.FineCast(new(new(-16,0,0),new(16,16,16)),new(new(-2,1,0),new(1,0,0),4));
if(hit.Proof!=RayProof.Hit||hit.Candidate?.Interval.Enter!=1.25)throw new Exception("fine interval");
Console.WriteLine("PASS shared ticks, four ordinary pairs, C and local publication with refined closest hit");
