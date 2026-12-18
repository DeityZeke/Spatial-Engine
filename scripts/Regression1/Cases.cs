using SpatialLab.Smoke;
using ModuleExample;

namespace Baseline;
static partial class Program
{
    static readonly Aperture[] Port=[new(1,Surface.Ceiling,-14,-14,1)];
    static readonly Aperture[] More=[Port[0],new(2,Surface.Ceiling,8,8,2),new(3,Surface.West,4,-2,4)];

    static partial void Secondary()
    {
        Exterior();
        foreach(var job in jobs.ToArray())
            if(job.Model=="C3" && job.Case is "wet" or "closed" or "loaded")
                jobs.Add(job with { Model="C3-dup" });
        foreach(string name in new[]{"S","SH","SW","SHW","mix","idle","SHW8"})
        {
            Chamber Run(bool trace)
            {
                var c=new Chamber(name=="SHW8"?"SHW":name,trace);
                for(int i=0;i<(name=="SHW8"?8:1);i++) c.Run();
                return c;
            }
            var check=Run(true);
            Log(new{kind="fire",name,state=Digest(check.View!),detail=check.Detail()});
            foreach(string lane in new[]{"Draft","Draft-dup"})
                Add(name,lane,"fire",1,()=>Run(false).Smoke!.Transfers);
        }
        Trials("Full");
    }

    static partial void Contacts()
    {
        foreach(string mode in new[]{"Full","Patch","Hybrid"}) Trials(mode);
    }

    // Independent diagnostic pass after all normal measurements in worker one.
    static void Instrument()
    {
        var f=Fresh(trace:true);
        Emit(f);
        int ceiling=0;
        for(int i=1;i<=40960;i++)
        {
            f.Advance(.025);
            if(ceiling==0 && i<=320 && f.Publish().Cells.ToArray().Any(c=>c.P.Y+c.Height==32 && c.Mass>0))
                ceiling=i;
            if(i is 40 or 320 or 1920 or 5120 or 10240 or 20480 or 40960)
                Log(new{kind="phases",sec=i/40,ceiling,f.Ticks,state=Digest(f.Publish()),f.Transfers});
        }
    }

    static void SelectMode(SmokeField f,string mode)
    {
#if OPTIONS
        f.UseConnectivity(Enum.Parse<Connectivity>(mode));
#else
        Check(mode=="Full","Full only");
#endif
    }

    static void Trials(string mode)
    {
        foreach(string scene in new[]{"workshop","workshopSkip","pulse","static","replacement","openings","decay"})
        {
#if !OPTIONS
            if(scene=="workshopSkip")continue;
#endif
            bool workshop=scene.StartsWith("workshop",StringComparison.Ordinal);
            SmokeField f=null!;
            long copied=0,rebuilt=0,derived=0;
            void Reset(bool trace)
            {
                f=Loaded(trace:trace);
                SelectMode(f,mode);
                if(trace)f.AuditEnabled=true;
            }
            void Account()
            {
#if OPTIONS
                copied+=f.StoredContacts-f.LastConstructed;
                rebuilt+=f.LastConstructed;
                derived+=f.Derived;
#endif
            }
            long Run(bool trace)
            {
                if(workshop)
                {
                    var r=new ModuleExample.Room(scene=="workshopSkip",trace){CarrierEnabled=true};
                    f=r.Smoke;
                    SelectMode(f,mode);
                    if(trace) f.AuditEnabled=true;
                    for(int i=0;i<16;i++)
                    {
                        if(i is 4 or 9){r.Door(i==9); if(trace) Account();}
                        if(i==12)r.SetSource(false);
                        r.Tick(Input.Observed,Input.Observed);
                    }
                    return f.Transfers;
                }
                if(scene=="pulse")
                {
                    f.Bind(Discharge.Passive,Port);
                    if(trace) Account();
                    return f.Links;
                }
                if(scene=="decay")
                {
                    for(int i=0;i<4;i++) f.Remove(i);
                    f.Decay=.15;
                }
                if(scene=="replacement")
                {
                    var world=new OccupancyWorld(new DomainLattice(5,5,5,5));
                    for(int i=0;i<4;i++)
                    {
                        world.StageCell(new(2,7,2),i%2==0);
                        f.Replace(world.Publish());
                        if(trace) Account();
                        f.Advance(.025);
                    }
                }
                else for(int i=0;i<16;i++)
                {
                    if(scene=="openings" && i%8 is 0 or 2 or 5)
                    {
                        int count=f.Rebuilds;
                        f.Bind(i%8==5?Discharge.Sealed:Discharge.Passive,(i%8) switch {0=>Port,2=>More,_=>[]});
                        if(trace && count!=f.Rebuilds) Account();
                    }
                    f.Advance(.025);
                    if(scene=="openings")sink^=f.Publish().Cells.Length;
                }
                return f.Transfers;
            }
            if(!workshop)Reset(true);
            var held=workshop?null:f.Publish();
            string? before=held==null?null:Digest(held);
            Run(true);
            var view=f.Publish();
            Check(Math.Abs(view.Ledger.Residual)<1e-6 && (held==null||Digest(held)==before),"conservation or history");
            Log(new{kind="trial",mode,scene,state=Digest(view),view.Ledger,f.Transfers,f.Evaluations,f.Records,
                f.Links,f.EdgeCapacityBytes,f.EstimatedBytes,f.Splits,f.Merges,f.Rebuilt,f.Rebuilds,f.Ticks,
                copied,constructedAtEdit=rebuilt,derived,external=view.Ventilation?.Inventory});
            foreach(string lane in new[]{mode,mode+"-dup"})
                Add(scene,lane,"run",1,()=>Run(false),workshop?null:()=>Reset(false));
        }
    }
}
