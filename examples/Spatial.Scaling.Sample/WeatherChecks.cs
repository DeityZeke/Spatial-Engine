using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;

internal static partial class Program
{
    static Vector3 CenterOf(WindBox b,int i)=>b.World(new(b.X+i%b.Width+.5f,b.Y+i%b.Area/b.Width+.5f,b.Inlet+i/b.Area+.5f));

    static void WeatherTests()
    {
        List<object> rows=[];
        float[] strengths=[0,.0001f,.001f,.01f,.1f,.25f,.5f,.75f,1,1.3f,2,3.7f,5,7.3f,10,17.9f,20,40];
        float[] boundaries=new[]{5e-10f,1e-9f,2e-9f,8e-9f,.25f}.SelectMany(x=>new[]{MathF.BitDecrement(x),x,MathF.BitIncrement(x)}).ToArray();
        Save("threshold",new[]{Math.BitDecrement(1e-9),1e-9,Math.BitIncrement(1e-9)}.Select(x=>new{x,passes=Math.Abs(x)>1e-9,split=x/8}));
        foreach(string name in new[]{"pair","empty16","wall","closed","offset","twin","duct","sealed","posts","narrow","channel",
            "checker","partial","room","door","ordinary","reverse","north","south","sparse","dense","tall"})
        {
            WebCase scene;
            if(name is "pair" or "partial" or "room")
            {
                var s=new WindScene(name switch{"pair"=>new(0,0,2,1,16),"room"=>new(-8,-8,16,16,24),_=>new(-5,-2,9,7,19)});
                if(name=="room")
                {
                    for(int k=6;k<=14;k++) for(int y=-4;y<=4;y++) for(int x=-4;x<=4;x++)
                        if(Math.Abs(x)==4 || Math.Abs(y)==4 || k==6 || k==14) s.Put(x,y,k,true);
                }
                else s.Put(0,0,4,true);
                s.Publish();
                scene=WebCase.Scene(name,s,name=="pair");
            }
            else scene=name switch{"door"=>WebCase.Original(1,true),"reverse"=>WebCase.Original(-1),
                "north"=>WebCase.Original(3),"south"=>WebCase.Original(-3),_=>WebFixtures.Make(name)};
            var b=scene.Box;
            float[] speeds=name is "reverse" or "north" or "south" or "door" or "sparse" or "dense" or "tall"?
                [.0001f,.25f,1,3.7f,20]:strengths.Concat(boundaries).Distinct().ToArray();
            foreach(int d in new[]{16,3})
            {
                var unit=new WeatherResponse(scene,d,1,1,out _,out _,out var reference,true);
                var blocks=new WeatherResponse(scene,d,2,1,out _,out _,out _);
                var graph=new WeatherResponse(scene,d,3,1,out _,out _,out _);
                var direct=new WeatherResponse(scene,d,4,1,out _,out _,out _);
                var baseline=reference!.Log!.Records;
                foreach(float speed in speeds)
                {
                    var actual=new WeatherResponse(scene,d,0,speed,out var w,out _,out var full,true);
                    var scaled=unit.Acquire(speed);
                    var probe=actual.Input;
                    var db=new DirectBlocks(b);
                    var p=new ScalingProbe(4,true,false,false,System.Diagnostics.Stopwatch.GetTimestamp()){FinalPlane=db.Plane};
                    var second=new SweepWork{Prescribed=speed*b.Area};
                    new WindSweep(b,scene.Geometry,speed,scene.Options(d),second,p).Build();
                    var condensed=db.Finish(probe,second.Failure==null);
                    var post=new BlockField(full!);
                    Check(condensed.Payload==post.Payload && condensed.Mixed==post.Mixed && w.AreaError==0,"direct descriptors");
                    var a=full!.Data;
                    int diff=0,sign=0,state=0,still=0,reverse=0,peak=0,near=0,angles=0;
                    double sum=0,max=0,mag=0,component=0,angle=0,relative=0,nearMax=0,wakeMax=0,openingMax=0;
                    var plane=new double[b.Length];
                    int handle=-1;
                    for(int i=0;i<a.Length;i++)
                    {
                        int x=i%b.Width,y=i%b.Area/b.Width,k=i/b.Area;
                        var pos=CenterOf(b,i);
                        var u=a[i];
                        var v=scaled.Sample(pos);
                        Check(WebField.Equal(u,condensed.At(x,y,k)) && WebField.Equal(u,post.At(x,y,k)),"direct bits");
                        if(speed==1 || i%97==0)
                        {
                            Check(WebField.Equal(v,blocks.Acquire(speed).Sample(pos)) && WebField.Equal(v,direct.Acquire(speed).Sample(pos))
                                && WebField.Equal(v,graph.Acquire(speed).Scale(((WindWeb)graph.Field!).Coherent(pos,ref handle))),"reader bits");
                            if(i%97==0)
                            {
                                var q=pos+new Vector3(.21f,-.18f,.06f);
                                var m=scaled.Smooth(q,v.Velocity,out var fallback);
                                foreach(var r in new[]{blocks,direct,graph})
                                {
                                    var t=r.Acquire(speed).Smooth(q,v.Velocity,out var f);
                                    Check(f==fallback && WebField.Equal(new(m,v.State),new(t,v.State)),"smooth");
                                }
                                if(speed==1)
                                {
                                    var original=WindTracks.Smooth(full.Dense,q,u.Velocity,out var f);
                                    Check(f==fallback && WebField.Equal(new(m,v.State),new(original,u.State)),"reference smooth");
                                }
                            }
                        }
                        var l=u.Velocity;var r0=v.Velocity;
                        static double Len(Vector3 z)=>Math.Sqrt((double)z.X*z.X+(double)z.Y*z.Y+(double)z.Z*z.Z);
                        Check(Len(r0)<=4d*speed && Len(l)<=4d*speed && (u.State<=AirState.Solid)==(v.State<=AirState.Solid),"speed/geometry");
                        if(name=="sealed" && k>8 || name=="room" && k>6 && k<14 && Math.Abs(x-8)<4 && Math.Abs(y-8)<4)
                            Check(l==default && r0==default,"sealed air");
                        if(!WebField.Equal(u,v))
                        {
                            diff++;
                            for(int j=0;j<3;j++) if(l[j]==0 && r0[j]==0 && float.IsNegative(l[j])!=float.IsNegative(r0[j])) sign++;
                        }
                        if(u.State!=v.State) state++;
                        if((l==default)!=(r0==default)) still++;
                        if(Vector3.Dot(l,r0)<0) reverse++;
                        var delta=l-r0;
                        double e=Len(delta);
                        if(e>max){max=e;peak=i;}
                        plane[k]=Math.Max(plane[k],e);
                        for(int j=0;j<3;j++) component=Math.Max(component,Math.Abs(delta[j]));
                        mag=Math.Max(mag,Math.Abs(Len(l)-Len(r0)));
                        sum+=e*e;
                        if(speed>0 && Math.Min(Len(l),Len(r0))>=1e-4*speed)
                        {
                            angles++;
                            angle=Math.Max(angle,WindTracks.Angle(l,r0));
                            relative=Math.Max(relative,e/Len(l));
                        }
                        if(k>0 && a[i-b.Area].State==AirState.Solid) wakeMax=Math.Max(wakeMax,e);
                        if(k==8 && u.State>AirState.Solid) openingMax=Math.Max(openingMax,e);
                        if(e>0 && (k>0 && a[i-b.Area].State==AirState.Solid || k+1<b.Length && a[i+b.Area].State==AirState.Solid ||
                           x>0 && a[i-1].State==AirState.Solid || x+1<b.Width && a[i+1].State==AirState.Solid ||
                           y>0 && a[i-b.Width].State==AirState.Solid || y+1<b.Height && a[i+b.Width].State==AirState.Solid))
                        {near++;nearMax=Math.Max(nearMax,e);}
                    }
                    Check(speed!=1 || diff==0,"unit identity");
                    var log=full.Log!.Records;
                    static ulong Hash(List<WindMark> list,int kind,float s)
                    {
                        ulong h=1;
                        foreach(var e in list)
                        {
                            if(kind==1 && e.Role is not (Mark.Send or Mark.Exchange) ||
                               kind==2 && (e.Role is not (Mark.Send or Mark.Exchange) || e.After<.01*s) ||
                               kind==3 && (e.Role!=Mark.Lane || e.After<=0)) continue;
                            h=unchecked((((h*31+(uint)e.Role)*257+(uint)e.I)*257+(uint)e.K)*257+(uint)e.Side);
                            h=unchecked(h*257+(uint)(e.Other+1));
                        }
                        return h;
                    }
                    double rms=Math.Sqrt(sum/a.Length);
                    rows.Add(new{name,d,speed,cells=a.Length,diff,identical=a.Length-diff,fraction=(double)diff/a.Length,sign,state,still,reverse,
                        max,mag,rms,normalized=speed>0?rms/speed:0,local=speed>0?max/speed:0,component,angle,angles,relative,peak,near,nearMax,
                        wakeMax,openingMax,plane,topology=Hash(log,0,speed)!=Hash(baseline,0,1),
                        routes=Hash(log,1,speed)!=Hash(baseline,1,1),major=Hash(log,2,speed)!=Hash(baseline,2,1),
                        participation=Hash(log,3,speed)!=Hash(baseline,3,1),w.Splits,w.Merges,w.Sends,w.Exchanges,w.Recovery,w.Expired,
                        w.Resets,w.Starts,w.Tiny,w.EligibleApproach,w.Supplied,w.Damped,w.Capacity,w.Inaccessible,w.AreaError,
                        policyMax=speed<.25f?0:max});
                }
            }
            Save("proportions",rows);
            Console.WriteLine($"PASS {name} {checks}");
        }
        WeatherHistory();
        WeatherTracks();
    }

