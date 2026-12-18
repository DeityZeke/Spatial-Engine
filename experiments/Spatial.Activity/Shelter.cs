using Spatial.Next;
namespace Spatial.Activity;

/// <summary>Finite +X, binary upstream shelter over verified lines. No wake or recovery model.</summary>
public sealed class Shelter
{
    readonly Dictionary<int,byte>? points;
    readonly List<(int Start,int End)>? runs;
    public int Count=>points?.Count??runs!.Count;
    public Shelter(OccupancyView geometry,bool intervals)
    {
        if(intervals)runs=[];else points=[];
        for(int z=0;z<16;z++)
        for(int x=0;x<64;x++)
        {
            var state=geometry.GetCell(new(x,0,z));
            if(state==PointOccupancy.Nonresident)throw new ArgumentException("Unverified");
            if(state!=PointOccupancy.Occupied)continue;
            if(intervals)runs!.Add((64*z+x,64*z+64));
            else for(int i=x;i<64;i++)points!.Add(64*z+i,1);
            break;
        }
    }
    public bool Blocked(int x,int z)
    {
        if((uint)x>=64||(uint)z>=16)throw new ArgumentException();
        int i=z*64+x;
        if(points!=null)return points.ContainsKey(i);
        foreach(var r in runs!)if(i>=r.Start&&i<r.End)return true;
        return false;
    }
    public static bool Ray(OccupancyView geometry,int x,int z)=>
        geometry.Cast(new(default,new(64,16,16)),new(new(x+.5,.5,z+.5),new(-1,0,0),x+.5),RayQuery.Any).Proof switch
        {RayProof.Hit=>true,RayProof.Miss=>false,_=>throw new ArgumentException("Unverified")};
}
