using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using Op = (string Name, System.Func<long> Run, System.Action? Setup);

internal static partial class Proof
{
    // A and B run exactly the same client in two private load contexts. Change
    // only Thermal. Only framework delegates cross this boundary, before timing.
    static List<Case> Cases()
    {
        List<Case> cases=[];
        foreach(string label in new[]{"A","B","C","E","PublicCopy"})
        {
            var context=new AssemblyLoadContext(label);
            string root=AppContext.BaseDirectory;
            var path=label=="A"?Path.Combine(root,"old"):root;
            foreach(string dependency in new[]{"Spatial.Core","Spatial.Core.Next","Spatial.Thermal"})
            {
                var file=Path.Combine(dependency=="Spatial.Thermal"?path:root,dependency+".dll");
                var assembly=context.LoadFromAssemblyPath(file);
                Check(assembly.Location==file);
                Console.WriteLine($"{label} {dependency} {Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))}");
            }
            var host=context.LoadFromAssemblyPath(typeof(Proof).Assembly.Location);
            var method=host.GetType("Proof")!.GetMethod(nameof(Operations))!;
            var operations=method.CreateDelegate<Func<string,List<Op>>>()(label);
            foreach(var op in operations) cases.Add(new(op.Name,label,op.Run,op.Setup));
        }
        return cases;
    }

    public static List<Op> Operations(string label)
    {
        bool installed=label is "A" or "B";
        Lane lane=label switch {"C"=>Lane.C, "E"=>Lane.E, "PublicCopy"=>Lane.B, _=>Lane.A};
        var ops=new List<Op>();
        void Add(string name,Func<long> run,Action? setup=null)=>ops.Add((name,run,setup));
        var b=Box.Small;
        var (a,next)=Two(lane);
        var reader=Stock.New(b,Two(Lane.A).A);
        // Bind once to the private method in each installed DLL, without a
        // production visibility change. Only isolated scans pay this delegate.
        var acquire=typeof(RoomHeat).GetMethod("MaterialMask",BindingFlags.NonPublic|BindingFlags.Instance)!
            .CreateDelegate<Func<OccupancyView,RoomPoint,ulong>>(reader);
        long Scan(Page page,Box box)
        {
            long sum=0;
            for(int i=0;i<box.Size;i++)
            {
                var q=box.At(i);
                var mask=installed?acquire(page.Core,q):page.Read(q).Require();
                sum=sum*31+(long)mask;
            }
            return sum;
        }
        Add("acquire8",()=>Scan(next,b));
        Add("init",()=>installed?Stock.New(b,a).Count:Trial.New(b,a).Count);
        Add("views",()=>installed?Stock.Replay(b,a,next).Count:Trial.Replay(b,a,next).Count);
        Add("writers",()=>Historical(lane));
        RoomHeat s=null!;
        SpatialLab.Pilot.RoomHeat t=null!;
        void Start()
        {
            if(installed) s=Stock.Start(b,a);
            else t=Trial.Start(b,a);
        }
        long Replace()
        {
            if(installed){s.Replace(next.Core);return s.Count;}
            t.Replace(next);return t.Count;
        }
        Add("replace",Replace,Start);
        Add("advance",()=>{
            if(installed){s.Advance(.125);return s.Steps;}
            t.Advance(.125);return t.Steps;
        },()=>{Start();Replace();});
        Start();
        var stock=s;
        var trial=t;
        Add("observe",()=>BitConverter.DoubleToInt64Bits(
            (installed?stock.Publish():trial.Publish()).Sample(new(5,5,5))));
        Add("ownership",()=>Two(lane).B.Fetched>=0?2:0);
        void Replay(string name,Tape input)=>Add(name,()=>Life(lane,input));
        Replay("shop0",Tape.Shop());
        if(label=="PublicCopy")return ops;
        foreach(int keep in new[]{1,8})Replay("shop"+keep,Tape.Shop(keep));
        foreach(int interval in new[]{0,1,10,100})Replay("every"+interval,Tape.Cadence(interval));
        foreach(var edit in Local)Replay("edit-"+edit,Tape.Change(edit));
        foreach(int size in new[]{8,256,512})Replay("roots"+size,Tape.Change("one",size));
        foreach(var (name,shift,remote) in new[]{("east",400000000,0),("west",-400000000,0),("remote",0,256)})
            Replay(name,Tape.Change("one",8,shift,remote));
        foreach(int extent in new[]{128,256,1<<29})
        {
            var tape=Tape.Change("one",8);
            Add("extent"+extent,()=>{
                if(tape.Box.Min.X< -extent || tape.Box.Max.X>extent)throw new ArgumentException();
                return Life(lane,tape);
            });
        }
        foreach(string name in new[]{"empty","full","rare","sparse","surface","alternating","random"})
        {
            Box box=name=="random"?Box.Mixed:Box.Medium;
            var writer=new Writer(lane,box);
            writer.Apply(box.Pattern(name));
            var page=writer.Publish();
            Add("scan-"+name,()=>Scan(page,box));
            // Charge topology construction and one publication for each distribution.
            Add("build-"+name,()=>(installed?Stock.New(box,page).Publish():Trial.New(box,page).Publish()).Cells.Length);
        }
        return ops;
    }
}
