using SpatialLab;
using SpatialLab.Downstream;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using System.Numerics;
internal static partial class Program
{
    static WebCase AuthorityScene(string name)
    {
        if(name=="door") return WebCase.Original(1,true);
        if(name=="covered") return Eligibility.Pair(16,roof:true);
        if(name=="exposed") return Eligibility.Pair(16);
        if(name=="reverse") return WebCase.Original(-1);
        if(name=="north") return WebCase.Original(3);
        if(name=="south") return WebCase.Original(-3);
        if(name is not ("flat" or "room")) return WebFixtures.Make(name);
        WindScene s=new(new(-8,0,16,16,32));
        for(int x=-8;x<8;x++) for(int k=0;k<32;k++)
        {
            s.Put(x,0,k,true);
            if(name=="room" && Math.Abs(x)<=4 && k>=6 && k<=14)
                for(int y=1;y<=8;y++)
                    if(Math.Abs(x)==4 || k==6 || k==14 || y==8) s.Put(x,y,k,true);
        }
        s.Publish();
        return WebCase.Scene(name,s);
    }
    static WebCase Transform(WebCase s,int angle,out bool flip)
    {
        // Reflect in a plane normal to travel, or rotate clockwise about world up.
        int[] axes=[3,1,-3,-1];
        var b=s.Box;
        int target=angle<0?-b.Axis:axes[(Array.IndexOf(axes,b.Axis)+angle/90)%4];
        // Only the -Z travel basis has a negative determinant.
        flip=(b.Axis==-3)^(target==-3)^(angle<0);
        var box=b with{Axis=target,X=flip?-b.X-b.Width:b.X};
        WindScene rotated=new(box,1,4);
        for(int k=0;k<b.Length;k++) for(int y=b.Y;y<b.Y+b.Height;y++)
        for(int x=b.X;x<b.X+b.Width;x++)
        {
            var state=s.Geometry.GetCell(b.Cell(x,y,k));
            if(state==PointOccupancy.Occupied) rotated.Put(flip?-x-1:x,y,k,true);
            else Check(state==PointOccupancy.Empty,"known for transform");
        }
        rotated.Publish();
        return WebCase.Scene(s.Name,rotated,s.Restricted);
    }

    static void SymmetryCases(string name,WebCase s,int d,List<object> symmetry)
    {
        var b=s.Box;
        var baseline=new[]{new InfluenceRun(s,d,false,5),new InfluenceRun(s,d,false),new InfluenceRun(s,d,true)};
        foreach(int angle in new[]{-1,90,180,270})
        {
            var other=Transform(s,angle,out bool flip);
            for(int m=0;m<3;m++)
            {
                var a=baseline[m];
                var t=new InfluenceRun(other,d,m==2,m==0?5:1);
                AuditBalance(t);
                var first=Decisions(a,true);
                first.SymmetricExceptWith(Decisions(t,true,flip));
                var links=Decisions(a);
                links.SymmetricExceptWith(Decisions(t,false,flip));
                double peak=0,ss=0;
                int state=0,expiry=0,restore=0,still=0,diff=0,participation=0;
                for(int i=0;i<a.Data.Length;i++)
                {
                    int j=flip?i+b.Width-1-2*(i%b.Width):i;
                    var u=a.Normal(i);var v=t.Normal(j);
                    if(flip) v.X=-v.X;
                    if(m!=0)
                    {
                        // Mirror and scale the published vectors with the same bound rule.
                        u=ScaleForCheck(u,5);v=ScaleForCheck(v,5);
                    }
                    if(u!=v) diff++;
                    if(a.Data[i].State!=t.Data[j].State) state++;
                    Check((a.Data[i].State==AirState.Solid)==(t.Data[j].State==AirState.Solid),"geometry mapping");
                    if((u==default)!=(v==default)) still++;
                    if((u.Z>0)!=(v.Z>0)) participation++;
                    if(a.Audit.Points[i].Until!=t.Audit.Points[j].Until) expiry++;
                    if(a.Audit.Points[i].Restore!=t.Audit.Points[j].Restore) restore++;
                    double e=Vector3.Distance(u,v)/5;
                    peak=Math.Max(peak,e);ss+=e*e;
                }
                symmetry.Add(new{name,d,angle,m,flip,axis=other.Box.Axis,peak,rms=Math.Sqrt(ss/a.Data.Length),
                    diff,still,state,expiry,restore,participation,major=first.Count,decisions=links.Count,
                    merges=links.Count(e=>e.Role==Mark.Merge),splits=links.Count(e=>e.Role==Mark.Split),
                    supply=(t.Work.Supplied-a.Work.Supplied)/(m==0?5:1),outlet=(t.Work.Outlet-a.Work.Outlet)/(m==0?5:1)});
            }
        }
    }

