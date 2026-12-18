namespace Baseline;

static partial class Program
{
    static void Trial(string scene,string model,string op,Func<long> job,int n=1,Action? reset=null)
    {
        Add(scene,model,op,n,job,reset);
        Add(scene,model+"-dup",op,n,job,reset);
    }
    static long Bits(double d)=>BitConverter.DoubleToInt64Bits(d);
    static void Register(string id)
    {
        switch(id)
        {
            case "proof":ExteriorProof();Events();FineProof();Deep();break;
            case "blocks":Blocks();break;
            case "extent":Scale();break;
            case "support":Support();break;
            case "memory":Memory();break;
            case "joint":Paced();break;
            case "steady":Steady();break;
            case "publication":Readers();break;
            case "wind":Wind();break;
            case "confirm":
            case "exterior":
                foreach(string s in new[]{"dry","walls","wet"})
                foreach(int lane in new[]{0,1,2})
                foreach(int stride in new[]{1,4})
                {
                    if(stride==4&&s!="walls")continue;
                    Trial(s,"S"+lane+(stride==4?"quarter":""),"replay",()=>
                    {
                        var f=Room(lane,s);
                        double total=0;
                        for(int i=1;i<=12;i++)
                        {
                            if(i==9){f.Remove(1);if(s!="walls")f.Bind(Discharge.Sealed,[]);}
                            f.Advance(.025);
                            if(i%stride==0)
                            {
                                var v=f.Publish();
                                if(i%4==0)total+=v.Ledger.Current;
                            }
                        }
                        return Bits(total);
                    });
                }
                break;
            default:throw new ArgumentException(id);
        }
    }
    static Plume Layer(bool adaptive)
    {
        var f=new Plume(new(8,4),adaptive:adaptive);
        for(int z=0;z<32;z++)
        for(int x=0;x<32;x++)f.Seed(new(x,31,z),.01);
        f.Step();
        return f;
    }
    static Plume Run(int metres=64,int steps=12,int edge=4,bool adaptive=false,bool scan=false,int n=1,N.OccupancyView? geometry=null)
    {
        var f=new Plume(new(metres,4,geometry),edge,adaptive,scan);
        for(int i=0;i<n;i++)f.Set(i,Origin.Move(0,32*i),2);
        for(int t=0;t<steps;t++)f.Step();
        return f;
    }
    static void Blocks()
    {
        foreach(int edge in new[]{4,8,16})
        foreach(bool adaptive in new[]{false,true})
        foreach(bool scan in new[]{false,true})
        {
            if(scan&&edge!=4)continue;
            var m=(adaptive?"S4":"S3")+edge+(scan?"scan":"");
            Trial("local",m,"replay",()=>Run(8,12,edge,adaptive,scan).Publish().Values);
        }
        Trial("local","Fine","replay",()=>
        {
            var d=new SmokeField(SmokeMode.Fine);d.Set(1,new(2,3,2),2);
            for(int i=0;i<12;i++)d.Advance(.025);
            return d.Publish().Cells.Length;
        });
        // Full support reset outside the clock. All cells have mass from the first update.
        foreach(var m in new[]{"Fine","S3","S4"})
        {
            Plume? f=null;SmokeField? dense=null;
            Trial("full",m,"replay",()=>
            {
                if(dense!=null){dense.Advance(.025);return Bits(dense.Publish().Ledger.Current);}
                f!.Step();return f.Publish().Values;
            },reset:()=>
            {
                if(m=="Fine")
                {
                    using var stream=File.OpenRead("docs/evidence/sandbox.6b/C0-1024.br");
                    dense=Restore(stream);
                }
                else f=Loaded(m=="S4");
            });
        }
    }

