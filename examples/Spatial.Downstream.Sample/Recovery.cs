using System.Numerics;
using SpatialLab;
using SpatialLab.Downstream;
using SpatialLab.Flow;

static partial class Program
{
    static SweepOptions Model(BeamLayout layout=BeamLayout.Merge,int spread=16,bool exterior=true) =>
        new(layout,Upstream:2,BlendOnly:true,Spread:spread,Exterior:exterior);

    static object Turns(IEnumerable<float> data)
    {
        var turns=data.Where(a=>a>1).Select(a=>(double)a).ToArray();
        return new {turning=Stats(turns),over30=turns.Count(x=>x>30)};
    }

    static object Motion(WindTracks run)
    {
        Require(run.Attempts==run.Incidents.Count && run.AcceptedInvalid==0 && run.AcceptedClosed==0,"sweep");
        return new {summary=Summary(run),path=Turns(run.Angles),entry=Turns(run.GapTurns),
            exit=Turns(run.ExitTurns),edit=Turns(run.EditTurns),run.Metres,
            turnsPerMetre=run.Angles.Count(a=>a>1)/Math.Max(.001,run.Metres),
            run.Incidents,run.Points};
    }

    static object Stagnation(WindScene scene,bool smooth)
    {
        WindTracks run=new(740){Record=true,Interpolate=smooth};
        int cold=0, fallbackCount=0;
        Vector3[] axes=[Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY];
        foreach(var dir in axes)
        for(int a=-2;a<=2;a++)
        for(int b=-2;b<=2;b++)
        for(int c=-2;c<=2;c++)
        {
            var p=new Vector3(.5f,.5f,7.5f)+dir*2+new Vector3(a,b,c)*.2f;
            var sample=scene.View.Sample(p).Velocity;
            if(smooth)
            {
                sample=WindTracks.Smooth(scene.View,p,sample,out bool fallback);
                if(fallback) fallbackCount++;
            }
            if(sample.Length()<=.05f) cold++;
            run.Emit(p,"grid");
        }
        for(int step=0;step<3840;step++)
        {
            if(step%120==0 && step<1440)
                foreach(var dir in axes)
                for(int i=-2;i<=2;i++)
                    run.Emit(new Vector3(.5f,.5f,5.5f)+dir*(2+i*.2f),"lines");
            run.Advance(scene);
        }
        return new {cold,volume=.008*cold,fallbackCount,run=Motion(run)};
    }

    static object Replay(WindScene scene,SweepOptions opt,bool smooth,bool posts=false,bool edits=false)
    {
        WindTracks run=new(){Record=true,Interpolate=smooth,Horizon=posts?7680:3840};
        for(int a=0;a<run.Horizon;a++)
        {
            if(edits && a is 960 or 1440)
            {
                scene.Toggle();
                scene.Bind(opt);
                run.EditAt=a;
            }
            if(posts)
            {
                if(a is 0 or 480)
                    for(int y=0;y<8;y++) for(int x=0;x<32;x++)
                        run.Emit(new(x+.5f,y+.5f,5.5f),"posts");
            }
            else run.Release(scene.Box.Width==7);
            run.Advance(scene);
        }
        return Motion(run);
    }

