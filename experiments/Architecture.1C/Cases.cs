internal static partial class Proof
{
    static List<Case> Cases()
    {
        var cases=new List<Case>();
        void Add(string name,Lane lane,Func<long> run,Action? setup=null)
            =>cases.Add(new(name,lane.ToString(),run,setup));
        var b=Box.Small;
        var dummy=Trial.New(b,new Writer(Lane.A,b).Publish());
        long Scan(Page p,Box box)
        {
            long sum=0;
            for(int i=0;i<box.Size;i++)
            {
                var q=box.At(i);
                var mask=p.Kind<=Lane.Clone?dummy.Original(p.Core,q):p.Read(q).Require();
                sum=sum*31+(long)mask;
            }
            return sum;
        }
        foreach(var lane in All)
        {
            var (a,next)=Two(lane);
            bool stock=lane==Lane.A;
            Add("acquire8",lane,()=>Scan(next,b));
            Add("init",lane,()=>stock?Stock.New(b,a).Count:Trial.New(b,a).Count);
            Add("views",lane,()=>stock?Stock.Replay(b,a,next).Count:Trial.Replay(b,a,next).Count);
            Add("writers",lane,()=>Historical(lane));
            RoomHeat s=null!;
            SpatialLab.Pilot.RoomHeat t=null!;
            void Start()
            {
                if(stock) s=Stock.Start(b,a);
                else t=Trial.Start(b,a);
            }
            long Replace()
            {
                if(stock) {s.Replace(next.Core);return s.Count;}
                t.Replace(next);return t.Count;
            }
            Add("replace",lane,Replace,Start);
            if(lane is Lane.A or Lane.C or Lane.E)
            {
                Add("advance",lane,()=>{
                    if(stock){s.Advance(.125);return s.Steps;}
                    t.Advance(.125);return t.Steps;
                },()=>{Start();Replace();});
                var observation=Trial.Start(b,a);
                var installed=Stock.Start(b,Two(Lane.A).A);
                Add("observe",lane,()=>BitConverter.DoubleToInt64Bits(
                    (stock?installed.Publish():observation.Publish()).Sample(new(5,5,5))));
            }
            Add("ownership",lane,()=>Two(lane).B.Fetched>=0?2:0);
            var shop=Tape.Shop();
            Add("shop0",lane,()=>Life(lane,shop));
        }
        cases.Add(new("writers","Dual",()=>Shadow.Replay()));

        foreach(var lane in Focus)
        {
            foreach(int keep in new[]{1,8})
            {
                var shop=Tape.Shop(keep);
                Add("shop"+keep,lane,()=>Life(lane,shop));
            }
            foreach(int interval in new[]{0,1,10,100})
            {
                var t=Tape.Cadence(interval);
                Add("every"+interval,lane,()=>Life(lane,t));
            }
            foreach(string change in Local)
            {
                var t=Tape.Change(change);
                Add("edit-"+change,lane,()=>Life(lane,t));
            }
            foreach(int n in new[]{8,256,512})
            {
                var t=Tape.Change("one",n);
                Add("roots"+n,lane,()=>Life(lane,t));
            }
        }

        foreach(var lane in new[]{Lane.A,Lane.C,Lane.E})
        {
            foreach(var (name,shift,remote) in new[]{("east",400000000,0),("west",-400000000,0),("remote",0,256)})
            {
                var t=Tape.Change("one",8,shift,remote);
                Add(name,lane,()=>Life(lane,t));
            }
            foreach(int extent in new[]{128,256,1<<29})
            {
                var t=Tape.Change("one",8);
                Add("extent"+extent,lane,()=>{
                    // A declared half-open envelope is external to sparse authority.
                    if(t.Box.Min.X< -extent || t.Box.Max.X>extent) throw new ArgumentException();
                    return Life(lane,t);
                });
            }
        }
        foreach(string scene in new[]{"empty","full","rare","sparse","surface","alternating","random"})
        {
            Box box=scene=="random"?Box.Mixed:Box.Medium;
            var edits=box.Pattern(scene);
            long? expected=null;
            foreach(var lane in All)
            {
                if(lane==Lane.Clone) continue;
                var w=new Writer(lane,box);
                w.Apply(edits);
                var page=w.Publish();
                var answer=Scan(page,box);
                expected??=answer;
                Check(answer==expected,scene);
                Add("scan-"+scene,lane,()=>Scan(page,box));
                if(scene=="random" && lane is Lane.E or Lane.G)
                {
                    foreach(int count in new[]{1,16})
                    {
                        Add("reuse"+count,lane,()=>{
                            var p=w.Publish();
                            long total=0;
                            for(int j=0;j<count;j++) total+=Scan(p,box);
                            return total;
                        });
                    }
                }
            }
        }
        var words=Enumerable.Range(0,256).Select(i=>unchecked((ulong)i*0x9e3779b97f4a7c15)).ToArray();
        cases.Add(new("convert256","Morton",()=>{
            long total=0;
            foreach(ulong m in words) total+=(long)Boundary.Order.Linear(m);
            return total;
        }));
        return cases;
    }
}