    static void Scale()
    {
        foreach(int size in new[]{16,64,256,1024,4096,65536})
        foreach(bool adaptive in new[]{false,true})
        {
            string name=(adaptive?"S4":"S3")+"-"+size;
            var idle=new Plume(new(size,4),adaptive:adaptive);
            Trial("empty",name,"step",()=>{idle.Step();return Bits(idle.Seconds);});
            Trial("extent",name,"replay",()=>Run(size,adaptive:adaptive).Publish().Values);
            var f=Run(size,adaptive:adaptive);
            Log(new{kind="scale",name,size,f.Domain.Potential,f.Values,f.Slots,f.Active,f.Blocks,f.Starts,
                f.Peak,f.Payload,f.Inspections,f.Visits,f.Transfers,f.Crossings,mass=Audit(f)});
        }
        foreach(int n in new[]{1,2,4,8})
            Trial("plumes","N"+n,"replay",()=>Run(n:n).Publish().Values);
        foreach(int steps in new[]{4,8,12,24})
            Trial("duration","T"+steps,"replay",()=>Run(steps:steps).Publish().Values);
        foreach(int count in new[]{0,1,16,256})
        {
            var world=new N.OccupancyWorld();
            for(int j=0;j<count;j++)
            for(int x=0;x<8;x++)for(int y=0;y<8;y++)
            {
                int lo=j*10+16;
                foreach(int k in new[]{0,7})
                {
                    world.Set(new(lo+x,k,y),N.PointOccupancy.Occupied);
                    world.Set(new(lo+k,y,x),N.PointOccupancy.Occupied);
                    world.Set(new(lo+x,y,k),N.PointOccupancy.Occupied);
                }
            }
            var geo=world.Publish();
            var f=Run(4096,geometry:geo);
            Log(new{kind="rooms",count,world.Last,f.Values,f.Active,f.Transfers,mass=Audit(f)});
            Trial("rooms","R"+count,"replay",()=>Run(4096,geometry:geo).Publish().Values);
        }
    }

    static void Readers()
    {
        foreach(int stride in new[]{0,1,4,8,16})
        foreach(int readers in new[]{1,4})
        {
            if(readers==4&&stride!=1)continue;
            Trial("service",$"P{stride}x{readers}","replay",()=>
            {
                var f=Run(steps:0);double sum=0;
                for(int i=1;i<=16;i++)
                {
                    f.Step();
                    if(stride>0&&i%stride==0)
                        for(int j=0;j<readers;j++)sum+=f.Publish().Read(Origin)!.Value;
                }
                return Bits(sum)+f.Transfers;
            });
        }
        foreach(bool active in new[]{false,true})
        {
            string s=active?"live":"zero";
            var f=Run(steps:active?12:0,n:active?1:0);
            var v=f.Publish();
            Trial(s,"reuse","acquire",()=>f.Publish().Revision);
            Trial(s,"point","sample",()=>Bits(v.Read(Origin)!.Value));
            Trial(s,"dense","export",()=>{var a=new double[32768];v.Export(default,32,a);return Bits(a[0]);});
        }
    }

    static void Wind()
    {
        foreach(string name in new[]{"empty","wall","opening","posts","alternating"})
        {
            var world=new N.OccupancyWorld();
            for(int z=0;z<16;z++)
            for(int x=0;x<64;x++)
                if(x==6&&(name=="wall"||name=="opening"&&z is not(7 or 8)||name=="posts"&&z is 4 or 8 or 12)
                    ||name=="alternating"&&(x+z)%2==1)world.Set(new(x,0,z),N.PointOccupancy.Occupied);
            var v=world.Publish();
            world.Set(new(2,0,7),N.PointOccupancy.Occupied);
            var edited=world.Publish();
            foreach(string m in new[]{"W0","W1","W2"})
            {
                bool intervals=m=="W2";
                long before=Bytes();
                var ready=new Shelter(v,intervals);
                long bytes=Bytes()-before;
                var next=new Shelter(edited,intervals);
                for(int i=0;i<1024;i++)
                {
                    int x=i%64,z=i/64;
                    Check(ready.Blocked(x,z)==Shelter.Ray(v,x,z)&&next.Blocked(x,z)==Shelter.Ray(edited,x,z),"wind");
                }
                if(m!="W0")
                {
                    Log(new{kind="shelter",name,m,ready.Count,bytes});
                    Trial(name,m,"build",()=>new Shelter(v,intervals).Count);
                    Trial(name,m,"edit",()=>new Shelter(edited,intervals).Count);
                }
                Trial(name,m,"sample",()=>
                {
                    int sum=0;
                    for(int i=0;i<1024;i++)if(m=="W0"?Shelter.Ray(v,i%64,i/64):ready.Blocked(i%64,i/64))sum++;
                    return sum;
                },1024);
            }
        }
    }
}