    static object Planes(WindScene scene,string label,SweepOptions options)
    {
        var box=scene.Box;
        var view=scene.Bind(options with {Audit=true});
        var w=scene.Last!;
        Require(view.Resolved && w.AreaError==0 && w.Writes==w.Classified,"volume "+label);
        Near(w.Prescribed+w.Supplied-w.Damped,w.Inaccessible+w.Capacity+w.Outlet+w.EarlyRejected,"ledger "+label);
        Near(w.ExchangeResidual,0,"exchange residual");
        var rows=new List<object>();
        double leakage=0;
        int initial=0;
        for(int k=0;k<box.Length;k++)
        {
            var beam=w.Planes[k];
            if(k==0) initial=beam.Beams;
            Require(beam.Area==box.Area,"partition");
            double sum=0,square=0,dev=0,moment=0,peak=0;
            int active=0,still=0,air=0;
            var profile=new double[box.Width];
            for(int y=box.Y;y<box.Y+box.Height;y++)
            for(int x=box.X;x<box.X+box.Width;x++)
            {
                var a=scene.At(x,y,k);
                Require((a.State==AirState.Solid)==(scene.Geometry.GetCell(box.Cell(x,y,k))==PointOccupancy.Occupied),"authority");
                if(a.State==AirState.Solid) continue;
                var v=a.Velocity;
                Require(v.Length()<=4 && a.State!=AirState.Unresolved,"speed");
                for(int d=0;d<6;d++)
                {
                    int sign=d%2==0?-1:1;
                    var q=box.Cell(x+(d<2?sign:0),y+(d/2==1?sign:0),k+(d>=4?sign:0));
                    if(scene.Geometry.GetCell(q)==PointOccupancy.Occupied)
                        leakage+=Math.Max(0,v[d/2]*sign);
                }
                double z=v.Z;
                sum+=z;
                int i=x-box.X;
                profile[i]+=z/box.Height;
                moment+=z*(Math.Pow(i-(box.Width-1)*.5,2)+Math.Pow(y-box.Y-(box.Height-1)*.5,2));
                square+=z*z;
                peak=Math.Max(peak,z);
                dev+=Math.Abs(z-1);
                air++;
                if(z>.05) active++;
                if(v.Length()<=.05f) still++;
            }
            double expected=w.Prescribed+beam.Supply-beam.Damping-beam.Rejected;
            if(options.Upstream==0 || k>=8 && box.Length!=64 && !(options.Local && box.Length==40)) Near(sum,expected,"flux "+label+" "+k);
            rows.Add(new {k,sum,expected,peak,active,still,mad=dev/air,
                sigma=Math.Sqrt(Math.Max(0,square/air-Math.Pow(sum/air,2))),
                rms=sum==0?0:Math.Sqrt(moment/sum),profile,beam,meanArea=(double)beam.Area/beam.Beams,
                unitFraction=(double)beam.Units/beam.Beams,fragmentation=(double)beam.Beams/initial});
        }
        Near(leakage,0,"face leakage");
        var stats=new {label,rows,leakage,w.Supplied,w.Damped,w.Transferred,w.Expanded,w.ExchangeResidual,w.Prescribed,
            w.Outlet,w.Inaccessible,w.Capacity,w.Splits,w.Merges,w.Edges,w.Visits};
        foreach(var choice in new[]{options with{Layout=BeamLayout.Fine},options with{Layout=BeamLayout.Split,Schedule=291},
            options with{Schedule=-1}})
        {
            var current=scene.Bind(choice);
            for(int k=0;k<box.Length;k++) for(int y=box.Y;y<box.Y+box.Height;y++)
            for(int x=box.X;x<box.X+box.Width;x++)
            {
                var p=box.World(new(x+.5f,y+.5f,k+.5f));
                Require(current.Sample(p)==view.Sample(p),"field parity "+label+" "+p);
            }
        }
        return stats;
    }

