using ChunkLab;
using Tuned;
namespace Baseline;
static partial class Program
{
    static PointOccupancy[] Pattern(string s)
    {
        if(s=="mixed"){var map=Map("checker");map[0]=Nonresident;return map;}
        if(s is not ("two" or "eight" or "forest" or "line" or "random64" or "layer"))return Map(s);
        var rng=new Random(71623);
        var random=Enumerable.Range(0,4096).OrderBy(_=>rng.Next()).Take(64).ToHashSet();
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            return (s switch{
                "two"=>x<8&&y<4&&z<2,"eight"=>x<8&&y<8&&z%4==0&&z<8&&x%4<2,
                "line"=>x<2&&z<2,"layer"=>x<8&&y==5&&z<8,"random64"=>random.Contains(i),
                _=>x%5==2&&z%5==2&&y<12||y>=9&&y<13&&x%5!=0&&z%5!=0&&rng.Next(3)!=0
            })?Occupied:Empty;
        }).ToArray();
    }
    static readonly string[] Cases=["empty","full","gap","single","hole","brick64","two","eight","spread64","wall64",
        "line","layer","random64","door","room","bands","columns","dense","checker","mixed","forest"];
    static IEnumerable<GridPoint> Cube(GridPoint p,int n){
        for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)yield return new(p.X+x,p.Y+y,p.Z+z);
    }
}
