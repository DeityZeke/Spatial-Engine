using Godot;
using Spatial.Activity;
using SpatialLab.Smoke;
using N=Spatial.Next;

public partial class ActivityLab
{
    bool consolidation;
    int extra,policy=3,stride=1,shownAt;
    readonly Observation?[] shown=new Observation?[2],prior=new Observation?[2];
    readonly long[] pubBytes=new long[2];
    readonly SmokeField[] contacts=new SmokeField[3];
    readonly string[] policies=["Point","Local","Words","Neighborhood"];

    void PrepareContacts()
    {
        for(int j=0;j<3;j++)
        {
            using var stream=typeof(ActivityLab).Assembly.GetManifestResourceStream("C3-1024.br")!;
            var f=contacts[j]=SmokeField.LoadStart(stream);
            f.UseConnectivity((Connectivity)j);
            if(roof)f.Bind(Discharge.Passive,[new(1,Surface.Ceiling,-14,-14,1)]);
        }
    }
    void Neighbors(N.OccupancyWorld w)
    {
        for(int j=0;j<extra;j++)
        for(int x=0;x<8;x++)for(int y=0;y<8;y++)
        foreach(int k in new[]{0,7})
        {
            int lo=16+j*10;
            w.Set(new(lo+x,k,y),N.PointOccupancy.Occupied);
            w.Set(new(lo+k,x,y),N.PointOccupancy.Occupied);
            w.Set(new(lo+x,y,k),N.PointOccupancy.Occupied);
        }
    }
    void Overlay(int i,Observation v,Action<Cell,Color,int> mark)
    {
        var t=models[i].Diagnostics!;
        var ice=new Color(.32f,.72f,1,.48f);
        var violet=new Color(.76f,.33f,1,.78f);
        var warm=new Color(1,.51f,.14f,.85f);
        var mint=new Color(.19f,1,.73f,.64f);
        if(mode is 17 or 18)
        {
            var f=contacts[i==0?0:mode==17?1:2];
            Cell Locate(Site p)=>At(new(5+p.X*.25f,p.Y*.25f,5+p.Z*.25f));
            if(mode==18)foreach(var p in f.ReconstructionOwners())mark(Locate(p),warm,1);
            else foreach(var face in f.OrderedContacts())
                mark(Locate(face.A),i==1&&face.A.Align(4)==face.B.Align(4)?violet:ice,1);
            return;
        }
        if(mode==24)
        {
            foreach(var (p,m) in v.Inventory())if(m<1e-6)mark(p,warm,1);
        }
        if(history)return;
        if(mode is 14 or 15 or 16)
        {
            foreach(var group in t.Queries.Where(p=>p.Y>=0&&p.X>=0&&p.Z>=0).GroupBy(p=>p.Key(scale)))
                mark(group.Key,mode==15&&group.Count()>64?warm:mode==16&&i==1?mint:ice,scale);
        }
        if(mode==19)foreach(var p in t.Modified)mark(p,warm,1);
        if(mode==20)foreach(var p in t.Fading)mark(p,ice,1);
        if(mode==21)
        {
            var changed=t.Modified.ToHashSet();
            foreach(var (p,m) in v.Inventory())if(!changed.Contains(p))mark(p,mint,1);
        }
        if(mode==22)foreach(var p in t.Native)mark(p,violet,4);
        if(mode==23)
        {
            var last=prior[i];
            foreach(var (p,m) in v.Inventory())mark(p,last?.Read(p)!=m?warm:v.SharesLayout(last!)?mint:ice,1);
        }
        if(mode==25)foreach(var p in t.Endpoints)mark(p,mint,1);
    }

    void WorkRows(Action<string,string> row)
    {
        var f=models[focus];var t=f.Diagnostics!;var v=shown[focus]!;
        row("Lookup",focus==0?"Point":policies[policy]);
        row("Extra shells",extra.ToString());
        row("Wet · slots",$"{f.Active:N0} · {f.Slots:N0}");
        row("Changed",t.Modified.Distinct().Count().ToString("N0"));
        row("Dissipating",t.Fading.Count.ToString("N0"));
        row("Endpoints",t.Endpoints.Count.ToString("N0"));
        row("Requests",t.Queries.Count.ToString("N0"));
        row("Unique m³",t.Queries.Select(p=>p.Key(scale)).Distinct().Count().ToString());
        row("Directory ∑",focus==0||policy==0?"point / request":f.Lookups.ToString("N0"));
        row("Masks · hits ∑",$"{f.WordLoads} · {f.Reuses:N0}");
        var c=contacts[focus==0?0:mode==17?1:2];
        row("C3 stored",c.StoredContacts.ToString("N0"));
        row("C3 reconstructed",c.LastConstructed.ToString("N0"));
        row("Derived",c.Derived.ToString("N0"));
        row("Native blocks ∑",f.NativeBlocks.ToString("N0"));
        row("Updated slots ∑",f.Applied.ToString("N0"));
        row("Inventory",$"{f.Issued-f.Dissipated-f.Displaced-f.Discarded:0.00000}");
        row("Lost by cutoff",$"{f.Discarded:G4}");
        row("Arrays B",f.Payload.ToString("N0"));
        row("Published B",pubBytes[focus].ToString("N0"));
        row("Shared values",v.SharedValues.ToString("N0"));
        row("Held values",(held[focus]?.Values??0).ToString("N0"));
        row("Stride · age",$"{stride} · {(step-(history?heldAt:shownAt))*.025:0.000} s");
        double Ms(long n)=>1000d*n/System.Diagnostics.Stopwatch.Frequency;
        row("Step · edit ms",$"{Ms(elapsed[focus]):0.00} · {Ms(geometry):0.00}");
    }
}