    static Vector3 ScaleForCheck(Vector3 u,float strength)
    {
        var v=u*strength;
        while((double)v.X*v.X+(double)v.Y*v.Y+(double)v.Z*v.Z>16d*strength*strength)
        {
            int i=Math.Abs(v.X)>=Math.Abs(v.Y)?0:1;
            if(Math.Abs(v.Z)>Math.Abs(v[i])) i=2;
            v[i]=MathF.CopySign(MathF.BitDecrement(Math.Abs(v[i])),v[i]);
        }
        return v;
    }
    static void AuthorityFields()
    {
        List<object> symmetry=[],behavior=[],directions=[];
        foreach(string name in new[]{"wall","closed","offset","twin","duct","sealed","posts","narrow","channel","repeat",
            "checker","flat","room","covered","exposed","door","ordinary","reverse","north","south","sparse","dense","tall"})
        foreach(int d in new[]{16,3})
        {
            var s=AuthorityScene(name);
            var b=s.Box;
            var unit=new WeatherResponse(s,d,0,1,out var w0,out _,out _);
            foreach(int m in new[]{1,2})
            {
                var direct=new WeatherResponse(s,d,Eligibility.Reader(m),1,out var w,out long temp,out _);
                var dense=new WeatherResponse(s,d,m==1?1:6,1,out _,out _,out _);
                var view=direct.Acquire(1);
                var original=unit.Acquire(1);
                double peak=0,ss=0,lateral=0,central=0;
                int status=0,stopped=0,newFlow=0,lost=0,solid=0,air=0,leak=0;
                int[] deficit=new int[b.Length];
                double[] intensity=new double[b.Length];
                int[] opening=new int[b.Length];
                for(int i=0;i<b.Area*b.Length;i++)
                {
                    var p=CenterOf(b,i);var local=b.Local(p);
                    var a=original.Sample(p);var v=view.Sample(p);
                    Check(WebField.Equal(v,dense.Acquire(1).Sample(p)) && (m!=1 || WebField.Equal(a,v)),"exact publication");
                    var calm=direct.Acquire(0).Sample(p);
                    Check(calm.Velocity==default && calm.State==(a.State<=AirState.Solid?a.State:AirState.Still),"calm");
                    if(i%47==0)
                    {
                        var q=p+new Vector3(.28f,-.17f,.12f);
                        var dv=dense.Acquire(3.7f);
                        var cv=direct.Acquire(3.7f);
                        var x=dv.Smooth(q,dv.Sample(q).Velocity,out bool fa);
                        var y=cv.Smooth(q,cv.Sample(q).Velocity,out bool fb);
                        Check(fa==fb && WebField.Equal(new(x,v.State),new(y,v.State)),"smooth parity");
                    }
                    Check(a.State!=AirState.Unresolved && (a.State==AirState.Solid)==(v.State==AirState.Solid),"authority coverage");
                    if(a.State==AirState.Solid){solid++;continue;}
                    int k=i/b.Area;
                    air++;
                    if(name=="sealed" && k>8 || name=="room" && Math.Abs(local.X-.5)<4 && k>6 && k<14 && local.Y<8)
                        if(v.Velocity!=default) leak++;
                    if(a.State!=v.State) status++;
                    if(v.Velocity==default) stopped++;
                    if(a.Velocity==default && v.Velocity!=default) newFlow++;
                    if(a.Velocity!=default && v.Velocity==default) lost++;
                    var vel=b.Local(v.Velocity);
                    Check((double)vel.X*vel.X+(double)vel.Y*vel.Y+(double)vel.Z*vel.Z<=16,"speed");
                    if(vel.Z>0) opening[k]++;
                    if(k==8 && i%b.Area==b.Area/2) central=vel.Z;
                    if(vel.Z<.9f) deficit[k]++;
                    intensity[k]+=Math.Max(0,1-vel.Z);
                    lateral+=Math.Sqrt(vel.X*vel.X+vel.Y*vel.Y);
                    double e=Vector3.Distance(a.Velocity,v.Velocity);
                    peak=Math.Max(peak,e);ss+=e*e;
                }
                double residual=w.Prescribed+w.Supplied-w.Damped-w.Capacity-w.Inaccessible-w.Outlet;
                Check(w.AreaError==0 && Math.Abs(residual)<1e-8*w.Prescribed && leak==0,"authority ledger or seal "+name);
                behavior.Add(new{name,d,m,peak,rms=Math.Sqrt(ss/(b.Length*b.Area)),leak,solid,air,stopped,status,newFlow,lost,central,lateral,
                    deficit,intensity,opening,residual,w.Outlet,w.Recovery,w.Expired,w.Starts,w.Adjusted,w.Exchanges,w.Splits,w.Merges,w.Transferred,
                    w.Supplied,w.Damped,w.Capacity,w.Inaccessible,temp,direct.Payload});
                if(name is "ordinary" or "reverse" or "north" or "south")
                {
                    var cache=new WeatherCache(Eligibility.Reader(m));
                    var old=cache.Bind(s,d,1,out _);
                    foreach(float speed in new[]{0,.0001f,.1f,.25f,.5f,.75f,1,1.3f,2,3.7f,5,7.3f,10,17.9f,20,40})
                    {
                        var scaled=cache.Bind(s,d,speed,out var build);
                        Check(build==null && scaled.Response==old.Response && old.Strength==1,"strength-only");
                        var full=new WeatherResponse(s,d,0,speed,out var actual,out _,out _).Acquire(speed);
                        double maximum=0,squared=0;
                        int states=0;
                        for(int i=0;i<b.Area*b.Length;i++)
                        {
                            var p=CenterOf(b,i);
                            var a=full.Sample(p);var u=scaled.Sample(p);
                            var v=u.Velocity;
                            Check((double)v.X*v.X+(double)v.Y*v.Y+(double)v.Z*v.Z<=16d*speed*speed,"speed limit");
                            if(u.State!=a.State) states++;
                            double e=Vector3.Distance(a.Velocity,v);
                            maximum=Math.Max(maximum,e);squared+=e*e;
                        }
                        directions.Add(new{name,d,m,speed,states,maximum,local=speed>0?maximum/speed:0,
                            rms=speed>0?Math.Sqrt(squared/(b.Area*b.Length))/speed:0,actual.Recovery,actual.Expired,actual.Merges});
                    }
                }
            }
            if(name is "ordinary" or "door" or "wall" or "offset" or "twin" or "posts" or "repeat" or "sparse" or "dense" or "room" or "sealed")
                SymmetryCases(name,s,d,symmetry);
            Save("symmetry",symmetry);Save("behavior",behavior);Save("directionA",directions);
            Console.WriteLine($"PASS {name} E{d} {checks}");
        }
        foreach(int mode in new[]{4,5})
        {
            var s=WindScene.Wall(length:48);
            var c=new WeatherCache(mode);
            WeatherView Bind(int d)=>c.Bind(WebCase.Scene("wall",s),d,1,out _);
            var old=Bind(16);
            Vector3 pos=new(.5f,.5f,8.5f);
            var saved=old.Sample(pos);
            s.Toggle();
            var shut=Bind(16);
            var other=Bind(3);
            var cell=s.World.Lattice.ResolveFinest(new(0,0,4),4);
            s.World.StageRegion(cell,OccupancyAuthority.Unavailable);
            s.Publish();
            var unknown=Bind(3);
            s.World.StageRegion(cell,OccupancyAuthority.Empty);
            s.Publish();
            var current=Bind(3);
            Check(current.Response.Resolved && !unknown.Response.Resolved && unknown.Sample(pos).State==AirState.Unresolved &&
                unknown.Response.Acquire(0).Sample(pos).State==AirState.Unresolved && WebField.Equal(old.Sample(pos),saved) &&
                shut.Sample(pos).State==AirState.Solid && other.Response!=shut.Response && saved.State>AirState.Solid,"retained");
        }
        Console.WriteLine($"PASS fields and history {checks}");
    }
}
