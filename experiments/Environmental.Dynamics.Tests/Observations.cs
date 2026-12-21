static partial class Program
{
    static void WindCoordinates()
    {
        Require(WindAxes.DomainVelocity(System.Numerics.Vector3.UnitX)==(1,0,0),"east");
        Require(WindAxes.DomainVelocity(-System.Numerics.Vector3.UnitZ)==(0,1,0),"north");
        Require(WindAxes.DomainVelocity(System.Numerics.Vector3.UnitY)==(0,0,1),"up");
        double east=(1L<<34)+.125,north=-(1L<<34)+.25;
        var p=WindAxes.WorldPosition(east,north,150);
        Require(p==new Position(east,150,-north)&&WindAxes.DomainPosition(p)==(east,north,150d),"position");
        var wind=Velocity.Constant(WindAxes.WorldVelocity(2,7,-3));
        var v=WindAxes.DomainVelocity(wind.Sample(p,10));
        Require(v.East==2&&v.North==7&&v.Up==-3,"sample round trip");
        var horizontal=Velocity.Procedural(new(new(1,0,3),new(.5f,0,2),.01,.1,42));
        Require(WindAxes.DomainVelocity(horizontal.Sample(p,10)).Up==0,"horizontal waves");
        Console.WriteLine("PASS wind axes, signed basis, translated double position and observed velocity");
    }

    // Expected indices come from the enumerated face, independent of lookup arithmetic.
    static IEnumerable<(double point,int cell)> FaceProbes(double lower,double pitch,int count)
    {
        for(int i=0;i<=count;i++)
        {
            double face=lower+i*pitch;
            yield return (BitDecrement(face),i-1);
            yield return (face,i<count?i:-1);
            yield return (BitIncrement(face),i<count?i:-1);
        }
        yield return (double.NaN,-1);
        yield return (double.NegativeInfinity,-1);
        yield return (double.PositiveInfinity,-1);
    }

    static void ObservationBoundaries()
    {
        int probes=0;
        foreach(long origin in new[]{0L,1L<<34,-(1L<<34)})
        {
            var s=new Case("faces",Origin:origin,Extent:48000);
            var slice=new Slice(s,true);
            for(int i=0;i<slice.N;i++)slice.T[i]=i;
            Frame f=slice.Publish();
            void Check(double x,double z,int expected)
            {
                probes++;
                if(expected<0)Invalid(()=>f.Read(s,x,z));
                else Require(f.Read(s,x,z)==expected,$"section face {x} {z} expected {expected}");
            }
            foreach(var (p,i) in FaceProbes(origin-12000,375,64))
                Check(p,0,i*slice.Z);
            foreach(var (p,k) in FaceProbes(0,150,12))
                Check(origin-12000,p,k);
            Require(f.Read(s,BitDecrement(origin+12000d),BitDecrement(1800d))==slice.N-1,"last cell");

            var scene=new IslandLab.Scene("faces","ocean",East:origin,North:-origin);
            var ocean=new IslandLab.Frame(new IslandLab.Atmosphere(scene));
            foreach(var (p,i) in FaceProbes(origin-12000,750,32))
            {
                Require(scene.Index(p,-origin-12000)==i,"island east face");
                Require(ocean.Sample(p,-origin-12000,0,0).HasValue==(i>=0),"island east support");
                probes++;
            }
            foreach(var (p,j) in FaceProbes(-origin-12000,750,32))
            {
                Require(scene.Index(origin-12000,p)==(j<0?-1:j*32),"island north face");
                Require(ocean.Sample(origin-12000,p,0,0).HasValue==(j>=0),"island north support");
                probes++;
            }
            foreach(var (p,k) in FaceProbes(0,300,6))
            {
                var reading=ocean.Sample(origin,-origin,p,0);
                Require(k<0?reading==null:reading?.LayerCentre==(k+.5)*300,"island layer");
                probes++;
            }
        }
        Console.WriteLine($"PASS {probes} section and island axis probes, exact and adjacent faces, nonfinite inputs and translated origins");

        foreach(int offset in new[]{1500,-1500,0})
        {
            var s=new Case("terrain","ridge",Offset:offset);
            var ridge=new Slice(s,true);
            var f=ridge.Publish();
            var supplied=new ColumnGeometry(64,1,12,375,150,ridge.Heights);
            var mapped=new Slice(s,true,geometry:supplied).Publish();
            if(offset==1500)
            {
                Require(f.Read(s,3187.5,300)==ridge.Base(2),"shifted air");
                Invalid(()=>f.Read(s,4312.5,300));
            }
            ridge.Advance(60);
            for(int x=0;x<ridge.X;x++)
            {
                double east=ridge.Local(x),bottom=ridge.Heights[x]*s.Dz;
                foreach(var held in new[]{f,mapped})
                {
                    Invalid(()=>held.Read(s,east,BitDecrement(bottom)));
                    Require(held.Read(s,east,bottom)==ridge.Base(ridge.Heights[x]),"terrain surface");
                    Require(held.Read(s,east,BitIncrement(bottom))==held.Read(s,east,bottom),"terrain air");
                }
            }
        }
        Console.WriteLine("PASS held terrain support across three ridge offsets, direct and supplied");
    }
}
