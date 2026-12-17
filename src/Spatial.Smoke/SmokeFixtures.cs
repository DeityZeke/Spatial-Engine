using System.Runtime.CompilerServices;
[assembly:InternalsVisibleTo("Spatial.Smoke.Sample")]

namespace SpatialLab.Smoke;

public sealed partial class SmokeField
{
    // Test-only snapshots for repeated cost windows. Rebuild contacts from
    // the same ordered leaves before the clock starts. Never used for edits.
    internal SmokeField Restart(bool diagnostics)
    {
        if(half!=16||geometry.HasValue||vent||Decay!=0)throw new InvalidOperationException();
        var copy=new SmokeField(mode,diagnostics:diagnostics,policy:Policy)
            {Seconds=Seconds,issued=issued,nextMerge=nextMerge,sites=sites};
        foreach(var pair in emitters)copy.emitters.Add(pair.Key,pair.Value);
        if(pitch!=0)mass.CopyTo(copy.mass,0);
        else
        {
            static Node Clone(Node n)=>new(n.P,n.H,n.Born,n.Slab)
                {M=n.M,Forced=n.Forced,Kids=n.Kids?.Select(Clone).ToArray()};
            foreach(var r in roots)copy.roots[r.Key]=Clone(r.Value);
            copy.edges.Capacity=edges.Capacity;
            copy.leaves.Capacity=leaves.Capacity;
            copy.dirty=true;copy.Connect();Array.Clear(copy.Ticks);
        }
        return copy;
    }

    // Manufactured initial condition only. Charge all quantity once.
    internal void Seed(Func<Site,double> concentration)
    {
        if(Seconds!=0||geometry.HasValue||half!=16||initial!=0)throw new InvalidOperationException();
        for(int x=-16;x<16;x++)for(int z=-16;z<16;z++)for(int y=0;y<32;y++)
        {
            Site p=new(x,y,z);
            double m=concentration(p)/64;Require(m);
            if(m==0)continue;
            if(pitch>0)mass[Index(p)]+=m;
            else{Touch(p,false);Find(p)!.M=m;}
            initial+=m;
        }
        Connect();
    }
    internal void PackFixture()
    {
        if(Seconds!=0||initial==0)throw new InvalidOperationException();
        if(pitch>0)return;
        foreach(var b in branches)b.Born=-2;
        Merge();Merge();
    }
    double initial;
}
