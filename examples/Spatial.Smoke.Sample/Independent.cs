using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{

    // This assembly references only Spatial.Smoke, and uses the same public
    // surface as a separate consumer. Read a published state on a slower clock.
    static void Consumer()
    {
        var world=new OccupancyWorld(new(4,4,4,4));
        var f=new SmokeField(SmokeMode.Adaptive,occupancy:world.Acquire());
        var old=f.Publish();
        List<object> rows=[];
        Source(f,-10);Source(f,10,0,.000001,1);
        int both=0;double maxJump=0;
        for(int tick=1;tick<=120;tick++)
        {
            if(tick==11) Off(f,1);
            if(tick==61) Source(f,-6);
            f.Advance(.05);
            if(tick%5!=0) continue;
            var v=f.Publish();
            var ledger=v.Ledger;
            Check(old.Ledger.Current==0 && old.Cells.Length==8 && old.Geometry!.Value.SharesPublicationWith(world.Acquire()),"retained");
            int occupied=0,eligible=0;
            double mergedMass=0;
            foreach(var c in v.Cells)
            {
                if(c.Mass>0) occupied++;
                if(c.Eligible && c.Mass>0){eligible++;mergedMass+=c.Mass;}
            }
            if(eligible>0 && f.Finest==1) both++;
            double point=Value(v,new(-10,1,0));
            double lower=v.Quantity(new(-16,0,-16),new(16,16,16));
            double upper=v.Quantity(new(-16,16,-16),new(16,32,16));
            maxJump=Math.Max(maxJump,Math.Abs(upper+lower-ledger.Current));
            Check(Math.Abs(ledger.Current-(tick*.1+Math.Min(tick,10)*.05e-6))<1e-9,"input");
            rows.Add(new{tick,occupied,eligible,mergedMass,point,upper,lower,f.Records,f.Merges,f.Splits});
            Audit(v);
        }
        var held=f.Publish();
        Off(f);
        world.StageCell(new(-2,0,0),true);
        double loss=held.Quantity(new(-8,0,0),new(-4,4,4));
        f.Replace(world.Publish());
        var next=f.Publish();
        Check(loss>0 && Math.Abs(next.Ledger.Displaced-loss)<1e-9 && maxJump<1e-9,"support");
        Check(!held.Geometry!.Value.SharesPublicationWith(world.Acquire()) &&
            next.Read(new(-8,0,0),out _)==Coverage.Solid && Value(held,new(-8,0,0))>0,"isolation");
        world.StageCell(new(-2,0,0),false);
        f.Replace(world.Publish());
        Check(Value(f.Publish(),new(-8,0,0))==0,"new air");
        var deps=typeof(SmokeField).Assembly.GetReferencedAssemblies().Select(a=>a.Name!).ToArray();
        Check(deps.All(name=>!name.StartsWith("Spatial.") || name=="Spatial.Core"),"independence");
        Save(new{rows,both,maxJump,loss,deps,ledger=next.Ledger});
    }
}
