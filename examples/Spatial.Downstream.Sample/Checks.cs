using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Numerics;
using System.Text.Json;

static partial class Program
{
    static string? directory;
    static readonly JsonSerializerOptions json = new() { IncludeFields=true };
    static void Save(string file,object value)
    {
        if(directory!=null) File.WriteAllText(Path.Combine(directory,file+".json"),JsonSerializer.Serialize(value,json));
    }
    static void Near(double a,double b,string test) => Require(Math.Abs(a-b)<=1e-6*Math.Max(1,Math.Abs(b)),test);

    static object Inspect(WindScene s,string name,SweepOptions options)
    {
        var view=s.Bind(options);
        var work=s.Last!;
        Require(view.Resolved && work.Failure==null && work.AreaError==0,"resolve "+name);
        Near(work.Prescribed,work.Outlet+work.Capacity+work.Inaccessible+work.EarlyRejected,name);
        int faces=0, still=0;
        double leak=0, peak=0;
        var sums=new double[s.Box.Length];
        for(int k=0;k<s.Box.Length;k++)
        for(int y=s.Box.Y;y<s.Box.Y+s.Box.Height;y++)
        for(int x=s.Box.X;x<s.Box.X+s.Box.Width;x++)
        {
            var a=s.At(x,y,k);
            bool solid=s.Geometry.GetCell(s.Box.Cell(x,y,k))==PointOccupancy.Occupied;
            Require(a.State!=AirState.Unresolved && (a.State==AirState.Solid)==solid,"geometry");
            if(solid) continue;
            if(a.State==AirState.Still) still++;
            sums[k]+=a.Velocity.Z;
            double speed=a.Velocity.Length();
            Require(double.IsFinite(speed) && speed<=4*work.Prescribed/s.Box.Area,"bound");
            peak=Math.Max(peak,speed);
            for(int d=0;d<6;d++)
            {
                int sign=d%2==0 ? -1 : 1;
                var cell=s.Box.Cell(x+(d<2?sign:0),y+(d/2==1?sign:0),k+(d>=4?sign:0));
                if(s.Geometry.GetCell(cell)!=PointOccupancy.Occupied) continue;
                faces++;
                leak+=Math.Max(0,sign*a.Velocity[d/2]);
            }
        }
        Near(leak,0,"leak "+name);
        Near(sums[^1],work.Outlet,"outlet");
        return new {name,work,faces,leak,peak,still,sums,view.PayloadBytes};
    }

