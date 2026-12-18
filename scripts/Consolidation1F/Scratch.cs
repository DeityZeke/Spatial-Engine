global using static SpatialLab.PointOccupancy;
using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly string[] Extra=["single","brick64","spread64","wall64","room","door"];
    static PointOccupancy[] Map(string scene)
    {
        if(!Extra.Contains(scene))return Truth(scene);
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            bool wall=x is 0 or 15||y is 0 or 15||z is 0 or 15;
            bool hit=scene switch{
                "single"=>i==0,"brick64"=>x<4&&y<4&&z<4,"spread64"=>(x|y|z)%4==0,
                "wall64"=>x<8&&y<8&&z==0,"room"=>wall,
                _=>wall&&!(x==0&&z==7&&y is >=1 and <5)};
            return hit?Occupied:Empty;
        }).ToArray();
    }
    static void Timed(string scene,string m,string op,int n,Func<long> fn,bool duplicate,Action? reset=null)
    {
        Add(scene,m,op,n,fn,reset);
        if(duplicate)Add(scene,m+"-dup",op,n,fn,reset);
    }
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    static void Register(string id){
        switch(id){
            case "checks":Verify();break;
            case "caps":CapabilityCost();break;
            case "native":Integration(true);break;
            case "original":Play(original:true);break;
            case "mutate":Mutate();break;
            case "memory":Memory();break;
            case "history":History();break;
            case "release":
                foreach(var m in worker==1?MainModels:MainModels.Reverse())Growth(m,true);
                break;
            case "steady":Steady();break;
            case "lifetime":Lifetime();break;
            case "rays":Rays();break;
            case "terrain":Integration();Reuse();break;
            case "thermal":Thermal();break;
            case "play":Play();break;
            case "preflight":Integration();Reuse();Thermal();Play(true);jobs.Clear();break;
            case "lookup":Lookup();break;
            case "queries":Queries();break;
            case "scratch":Scratch();break;
            default:throw new ArgumentException(id);
        }
    }
    static void Scratch()
    {
        foreach(bool corrected in new[]{false,true}){
            var a=new Tuned.Pair<Tuned.Nested>(true);
            var b=new Corrected.Pair<Corrected.Nested>(true);
            string model=corrected?"Fixed":"M4";
            foreach(int n in new[]{1,256,4096}){
                var ps=Enumerable.Range(0,n).Select(i=>new GridPoint(i*16-16,0,0)).ToArray();
                long Build(){
                    if(corrected){
                        var w=new Corrected.Pair<Corrected.Nested>(true);
                        foreach(var p in ps)w.Set(p,Occupied);
                        return (long)w.Publish().GetCell(ps[^1]);
                    }
                    var m=new Tuned.Pair<Tuned.Nested>(true);
                    foreach(var p in ps)m.Set(p,Occupied);
                    return (long)m.Publish().GetCell(ps[^1]);
                }
                Check(Build()==(long)Occupied,"build");
                Timed("sites"+n,model,"build",1,Build,true);
            }
            bool on=false;
            long Edit(){
                var state=(on=!on)?Occupied:Empty;
                if(corrected){b.Set(default,state);return b.Publish().Revision;}
                a.Set(default,state);return a.Publish().Revision;
            }
            Timed("single",model,"visible",1,Edit,true);
        }
        var old=new Tuned.Pair<Tuned.Nested>(true);
        var fix=new Corrected.Pair<Corrected.Nested>(true);
        var rng=new Random(71623);
        for(int i=0;i<40;i++){
            var x=old.Acquire();var y=fix.Acquire();
            for(int j=0;j<1024;j++){
                var p=Cell(rng.Next(4096));var state=(PointOccupancy)rng.Next(3);
                old.Set(p,state);fix.Set(p,state);
            }
            Check(old.Acquire()==x&&fix.Acquire()==y,"staging");
            var next=old.Publish();var v=fix.Publish();
            for(int k=0;k<4096;k++)Check(next.GetCell(Cell(k))==v.GetCell(Cell(k))&&x.GetCell(Cell(k))==y.GetCell(Cell(k)),"correction");
        }
    }
}