    static object Structure(WindScene scene)
    {
        var b=scene.Box;
        int same=0,exposed=0,still=0,solid=0,adjacent=0,pairs=0,runs=0;
        for(int k=0;k<b.Length;k++) for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++)
        {
            var a=scene.At(x,y,k);
            if(a.State==AirState.Solid) solid++;
            if(a.State==AirState.Still) still++;
            if(a.State==AirState.Exposed) exposed++;
            if(a.Velocity==Vector3.UnitZ) same++;
            if(k==0 || a!=scene.At(x,y,k-1)) runs++;
            for(int d=0;d<3;d++)
            {
                if((d==0?x:d==1?y:k)==0) continue;
                pairs++;
                if(a==scene.At(x-(d==0?1:0),y-(d==1?1:0),k-(d==2?1:0))) adjacent++;
            }
        }
        object Blocks(int size)
        {
            int blocks=0,uniform=0,modified=0,mixedModified=0;
            for(int k=0;k<b.Length;k+=size) for(int y=0;y<b.Height;y+=size) for(int x=0;x<b.Width;x+=size)
            {
                var first=scene.At(x,y,k);
                bool equal=true,any=false;
                for(int z=0;z<size;z++) for(int j=0;j<size;j++) for(int i=0;i<size;i++)
                {
                    var a=scene.At(x+i,y+j,k+z);
                    equal&=first==a;
                    any|=a.State==AirState.Modified;
                }
                blocks++;
                if(equal) uniform++;
                if(any && equal) modified++;
                if(any && !equal) mixedModified++;
            }
            return new {size,blocks,uniform,modified,mixedModified};
        }
        return new {same,exposed,still,solid,adjacent,pairs,runs,four=Blocks(4),eight=Blocks(8)};
    }

    static object PostScreen(WindScene s,int gap,int shift,int height)
    {
        double left=0,right=0,over=0,bypass=0,lmax=0,rmax=0;
        for(int y=0;y<8;y++) for(int x=0;x<32;x++)
        {
            double q=s.At(x,y,8).Velocity.Z;
            if(y>=height && x>=13-gap && x<=18+gap) over+=q;
            else if(x>=15-gap && x<15+shift) {left+=q;lmax=Math.Max(lmax,q);}
            else if(x>16+shift && x<17+gap) {right+=q;rmax=Math.Max(rmax,q);}
            else bypass+=q;
        }
        if(shift==0) Near(left,right,"symmetry");
        return new {left,right,lmax,rmax,over,bypass};
    }

    static void RecoveryChecks()
    {
        foreach(string key in new[]{"A3","Early2","Blend2"})
        foreach(bool smooth in new[]{false,true})
        {
            var scene=WindScene.Wall();
            var opt=new SweepOptions(BeamLayout.Fine,Upstream:key=="A3"?0:2,BlendOnly:key=="Blend2",Audit:true);
            scene.Bind(opt);
            var opposing=scene.Last!.Routes.Where(r=>r.Z==7 && r.X*r.X+r.Y*r.Y==4).ToArray();
            Save($"{key}-{smooth}",new {opposing,profile=Profile(scene,smooth),sample=Replay(scene,opt,smooth),
                offsets=Offsets(scene,smooth),grid=Stagnation(scene,smooth)});
        }
        foreach(bool duct in new[]{false,true})
        foreach(int distance in new[]{0,-16,8,16})
        {
            string key=(duct?"duct":"free")+distance;
            var s=WindScene.Wall(duct?3:5,length:48);
            var opt=distance==0?new SweepOptions():Model(spread:Math.Abs(distance),exterior:distance>0&&!duct);
            Save(key,Planes(s,key,opt));
            if(distance==16)
            {
                if(duct)
                {
                    Near(s.At(0,0,9).Velocity.Z,2,"first exchange");
                    Near(s.At(0,0,10).Velocity.Z,1.25,"second exchange");
                }
                foreach(bool smooth in new[]{false,true})
                {
                    s.Bind(opt);
                    Save($"toggle-{key}-{smooth}",Replay(s,opt,smooth,edits:true));
                }
            }
        }
        foreach(var (label,gap,depth,offset,height) in new[]{("baseline",2,1,0,8),("narrow",1,1,0,8),
            ("wide",3,1,0,8),("channel",2,4,0,8),("shift",2,1,1,8),("short",2,1,0,4),("control",2,1,0,8)})
        {
            var scene=WindScene.Posts(gap,depth,offset,height);
            var opt=label=="control"?new SweepOptions():Model();
            var planes=Planes(scene,label,opt);
            scene.Bind(opt);
            Save("posts-"+label,new {planes,screen=PostScreen(scene,gap,offset,height),
                motion=Replay(scene,opt,false,posts:true)});
        }
        var sparse=WindScene.Sparse();
        var data=Planes(sparse,"D",Model());
        var open=Structure(sparse);
        sparse.Toggle();
        Save("sparse",new {data,open,closed=Planes(sparse,"edit",Model()),after=Structure(sparse)});
        CompareEpisode(true);

        var shell=WindScene.Wall(wall:-1);
        for(int z=7;z<=9;z++) for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
            if(z!=8 || x!=0 || y!=0) shell.Put(x,y,z,true);
        shell.Publish();
        var held=shell.Bind(Model());
        Require(held==shell.Bind(Model()) && shell.At(0,0,8).State==AirState.Still,"sealed and stable");
        shell.World.StageRegion(shell.World.Lattice.ResolveFinest(new(0,0,4),4),OccupancyAuthority.Unavailable);
        shell.Publish();
        Require(!shell.Bind(Model()).Resolved && held.Sample(new(.5f,.5f,8.5f)).State==AirState.Still,"withdraw");
        var baseScene=WindScene.Wall(gap:1,length:48);
        baseScene.Bind(Model());
        foreach(int axis in new[]{-1,1,-3,3})
        {
            bool flip=axis==3;
            var other=WindScene.Wall(gap:flip?-1:1,axis:axis,length:48);
            other.Bind(Model());
            for(int k=0;k<48;k++) for(int y=-5;y<=5;y++) for(int x=-5;x<=5;x++)
            {
                var a=baseScene.At(x,y,k); var b=other.At(flip?-x:x,y,k);
                Require(a.State==b.State && (a.Velocity*(flip?new Vector3(-1,1,1):Vector3.One)-b.Velocity).Length()<=1e-6,"transform");
            }
        }
        Console.WriteLine($"PASS 4B {assertions} assertions");
    }
}