    static void Verify()
    {
        List<object> cases=[];
        foreach (int radius in new[]{3,5})
        foreach (int reach in new[]{0,1,6})
        foreach (string label in new[]{"open","hole","closed"})
        {
            var s=WindScene.Wall(radius,wall:label=="open"?-1:3,shut:label=="closed");
            cases.Add(Inspect(s,$"{label}-{radius}-{reach}",new(Reach:reach,Audit:true)));
            Near(s.At(0,0,7).Velocity.Z,label=="closed"?0:label=="open"||reach==0?1:4,"central");
            Near(s.At(0,0,7).Velocity.Z,s.At(0,0,10).Velocity.Z,"jet");
            if(reach==6) Match(s);
        }
        cases.Add(Inspect(WindScene.Wall(7,wall:7),"large",new(Audit:true)));
        var shifted=WindScene.Wall(gap:1);
        shifted.Bind(new());
        Require(shifted.At(1,0,7).Velocity.Z>1 && shifted.At(0,0,7).Velocity.Z==0,"shift");
        foreach (var (axis,mirror) in new[]{(3,true),(-3,false),(1,false),(-1,false)})
        {
            var other=WindScene.Wall(gap:mirror?-1:1,axis:axis);
            cases.Add(Inspect(other,$"transform-{axis}",new()));
            for(int k=0;k<17;k++)
            for(int y=-5;y<=5;y++)
            for(int x=-5;x<=5;x++)
            {
                var a=shifted.At(x,y,k);
                var b=other.At(mirror?-x:x,y,k);
                Require(a.State==b.State && a.Velocity*(mirror?new Vector3(-1,1,1):Vector3.One)==b.Velocity,"symmetry");
            }
        }
        var twin=WindScene.Wall(gap:1,twin:true);
        cases.Add(Inspect(twin,"twin",new(Audit:true)));
        Near(twin.At(-1,0,7).Velocity.Z,twin.At(1,0,7).Velocity.Z,"twin");
        Require(twin.At(1,0,7).Velocity.Z>1,"twin gain");
        foreach(float speed in new[]{0,.5f,2})
        {
            var s=WindScene.Wall(speed:speed);
            cases.Add(Inspect(s,"speed"+speed,new()));
            Near(s.At(0,0,7).Velocity.Z,4*speed,"scale");
        }
        var shell=WindScene.Wall(wall:-1);
        for(int z=7;z<=9;z++) for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
            if(z!=8 || x!=0 || y!=0) shell.Put(x,y,z,true);
        shell.Publish();
        cases.Add(Inspect(shell,"shell",new()));
        Require(shell.At(0,0,8).State==AirState.Still,"enclosure");
        var corner=new WindScene(new(0,0,2,2,17));
        corner.Put(1,0,7,true); corner.Put(0,1,7,true);
        corner.Put(0,0,8,true); corner.Put(0,1,8,true); corner.Put(1,0,8,true);
        corner.Publish();
        cases.Add(Inspect(corner,"corner",new()));
        Require(corner.At(0,0,7).State==AirState.Still &&
            WindTracks.Sweep(corner.View,new(.5f,.5f,7.5f),new(1.5f,1.5f,7.5f))==AirState.Solid,"corner");
        var hold=WindScene.Wall();
        var first=hold.Bind(new());
        Require(first==hold.Bind(new()),"bind");
        hold.Toggle();
        var second=hold.Bind(new());
        Vector3[] probes=[new(.5f,.5f,7.5f),new(.5f,.5f,10.5f)];
        var answers=new AirSample[2];
        first.SamplePositions(probes,answers);
        Require(answers.All(a=>a.Velocity.Z==4) && second.Sample(probes[0]).Velocity.Z==0,"held");
        Require(!hold.Bind(new(ProofBudget:0)).Resolved,"budget");
        var otherWorld=new OccupancyWorld(hold.World.Lattice);
        otherWorld.StageRegion(hold.World.Lattice.ResolveFinest(new(0,0,4),4),OccupancyAuthority.Unavailable);
        var missing=otherWorld.Publish();
        var renewed=hold.Wind.Bind(first.Geometry,hold.Flow,hold.Box,new(),out _);
        Require(missing.Revision==first.Geometry.Revision &&
            hold.Wind.Bind(missing,hold.Flow,hold.Box,new(),out var unavailable).Sample(probes[0]).State==AirState.Unresolved &&
            unavailable!.Unresolved==121 && renewed.Sample(probes[0]).Velocity.Z==4,"identity and missing");
        for(int a=0;a<3;a++)
        {
            cases.Add(Inspect(WindScene.Sparse(depth:6+a*3),"extent"+a,new()));
            cases.Add(Inspect(WindScene.Sparse(a+1),"surfaces"+a,new()));
            var s=WindScene.Sparse();
            var old=s.Bind(new());
            s.Toggle(a);
            var edited=Inspect(s,"edit"+a,new());
            int changed=0, furthest=0;
            for(int k=0;k<64;k++) for(int y=0;y<32;y++) for(int x=0;x<64;x++)
            {
                Vector3 p=new(x+.5f,y+.5f,k+.5f);
                if(old.Sample(p)!=s.View.Sample(p))
                { changed++; furthest=Math.Max(furthest,Math.Abs(k-WindScene.Holes[a].Z)); }
            }
            cases.Add(new {edited,changed,furthest});
            Match(s);
        }
        var site=WindScene.Wall();
        var original=site.Bind(new(BeamLayout.Fine,Audit:true));
        var routes=site.Last!.Routes.Where(r=>r.Z==7).ToDictionary(r=>(r.X,r.Y));
        // Replay the recorded sends with one inlet label at a time, independent of tracers.
        var shares=new List<object>();
        for(int y=-3;y<=3;y++) for(int x=-3;x<=3;x++)
        {
            double center=0,bypass=0,rejected=0;
            void Trace(int i,int j,double q)
            {
                if(q==0) return;
                var r=routes[(i,j)];
                double unit=q/r.Offer;
                if(r.Distance==0)
                {
                    if(i==0 && j==0) center+=unit*r.Passed; else bypass+=unit*r.Passed;
                    rejected+=unit*(r.Offer-r.Passed);
                    return;
                }
                Trace(i-1,j,unit*r.Left); Trace(i+1,j,unit*r.Right);
                Trace(i,j-1,unit*r.Down); Trace(i,j+1,unit*r.Up);
            }
            Trace(x,y,1);
            Near(center+bypass+rejected,1,"origin ledger");
            if(Math.Abs(x)+Math.Abs(y)==1) Require(center>=1d/3 && center>bypass,"inner weight");
            if(Math.Max(Math.Abs(x),Math.Abs(y))==3) Require(bypass>=.9 && bypass>center,"outer weight");
            shares.Add(new{x,y,center,bypass,rejected});
        }
        Save("shares",shares);
        foreach(int d in new[]{0,1,2,3,4,-2})
        {
            var view=site.Bind(new(BeamLayout.Fine,Upstream:Math.Abs(d),BlendOnly:d<0));
            var work=site.Last!;
            Near(work.Outlet+work.Inaccessible+work.Capacity+work.EarlyRejected,121,"early transfer");
            if(d<0) Near(work.Outlet,114,"blend ledger");
            for(int k=0;k<17;k++) for(int y=-5;y<=5;y++) for(int x=-5;x<=5;x++)
            {
                var p=new Vector3(x+.5f,y+.5f,k+.5f);
                var current=view.Sample(p);
                Require(current.State!=AirState.Unresolved && current.Velocity.Length()<=4,"upstream bounded");
                if(d==0) Require(current==original.Sample(p),"zero distance");
            }
        }
        Save("proofs",cases);
        CompareEpisode();
    }

