namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    internal Action<RoomHeat,double>? Audit { get; set; }
    internal void InspectPrediction(HashSet<(RoomPoint P,int H)> considered,bool full)
    {
        foreach(var n in leaves)
        {
            if(full) considered.Add((n.P,n.H));
            else if(n.Active && n is Site s)
            {
                considered.Add((n.P,n.H));
                foreach(var edge in s.Links) considered.Add((edge.Other.P,edge.Other.H));
            }
        }
    }
    // Paused writer only. Predict overwrites scratch and flags at the beginning of
    // every adaptive step. Restore flags and instrumentation after preview.
    internal (RoomPoint P,int H)[] Preview(double seconds)
    {
        if(mode<3 || Locality==3) return [];
        var old=leaves.Select(n=>n.Pending).ToArray();
        long saved=DemandCount;
        Predict(Math.Min(Math.Min(seconds,.1),Stable));
        var result=requests.Select(n=>(n.P,n.H)).ToArray();
        requests.Clear();
        DemandCount=saved;
        foreach(var n in leaves) n.Pending=old[n.Slot];
        return result;
    }
}