    static void WeatherHistory()
    {
        List<object> changes=[];
        for(int mode=0;mode<=4;mode++)
        {
            var cache=new WeatherCache(mode);
            var s=WindScene.Wall(length:48);
            int builds=0;
            var old=cache.Bind(WebCase.Scene("wall",s),16,1,out _);
            var loc=new Vector3(.5f,.5f,8.5f);
            var initial=old.Sample(loc);
            var address=s.World.Lattice.ResolveFinest(new(0,0,4),4);
            foreach(string cause in new[]{"scalar","repeat","close","open","block","remove","roof","unroof","post","removePost","restorePost",
                "spread","direction","withdraw","restore"})
            {
                switch(cause)
                {
                    case "close" or "open": s.Toggle();break;
                    case "block" or "remove": s.Put(0,0,5,cause=="block");break;
                    case "roof" or "unroof": s.Put(1,4,9,cause=="roof");break;
                    case "post" or "removePost" or "restorePost":
                        for(int y=-5;y<5;y++) s.Put(2,y,15,cause!="removePost");
                        break;
                    case "withdraw" or "restore": s.World.StageRegion(address,cause=="withdraw"?OccupancyAuthority.Unavailable:OccupancyAuthority.Empty);break;
                }
                if(cause is not ("scalar" or "repeat" or "spread" or "direction" or "close" or "open")) s.Publish();
                var input=WebCase.Scene("wall",s);
                if(cause is "direction" or "withdraw" or "restore") input=input with{Box=s.Box with{Axis=1}};
                // Withdraw a cell inside both travel boxes.
                int d=cause is "spread" or "direction" or "withdraw" or "restore"?3:16;
                var v=cache.Bind(input,d,2,out var work);
                if(work!=null) builds++;
                Check((work!=null)==(cause!="repeat" && (cause!="scalar" || mode==0)),"invalidations "+cause);
                Check(v.Response.Resolved==(cause!="withdraw") && WebField.Equal(old.Sample(loc),initial),"history "+cause);
                var fresh=new WeatherResponse(input,d,0,2,out _,out _,out _).Acquire(2);
                for(int i=0;i<s.Box.Area*s.Box.Length;i++)
                {
                    var p=CenterOf(input.Box,i);
                    var a=v.Sample(p);var b=fresh.Sample(p);
                    Check((a.State<=AirState.Solid)==(b.State<=AirState.Solid) && Vector3.Distance(a.Velocity,b.Velocity)<=.02f,"fresh "+cause);
                }
                changes.Add(new{mode,cause,builds,queries=work?.Queries??0,resolved=v.Response.Resolved});
            }
        }
        Save("invalidations",changes);
    }
}