    static void CompareEpisode(bool recovery=false)
    {
        foreach(bool edit in new[]{false,true})
        {
            WindScene[] scenes=[WindScene.Sparse(),WindScene.Sparse(),WindScene.Sparse()];
            WindTracks[] runs=[new(),new(),new()];
            foreach(var p in runs) p.SheetB();
            for(int tick=0;tick<100;tick++)
            {
                for(int a=0;a<3;a++)
                {
                    if(edit && tick%10==5) scenes[a].Toggle();
                    scenes[a].Bind(recovery ? Model((BeamLayout)a) : new((BeamLayout)a));
                    for(int j=0;j<12;j++) runs[a].Advance(scenes[a]);
                }
                for(int i=0;i<512;i++)
                for(int a=1;a<3;a++)
                {
                    var u=runs[0].Points[i]; var v=runs[a].Points[i];
                    Require(u.Position==v.Position && u.Active==v.Active && u.Attempted==v.Attempted,"B trajectory");
                }
            }
        }
    }
    static object Stats(IEnumerable<double> values)
    {
        var a=values.Order().ToArray();
        double P(double f)=>a.Length==0 ? 0 : a[(int)Math.Ceiling(a.Length*f)-1];
        return new {n=a.Length,p50=P(.5),p95=P(.95),max=P(1),sharp=a.Count(x=>x>60)};
    }
    static object Summary(WindTracks run)
    {
        var sites=run.Points.Take(run.Count).GroupBy(p=>p.Cohort).Select(g=>new {
            cohort=g.Key, launched=g.Count(), passage=g.Count(p=>p.Passage>0), bypass=g.Count(p=>p.Exterior),
            status=g.GroupBy(p=>p.Status).ToDictionary(x=>x.Key,x=>x.Count()),
            transit=Stats(g.Where(p=>p.Passage>0).Select(p=>(p.Passage-p.Born)/120d)),
            residence=Stats(g.Select(p=>((p.Active?run.Step:p.End)-p.Born)/120d))
        }).ToArray();
        return new {sites,run.Samples,run.Fallbacks,run.Unavailable,run.Attempts,run.AcceptedInvalid,run.AcceptedClosed,
            run.FirstNewProbe,angles=Stats(run.Angles.Select(x=>(double)x)),
            wall=Stats(run.WallTurns.Select(x=>(double)x)),gap=Stats(run.GapTurns.Select(x=>(double)x))};
    }

