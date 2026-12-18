global using ModuleExample;
global using Spatial.Carrier;
global using SpatialLab.Smoke;
global using SpatialLab.Thermal;
global using SpatialLab.Scaling;
global using N = Spatial.Next;
namespace Baseline;

static partial class Program
{
    static void Register(string id)
    {
        if (id == "proof") Proof();
        else Measure(id);
    }

    // Compare common locations in dyadic units. Negative values round toward minus infinity.
    static long Address(double metres,int power)
    {
        if (power is < -10 or > 10) throw new ArgumentOutOfRangeException(nameof(power));
        return checked((long)Math.Floor(Math.ScaleB(metres,-power)));
    }

    static void Proof()
    {
        var lattice = new DomainLattice(maxDepth:10, rootExponentX:5, rootExponentY:5, rootExponentZ:5);
        int addresses=0;
        foreach (int power in new[] { 2,0,-2,-5 })
        foreach (long n in new long[]{-1L<<35,-17,-1,0,1,16,1L<<35})
        foreach (double offset in new[]{-.03125,0,.03125})
        {
            double p = n + offset;
            long index = Address(p,power);
            var key = lattice.Resolve(new(p,0,0),5-power);
            var bounds = lattice.GetFinestBounds(key);
            long tick = (long)Math.Floor(p*32);
            Check(index==(long)Math.Floor(p/Math.Pow(2,power)) && bounds.Min.X==index*(1L<<(5+power))
                && tick>=bounds.Min.X && tick<bounds.Max.X,"half-open overlap");
            Check(lattice.TryGetParent(key,out var parent) &&
                lattice.GetFinestBounds(parent).Min.X == (index>>1)*(1L<<(6+power)), "parent");
            addresses++;
        }
        Log(new {kind="alignment",addresses});

        foreach(double speed in new[]{0d,.5,2,3})
        {
            var actual=Duct.Air(speed);
            PortLink[] links=[new(0,-1,0,-speed),new(1,-1,0,speed),new(0,1,1,0)];
            var prior=PortProjection.Balance(2,links);
            var uniform=Duct.Advance(actual,30,30,30,.1);
            var pulse=Duct.Advance(actual,60,20,20,.1);
            Check(actual.Faces[2].Rate==links[2].Q && prior.After==actual.Residual &&
                Math.Abs(uniform.Left-30)+Math.Abs(uniform.Right-30)<=1e-9 &&
                Math.Abs(pulse.Right-20-4*speed)<1e-9 &&
                Math.Abs(pulse.Left+pulse.Right-80-pulse.Net)<1e-9,"carrier");
        }
        var openings = new BalancedFlux(2,[new(0,-1,0,-1),new(0,1,1,0),new(1,-1,1,0)]);
        Check(Math.Abs(openings.Faces[2].Rate-1)<1e-9, "open boundary");

        foreach(string name in Shapes)
        {
            var w=Exposure.Scene(name);
            var v=w.Acquire();
            var cache=new Exposure(v);
            int lit=0, unknown=0, opening=0,bypass=0;
            for(int z=0;z<16;z++)
            {
                bool wall=false,gap=false;
                for(int x=0;x<16;x++)
                {
                    var state=v.GetCell(new(x,0,z));
                    wall |= state==N.PointOccupancy.Occupied;
                    gap |= state==N.PointOccupancy.Nonresident;
                    var expected=wall?N.RayProof.Hit:gap?N.RayProof.Unresolved:N.RayProof.Miss;
                    Check(cache.Read(x,z)==expected && Exposure.Direct(v,x,z)==expected,"shelter "+name);
                    if(expected==N.RayProof.Unresolved) unknown++;
                    if(expected!=N.RayProof.Miss)continue;
                    lit++;
                    if(x==15 && z is 7 or 8)opening++;
                    if(x==15 && z is <2 or >=14)bypass++;
                }
            }
            Check(name!="sealed" || lit==0,"sealed room");
            w.Replace(default,16,N.PointOccupancy.Empty);
            var clear=new Exposure(w.Publish());
            for(int z=0;z<16;z++) Check(clear.Read(15,z)==N.RayProof.Miss && cache.Read(15,z)==Exposure.Direct(v,15,z),"restore");
            Log(new{kind="exposure",name,lit,unknown,opening,bypass});
        }
        foreach(bool roof in new[]{false,true})
        {
            var a=Smoke(false,roof); var b=Smoke(true,roof); var c=Smoke(true,roof);
            var held=a.Publish();
            for(int i=1;i<=16;i++)
            {
                foreach(var f in new[]{a,b,c})
                {
                    if(i==9){ f.Remove(1); if(roof) f.Bind(Discharge.Sealed,[]); }
                    f.Advance(.025);
                }
                var full=a.Publish();
                Equal(full,b.Publish());
                if(i%4==0)Equal(full,c.Publish());
                if(roof && i==8)Check(full.Ventilation!.Inventory>0,"roof transfer");
            }
            Check(held.Ledger.Current==0 && held.Ventilation!.Inventory==0 &&
                (roof?b.ExteriorStepsSkipped==0:b.ExteriorStepsSkipped>0),"empty exterior proof");
            Log(new{kind="exteriorProof",roof,reference=a.ExteriorContacts,actual=b.ExteriorContacts,b.ExteriorCellsChecked,b.ExteriorStepsSkipped});
        }
        foreach(var mode in new[]{(Input.None,Input.None),(Input.Zero,Input.Zero),
            (Input.Prescribed,Input.None),(Input.None,Input.Prescribed),(Input.Observed,Input.None),
            (Input.None,Input.Observed),(Input.Observed,Input.Observed),(Input.Missing,Input.Stale)})
        {
            var room=new Room(true){CarrierEnabled=true};
            var repeat=new Room(false){CarrierEnabled=true};
            for(int i=0;i<8;i++)
            {
                room.Tick(mode.Item1,mode.Item2);
                repeat.Tick(mode.Item1,mode.Item2);
                Equal(room.Plume,repeat.Plume);
            }
            Check(room.Heat.Acquire().Measure().AbsoluteErrorJ<1e-8 && room.Heat.Substeps>0 &&
                Math.Abs(room.DuctLeft+room.DuctRight-80-room.DuctNet)<1e-9,"heat ledger");
            Check(room.WindState==(mode.Item1==Input.Prescribed?Input.Observed:mode.Item1) &&
                room.HeatState==mode.Item2 && (room.Smoke.Samples>0)==(room.Speed>0),"provider");
            Log(new{kind="coupling",wind=mode.Item1.ToString(),heat=mode.Item2.ToString(),room.Speed,room.Smoke.Samples,
                room.Smoke.TemperatureReads,room.Plume.Ledger,room.DuctRight,room.Queries,room.Heat.Substeps});
        }
        var app=new Room(true);
        app.Tick(Input.Observed,Input.Observed);
        var old=app.Plume;
        var oldHeat=app.Heat.Acquire();
        var previous=app.Smoke.Drift!;
        app.Door(false);
        Check(!app.Smoke.Acquire(previous),"stale support");
        app.Tick(Input.Observed,Input.Observed);
        Check(app.Speed==0 && app.Heat.Acquire().Measure().AbsoluteErrorJ<1e-8,"closed");
        app.Door(true);
        app.Tick(Input.Observed,Input.Observed);
        Check(app.Speed==2,"reopen");
        app.SetSource(false);
        var energy=app.Heat.Acquire().InjectedJ;
        double emitted=app.Plume.Ledger.Emitted;
        foreach(var choice in new[]{Input.None,Input.Stale,Input.Missing,Input.Zero,Input.Prescribed,Input.Observed})
        {
            app.Tick(choice,choice);
            Check(app.Heat.Acquire().InjectedJ==energy && app.Plume.Ledger.Emitted==emitted &&
                app.Plume.Ledger.Current>0 && old.Seconds==.025 && oldHeat.InjectedJ==0,"retained");
        }
        var other=new Room();
        var twin=new Room();
        for(int i=0;i<8;i++)
        {
            other.Tick(Input.Observed,Input.Observed);
            twin.Tick(Input.None,Input.None);
        }
        Check(other.Heat.Acquire().Measure()==twin.Heat.Acquire().Measure() &&
            other.Geometry.Acquire().Revision==twin.Geometry.Acquire().Revision,"no foreign write");
        var g=other.Geometry;
        g.StageRegion(g.Lattice.ResolveFinest(default,3),OccupancyAuthority.Unavailable);
        var missing=g.Publish();
        try{other.Smoke.Replace(missing);throw new Exception("unknown smoke accepted");}
        catch(InvalidOperationException e) when(e.Message.Contains("Unresolved")){}
        try{other.Heat.BindGeometry(missing);throw new Exception("unknown heat accepted");}
        catch(InvalidOperationException e) when(e.Message.Contains("Unavailable")){}
        Check(other.Heat.Publish().Measure()==twin.Heat.Publish().Measure(),"rejection");
        Log(new{kind="verified",app.Step,app.Queries,app.Speed,emitted,energy});
    }

    static readonly string[] Shapes=["empty","sealed","wall","opening","posts","gap"];

    static SmokeField Smoke(bool skip,bool roof=false)
    {
        var field=new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile){SkipEmptyExterior=skip};
        field.Bind(Discharge.Passive,roof ? [new(3,Surface.Ceiling,-2,-2,4)] :
            [new(1,Surface.West,0,-4,8),new(2,Surface.East,0,-4,8)]);
        field.Set(1,new(0,roof?31:1,0),2);
        return field;
    }

    static void Equal(SmokeView a,SmokeView b)
    {
        var x=a.Ventilation!; var y=b.Ventilation!;
        Check(a.Cells.SequenceEqual(b.Cells) && a.Ledger==b.Ledger && Math.Abs(a.Ledger.Residual)<1e-8 &&
            a.Seconds==b.Seconds && x.Outlets.SequenceEqual(y.Outlets) && x.ExteriorMass.SequenceEqual(y.ExteriorMass) &&
            x.RoofNet==y.RoofNet && x.OuterExit==y.OuterExit && x.WallExit==y.WallExit,"smoke equality");
    }
}
