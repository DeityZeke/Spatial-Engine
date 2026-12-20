using System.Text.Json;
using static Workshop;
using static Measures;

// One probe's retained readings are values. Only the selected wind page retains a source snapshot.
internal static class Survey
{
    private readonly record struct Row(long Ms, Point Position, Reading<Material> Material, Reading<double> K,
        Reading<Vector3> Velocity, Reading<double> Depth, long WindRevision, long WindMs);

    private sealed class Marker(Point position, int interval)
    {
        private readonly Row[] recent = new Row[24];
        private long next;
        public int Samples { get; private set; }
        public bool Enabled = true;
        public Row Latest => Samples > 0 ? recent[(Samples-1)%24] : throw new InvalidOperationException();
        public void Move(Point p)
        {
            Array.Clear(recent);
            position = p;
            Samples = 0;
            next = 0;
        }

        public void Tick(Workshop w, long ms, Point? moving = null)
        {
            if (!Enabled || ms < next) return;
            next += (1 + (ms-next)/interval)*interval;
            var p = moving ?? position;
            var v = w.View;
            recent[Samples++%24] = new(ms,p,At(v,w.MaterialAt,Surface,p,ms,ms,w.Chimney),
                At(v,w.Temperature,Heat,p,ms,ms,w.Room), At(v,w.Air,Wind,p,ms,100,w.Building),
                At(v,w.Water,Depth,p,ms,ms,w.Room),w.Air.Revision,w.Air.SourceMs);
        }
    }

    public static void Run(string? path = null)
    {
        int[] intervals = [100,500,1000,5000];
        foreach(int count in new[]{1,4,16,64,256})
        {
            var w = new Workshop();
            var pins = Enumerable.Range(0,count).Select(i => new Marker(Probe,intervals[i%4])).ToArray();
            var body = intervals.Select(ms => new Marker(Probe,ms)).ToArray();
            for(int frame=0;frame<=300;frame++)
            {
                long ms = frame*1000/60;
                if(frame%6==0) w.Air=w.PublishWind(new(3+frame/60f),frame+2,ms);
                foreach(var pin in pins) pin.Tick(w,ms);
                for(int j=0;j<body.Length;j++)
                    body[j].Tick(w,ms,Probe with { X=Probe.X+frame, Y=100+j*450 });
            }
            for(int i=0;i<count;i++) Require(pins[i].Samples==1+5000/intervals[i%4]);
            Require(body.All(b=>b.Latest.Position.X==Probe.X+300));
            var selected=pins[^1];
            selected.Enabled=false;
            selected.Tick(w,10000);
            Require(selected.Latest.Ms==5000);
            selected.Move(Still);
            Require(selected.Samples==0);
            selected.Enabled=true;
            selected.Tick(w,10000);
            Require(selected.Samples==1 && selected.Latest.Velocity.Status==Status.Expired);
        }
        var rows = Timeline();
        Require(rows.Count==41);
        if(path!=null)
        {
            string html=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Survey.html"));
            File.WriteAllText(path,html.Replace("/*DATA*/",JsonSerializer.Serialize(rows)));
        }
        Console.WriteLine("Survey probe populations, timing, history and replay passed");
    }

    private static string Display<T>(Reading<T> value) where T:unmanaged =>
        value.Status==Status.Available ? value.Value.ToString()! : value.Status.ToString();

    private static List<object> Timeline()
    {
        var w=new Workshop();
        var r=w.Registry;
        var p=r.RegisterPort(w.Room,Basin);
        var q=r.RegisterPort(w.Building,Basin);
        r.SetChannel(w.Room,Openings.Light,1);
        r.SetChannel(w.Building,Openings.Light,2);
        r.SetPortChannel(p,new(Openings.Light,1));
        r.SetPortChannel(q,new(Openings.Light,2));
        var shutter=r.Connect(p,q,new(1));
        r.SetPath(shutter,new(Openings.Light,10));
        r.Publish();
        var permission=new Permissions(w.View,w.Room,Openings.Light);
        var rows=new List<object>();
        Region<Vector3>? current=null, held=null;
        var fast=new Marker(Probe,100);
        var slow=new Marker(Still,500);
        int builds=0, edits=0, publications=0;
        float velocity=3;
        for(int frame=0;frame<=120;frame++)
        {
            long ms=frame*1000/60;
            if(frame>0) velocity+=.015625f;
            if(frame is 36 or 84)
            {
                r.SetState(shutter,new(frame==36 ? 0 : 1));
                r.Publish();
                Require(!permission.Valid(w.View,new Route[1]));
                permission=new(w.View,w.Room,Openings.Light);
                edits++;
            }
            if(frame%6==0)
            {
                w.Air=w.PublishWind(new(velocity),frame+2,ms);
                w.Water=new(w.View,w.Room,Depth,33,w.Water.Lifetime,frame+2,ms,new Tank(5000-frame*25));
                publications++;
            }
            fast.Tick(w,ms);
            slow.Tick(w,ms);
            if(frame%3!=0) continue;
            bool demand=frame is < 60 or >= 78;
            string action="reused";
            if(!demand)
            {
                action=current==null ? "no demand" : "retired";
                current=null;
            }
            else if(current?.Source.Check(w.View,w.Air,Wind,ms,50)!=Status.Available)
            {
                action=current==null ? "prepared" : "source changed";
                current=new(w.Air,Slice,250,1024);
                held??=current;
                builds++;
            }
            var focus=frame switch
            {
                < 30 => Probe, < 60 => Still, < 78 => new Point(-13000,1100,-9900),
                < 96 => new Point(-6000,1100,-11000), _ => Probe with { X=Probe.X+frame }
            };
            var direct=At(w.View,w.Air,Wind,focus,ms,50,w.Building);
            if(current!=null) Require(current.Read(focus).Value==direct.Value);
            var selected=new Marker(focus,100);
            selected.Tick(w,ms);
            var row=selected.Latest;
            var allowed=w.View.QueryRoutes(w.Room,Openings.Light,[],Direction.Both)==1;
            Require(allowed==(frame<36 || frame>=84));
            rows.Add(new { ms, x=focus.X,y=focus.Y,z=focus.Z, action, builds, allowed,
                rev=w.Air.Revision, registry=w.View.Revision, age=ms-w.Air.SourceMs, speed=velocity,
                wind=Display(direct), prepared=current==null ? "Absent" : Display(current.Read(focus)),
                historical=Display(held!.Read(focus)), exact=w.Air.Check(w.View,w.Air,Wind,ms,0).ToString(),
                heat=Display(row.K), water=Display(row.Depth), litres=((Tank)w.Water.Field).Litres,
                material=Display(row.Material), a=Display(fast.Latest.Velocity), b=Display(slow.Latest.Velocity),
                ageA=ms-fast.Latest.WindMs, ageB=ms-slow.Latest.WindMs });
        }
        Require(edits==2 && publications==21 && fast.Samples==21 && slow.Samples==5 && builds==18);
        return rows;
    }
}