    static object Profile(WindScene s,bool smooth)
    {
        double onset=0;
        List<double> angles=[];
        for(int x=-3;x<=3;x++) for(int y=-3;y<=3;y++)
        {
            Vector3 prev=default;
            for(int r=0;r<72;r++)
            {
                Vector3 p=new(x+.5f,y+.5f,r*.125f);
                var v=s.View.Sample(p).Velocity;
                if(smooth) v=WindTracks.Smooth(s.View,p,v,out _);
                if(Math.Abs(v.X)>=.05 || Math.Abs(v.Y)>=.05) onset=Math.Max(onset,8-p.Z);
                if(prev.Length()>=.05 && v.Length()>=.05) angles.Add(WindTracks.Angle(prev,v));
                prev=v;
            }
        }
        return new {onset,angles=Stats(angles)};
    }
    static object Cloud(WindTracks run)
    {
        var active=run.Points.Take(run.Count).Where(p=>p.Active).ToArray();
        object Shape(WindPoint[] points)
        {
            Vector3 c=default;
            foreach(var p in points) c+=p.Position;
            c/=Math.Max(points.Length,1);
            double sq=0;
            foreach(var p in points) {var d=p.Position-c; sq+=d.X*d.X+d.Y*d.Y;}
            return new {count=points.Length,c,rms=Math.Sqrt(sq/Math.Max(1,points.Length))};
        }
        return new {run.Step,all=Shape(active),downstream=Shape(active.Where(p=>p.Position.Z>=10).ToArray())};
    }
    static void Traces()
    {
        List<object> reports=[];
        foreach(int rad in new[]{3,5})
        foreach(int reach in new[]{-1,0,1,6})
        foreach(bool smooth in reach==6 ? new[]{false,true} : [false])
        foreach(bool toggle in reach==6 ? new[]{false,true} : [false])
        {
            var s=WindScene.Wall(rad);
            var options=new SweepOptions(Reach:Math.Max(0,reach));
            s.Bind(options);
            WindTracks run=new(){Record=true,Direct=reach==-1,Interpolate=smooth};
            List<object> timeline=[];
            var profile=reach==-1?null:Profile(s,smooth);
            for(int a=0;a<3840;a++)
            {
                if(toggle && (a==960 || a==1440)) { s.Toggle(); s.Bind(options); }
                run.Release(rad==3);
                run.Advance(s);
                if(a%12==11) timeline.Add(Cloud(run));
            }
            Require(run.Count==512 && run.AcceptedInvalid==0 && run.AcceptedClosed==0,"tracer seals");
            string name=$"wall-{rad}-{reach}-{smooth}-{toggle}";
            int[] Windows(int end) => Enumerable.Range(0,3).Select(i=>run.Points.Count(p=>
                p.Cohort=="stream" && p.Probe>end-180+60*i && p.Probe<=end-120+60*i &&
                (end<=960 || p.Born>=1440))).ToArray();
            int established=Enumerable.Range(1620,781).FirstOrDefault(t=>Windows(t).All(v=>v>0));
            int[][] windows=[Windows(960),Windows(established)];
            if(reach==6 && !smooth)
            {
                if(toggle) Require(windows.All(row=>row.All(x=>x>0)),"plume "+name);
                else if(rad==5)
                {
                    foreach(string cohort in new[]{"inner","outer"})
                    {
                        var group=run.Points.Where(p=>p.Cohort==cohort).ToArray();
                        int complete=group.Count(p=>p.Passage>0);
                        Require(complete>=group.Length*.9 && group.Count(p=>p.Passage>0 && p.Exterior==(cohort=="outer"))>complete*.5,"majority");
                    }
                }
            }
            reports.Add(new {name,profile,windows,established,summary=Summary(run)});
            Save(name,new {run.Points,run.Incidents,timeline});
        }
        Save("traces",reports);
    }
}
