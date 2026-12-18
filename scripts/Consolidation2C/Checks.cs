global using Spatial.Activity;
global using SpatialLab.Smoke;
global using N=Spatial.Next;
namespace Baseline;

static partial class Program
{
    static readonly Cell Origin=new(18,3,18);
    static readonly Aperture[] Hatch=[new(3,Surface.Ceiling,-2,-2,4)];
    static readonly Aperture[] Walls=[new(1,Surface.West,0,-4,8),new(2,Surface.East,0,-4,8)];
    static SmokeField Room(int lane,string scene)
    {
        var f=new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile)
            {SkipEmptyExterior=lane==1,LazyExterior=lane==2};
        f.Bind(Discharge.Passive,scene=="walls"?Walls:Hatch);
        if(scene!="dry")f.Set(1,new(0,scene=="wet"?31:1,0),2);
        return f;
    }

    static void Same(SmokeView a,SmokeView b)
    {
        var x=a.Ventilation!;var y=b.Ventilation!;
        Check(a.Cells.SequenceEqual(b.Cells)&&a.Ledger==b.Ledger&&a.Seconds==b.Seconds&&
            Math.Abs(b.Ledger.Residual)<1e-8&&x.Revision==y.Revision&&x.Inventory==y.Inventory&&
            x.Height==y.Height&&x.Law==y.Law&&x.RoofNet==y.RoofNet&&x.WallExit==y.WallExit&&
            x.OuterExit==y.OuterExit&&x.Outlets.SequenceEqual(y.Outlets)&&
            x.ExteriorMass.SequenceEqual(y.ExteriorMass),"ordered exterior");
    }

    static void ExteriorProof()
    {
        foreach(string scene in new[]{"walls","wet","dry"})
        {
            var lanes=Enumerable.Range(0,3).Select(i=>Room(i,scene)).ToArray();
            var f=lanes[2];
            List<SmokeView[]> history=[];
            double closed=0;
            int arrival=-1;
            for(int i=0;i<(scene=="wet"?206:13);i++)
            {
                foreach(var x in lanes)
                {
                    if(i==8)
                    {
                        x.Remove(1);
                        if(scene!="walls")x.Bind(Discharge.Sealed,[]);
                        if(scene=="wet")x.Decay=4;
                    }
                    if(i==201)
                    {
                        Check(f.ExteriorCells==0&&f.ExteriorStops==1,"charged retirement");
                        x.Bind(Discharge.Passive,Hatch);x.Set(2,new(0,31,0),2);
                    }
                    if(i>0)x.Advance(.025);
                }
                var v=lanes.Select(x=>x.Publish()).ToArray();
                var y=v[2].Ventilation!;
                Check(y.Concentration(new(0,32,0))==v[0].Ventilation!.Concentration(new(0,32,0)),"dry sample");
                if(y.Inventory>0&&arrival==-1)arrival=i;
                if(i==9)closed=y.Inventory;
                for(int j=1;j<3;j++)
                {
                    Same(v[0],v[j]);
                    Check(lanes[0].Transfers==lanes[j].Transfers&&lanes[0].Sources==lanes[j].Sources,"transfer history");
                }
                if(i is 0 or 1 or 2 or 7 or 9 or 200 or 205)
                {
                    history.Add(v);
                    Log(new{kind="lifecycle",scene,i,y.Inventory,y.RoofNet,y.OuterExit,y.StoredCells,
                        outlet=y.Outlets.ToArray(),v[2].Ledger,f.ExteriorStarts,f.ExteriorStops});
                }
            }
            foreach(var old in history){Same(old[0],old[1]);Same(old[0],old[2]);}
            Check(f.ExteriorCellsChecked==0&&(scene=="wet"?closed>0&&f.ExteriorStarts==2:f.ExteriorCells==0),"lazy");
            Log(new{kind="closure",scene,closed,arrival,held=history.Count,checks=lanes.Select(x=>x.ExteriorCellsChecked)});
        }
        var empty=new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile);
        empty.Bind(Discharge.Passive,Walls);empty.Advance(.25);
        Log(new{kind="historical",empty.Steps,empty.ExteriorContacts,empty.RequestedTiles,empty.Links});
    }

    static double Audit(Plume f)
    {
        var sum=f.Publish().Inventory().Sum(x=>x.Mass);
        Check(Math.Abs(sum+f.Discarded+f.Dissipated+f.Displaced-f.Issued)<1e-8,"inventory");
        return sum;
    }
    static void FineProof()
    {
        var oracle=new SmokeField(SmokeMode.Fine){Decay=.02};
        var fields=new[]{new Plume(new(8,4)),new(new(8,4),adaptive:true),new(new(8,4),8),new(new(8,4),16),new(new(8,4),adaptive:true)};
        double max=0;
        for(int tick=1;tick<=112;tick++)
        {
            if(tick is 1 or 18)
            {
                int x=tick==1?2:9;
                oracle.Set(1,new(x-16,2,-14),2);oracle.Set(2,new(-9,2,-14),1);
                foreach(var f in fields){f.Set(1,new(x,2,2),2);f.Set(2,new(7,2,2),1);}
            }
            if(tick==80)
            {
                oracle.Remove(1);oracle.Remove(2);
                foreach(var f in fields){f.Remove(1);f.Remove(2);}
            }
            oracle.Advance(.025);
            foreach(var f in fields){f.Decay=.02;f.Step();}
            if(tick is not (1 or 2 or 10 or 19 or 48 or 80 or 112))continue;
            var v=oracle.Publish();
            foreach(var f in fields)
            {
                var state=f.Publish();
                foreach(var x in v.Cells)
                {
                    Cell p=new(x.P.X+16,x.P.Y,x.P.Z+16);
                    double err=Math.Abs(state.Read(p)!.Value-x.Mass);
                    max=Math.Max(err,max);
                    Check(err<=1e-10+1e-9*x.Mass,"fine differential");
                }
                Check(Math.Abs(Audit(f)-v.Ledger.Current)<1e-8,"fine balance");
            }
            var observed=fields[1].Publish().Inventory().ToArray();
            Check(observed.SequenceEqual(fields[4].Publish().Inventory()),"repeat");
            Log(new{kind="fine",tick,max,v.Ledger,active=observed.Length,top=observed.Where(x=>x.P.Y==31).Sum(x=>x.Mass),
                centroid=observed.Sum(x=>x.Mass*(x.P.Y+.5)*.25)/v.Ledger.Current});
        }
    }

    static void Events()
    {
        var w=new N.OccupancyWorld();
        Cell p=new(7,3,7);
        w.Set(new(1,1,1),N.PointOccupancy.Occupied);
        w.Set(new(3,3,3),N.PointOccupancy.Nonresident);
        var f=new Plume(new(256,4,w.Publish()),adaptive:true);
        var initial=f.Publish();
        for(int i=0;i<10000;i++)f.Step();
        Check(ReferenceEquals(initial,f.Publish())&&initial.Read(p)==0&&initial.Read(new(12,12,12))==null&&
            initial.Read(new(1024,0,0))==null&&f.Values==0&&f.Inspections==0,"idle");
        f.Set(1,p,1);f.Step();f.Remove(1);
        var first=f.Publish();
        f.Step();Check(f.Publish().Read(p.Move(1,1))==null,"sealed");
        w.Set(new(1,1,1),N.PointOccupancy.Empty);f.Replace(w.Publish());f.Step();
        var open=f.Publish();
        Check(open.Read(p.Move(1,1))>0&&open.Read(p.Move(1,2))==0,"one hop");
        for(int i=0;i<4;i++)
        {
            w.Replace(default,4,N.PointOccupancy.Occupied);f.Replace(w.Publish());
            Check(f.Blocks==0&&Audit(f)==0,"retire");
            w.Replace(default,4,N.PointOccupancy.Empty);f.Replace(w.Publish());
            f.Set(1,p,1);f.Step();f.Remove(1);
            Check(f.Active==1&&Audit(f)==.025,"clean restart");
        }
        Check(first.Read(p)==.025&&initial.Read(p)==0&&open.Read(p.Move(1,1))>0,"history");
        Log(new{kind="events",f.Starts,f.Stops,f.Displaced,f.Issued,f.Revision});
        foreach(bool changing in new[]{false,true})
        {
            var plume=new Plume(new(64,4));
            plume.Set(1,Origin,2);
            for(int i=0;i<20;i++)
            {
                if(changing)plume.Provider=i switch
                {
                    0=>p=>new Influence(.4+p.Y*.01,.3,1.9),
                    8=>p=>p.Y<4?null:new Influence(.2,-.1,1.6),
                    15=>null,_=>plume.Provider
                };
                plume.Step();
            }
            double m=Audit(plume);
            Log(new{kind="provider",changing,plume.Samples,plume.Missing,x=plume.Publish().Inventory().Sum(v=>v.Mass*v.P.X)/m,
                y=plume.Publish().Inventory().Sum(v=>v.Mass*v.P.Y)/m});
        }
        var slab=Layer(true);
        var snapshot=slab.Publish();
        Check(snapshot.Values<slab.Slots,"slab");
        slab.Set(1,default,1);slab.Step();
        Check(snapshot.Read(default)==0&&slab.Publish().Read(default)>0,"refine");
        Log(new{kind="layer",snapshot.Values,slab.Slots,slab.Collapses,slab.Refinements,mass=Audit(slab)});
    }
}
