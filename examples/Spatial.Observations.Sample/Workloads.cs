using static Workshop;
using static Measures;

internal static partial class Measurements
{
    private static Point[] Points(int n, string kind)
    {
        var rng = new Random(kind=="heldout" ? 45107 : 872);
        Point[] points = new Point[n];
        for(int i=0;i<n;i++)
        {
            var near = new Point(-9000+rng.Next(1000),1100,-11000+rng.Next(1000));
            var far = new Point(-6000+rng.Next(1000),1100,-8000+rng.Next(1000));
            var any = new Point(-12000+rng.Next(8000),1100,-14000+rng.Next(8000));
            points[i] = kind switch
            {
                "fixed" => Probe,
                "near" => near,
                "two" => i%2==0 ? near : far,
                "move" => new(-12000+i*4%8000,1100,-9900),
                "teleport" => i/32%2==0 ? near : far,
                "mixed" => i%5==0 ? any : near,
                "heldout" => rng.Next(10) switch { < 2 => any, < 5 => far, _ => near },
                _ => any
            };
        }
        return points;
    }

    private static double Demand(Workshop w, Point[] points, string mode, TextWriter? log=null, string kind="")
    {
        var a=w.Air;
        if (a.Check(w.View,a,Wind,0,0)!=Status.Available) throw new InvalidOperationException();
        double sum=0;
        int builds=0, hits=0, direct=0, cells=16;
        if(mode=="direct")
        {
            foreach(var x in points) sum+=a.Read(x).Value.X;
            direct=points.Length;
        }
        else if(mode=="full")
        {
            var page=new Region<Vector3>(a,Slice,250,1024);
            foreach(var x in points) sum+=page.Read(x).Value.X;
            builds=1;
            cells=1024;
            hits=points.Length;
        }
        else
        {
            var tiles=new Tiles(a,mode=="lazy8" ? 8 : mode=="lazy2" ? 2 : 1,mode=="bypass");
            if(log==null)
                foreach(var x in points) sum+=tiles.Read(x).Value.X;
            else foreach(var x in points)
            {
                var value=tiles.Read(x,out int work).Value;
                Require(value==a.Read(x).Value);
                sum+=value.X;
                if(work==0) hits++;
                else if(work==1) direct++;
                else builds++;
            }
            tiles.Retire();
        }
        log?.WriteLine($"{kind},{mode},{points.Length},{builds*cells+direct},{builds},{hits},{direct},{builds*cells},0,0");
        return sum;
    }

    private static readonly Point[] requests=Points(4096,"uniform");

    // Includes initial world/source publication and release. Edits precede the next consumer batch.
    private static double Churn(string kind,string mode,TextWriter? log=null)
    {
        var w=new Workshop();
        Region<Vector3>? page=null;
        double sum=0;
        int builds=0, structure=1, sources=1;
        for(int frame=1;frame<=16;frame++)
        {
            bool edit=frame>1 && kind is "local" or "remote" or "batched";
            bool publish=frame>1 && kind is "local" or "numeric";
            if(edit)
            {
                if(kind=="local") w.Edit(frame);
                else
                {
                    w.Registry.SetGeometry(w.Island,[new(98,frame)]);
                    if(kind=="batched") w.Registry.SetGeometry(w.User,[new(88,frame)]);
                }
                w.Registry.Publish();
                structure++;
            }
            if(publish)
            {
                w.Air=w.PublishWind(new(frame+2),frame,frame);
                sources++;
            }
            var a=w.Air;
            int readers=kind=="shared" ? 4 : 1;
            for(int j=0;j<readers;j++)
            {
                if(mode=="direct")
                {
                    if(a.Check(w.View,a,Wind,frame,16)!=Status.Available) throw new InvalidOperationException();
                }
                else if(page==null || (mode=="rebuild" && (edit||publish) && j==0) ||
                        page.Source.Check(w.View,a,Wind,frame,16)!=Status.Available)
                {
                    if(a.Check(w.View,a,Wind,frame,16)!=Status.Available) throw new InvalidOperationException();
                    page=new(a,Slice,250,1024);
                    builds++;
                }
                int offset=kind=="observer" ? frame*97 : j*1024;
                var batch=requests.AsSpan(offset,1024);
                if(page==null) foreach(var x in batch) sum+=a.Read(x).Value.X;
                else foreach(var x in batch) sum+=page.Read(x).Value.X;
            }
        }
        int n=kind=="shared"?65536:16384;
        int direct=page==null?n:0;
        log?.WriteLine($"{kind},{mode},{n},{builds*1024+direct},{builds},{n-direct},{direct},{builds*1024},{structure},{sources}");
        return sum;
    }

    private static void Scale()
    {
        foreach(int scale in new[]{1,1000})
        {
            var w=new Workshop(scale);
            Require(Demand(w,requests,"full")==Demand(new Workshop(),requests,"direct"));
            Require(w.View.Query(Probe.Bounds,[],Wind.Channel)==1);
            Time("extent"+scale,"discoverAndPrepare",4096,() =>
            {
                var reading=At(w.View,w.Air,Wind,Probe,0,0);
                return reading.Value.X+Demand(w,requests,"full");
            });
        }
        foreach(int count in new[]{16,1024,16384,100000})
        {
            var w=new Workshop();
            for(int i=8;i<count;i++) w.Registry.SetChannel(w.Registry.Register(i+1,new(0,0,0,1,1,1)),Wind.Channel,100+i);
            var v=w.Registry.Publish();
            Require(v.Volumes.Length==count && v.Query(Probe.Bounds,[],Wind.Channel)==1);
            Time("resident"+count,"discovery",1,() => At(v,w.Air,Wind,Probe,0,0).Value.X);
            if(count==100000) continue;
            var providers=new Observation<Vector3>[count];
            providers[0]=w.Air;
            for(int i=8;i<count;i++)
                providers[i]=new(v,v.Volumes[i].Id,Wind,100+i,Guid.NewGuid(),1,0,new Constant<Vector3>(new(i,0,0)));
            Time("resident"+count,"known",1,() => At(v,providers[0],Wind,Probe,0,0,w.Building).Value.X);
            Time("resident"+count,"bound",1,() => providers[0].Read(Probe).Value.X);
            GC.KeepAlive(providers);
        }
    }

    private static void Retention()
    {
        foreach(int history in new[]{0,1,8})
        {
            var w=new Workshop();
            var ring=new Region<Vector3>[history+1];
            long revision=0;
            double Publish()
            {
                long rev=++revision;
                var a=w.PublishWind(new((int)(rev%10)),rev,rev);
                var page=new Region<Vector3>(a,Slice,250,1024);
                ring[rev%ring.Length]=page;
                return page.Read(Probe).Value.X;
            }
            Time("history"+history,"refresh",1024,Publish);
            for(int i=0;i<=history;i++) Require(ring[(revision-i)%ring.Length].Source.Revision==revision-i);
            GC.KeepAlive(ring);
        }
        // Isolated retained heap estimate, after ALL normal timing. Many live independent snapshots.
        var owner=new Workshop();
        var retained=new Region<Vector3>[256];
        long start=GC.GetTotalMemory(true);
        for(int i=0;i<retained.Length;i++)
            retained[i]=new(owner.PublishWind(new(i),i+2,i),Slice,250,1024);
        long delta=GC.GetTotalMemory(true)-start;
        Console.WriteLine($"retained heap delta for 256={delta} bytes, page payload={retained[0].PayloadBytes}");
        GC.KeepAlive(retained);
    }
}
