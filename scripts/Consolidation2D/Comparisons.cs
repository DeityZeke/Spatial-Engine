using ModuleExample;
namespace Baseline;

static partial class Program
{
    static Plume Local(N.OccupancyView? geometry=null,Acquisition access=Acquisition.Point,Execution op=Execution.Full,
        Publication sharing=Publication.Copy,bool decay=false)
    {
        var f=new Plume(new(4096,4,geometry)){Application=op,Access=access,Publishing=sharing,Decay=decay?.15:0};
        f.Set(1,Origin,2);
        return f;
    }
    static void Access()
    {
        // One unrelated 16 m root colliding with local partition 0, and a noncolliding sibling.
        var collision=Enumerable.Range(2,4096).First(i=>
        {
            var test=new N.OccupancyWorld();test.Set(new(i*16,0,0),N.PointOccupancy.Occupied);
            return test.Publish().Measure().Population[0]>0;
        });
        foreach(int count in new[]{0,1,16,256,-1,-2})
        {
            var world=Shells(Math.Max(0,count));
            if(count<0)world.Set(new(16*(count==-1?collision:1),0,0),N.PointOccupancy.Occupied);
            var v=world.Publish();int partition=v.Measure().Population[0];
            world.Set(new(5,1,4),N.PointOccupancy.Occupied);var edit=world.Publish();
            foreach(var mode in Enum.GetValues<Acquisition>())
            {
                string label=count<0?(count==-1?"collision":"other"):count.ToString();
                Plume Run(bool change)
                {
                    var f=Local(v,mode);
                    for(int i=0;i<12;i++)
                    {
                        if(change&&i==6)f.Replace(edit);
                        if(change&&i==9)f.Replace(v);
                        f.Step();
                    }
                    f.Publish();return f;
                }
                var p=Run(false);
                BalanceCheck(p);
                Log(new{kind="access",label,partition,mode=mode.ToString(),p.Transfers,p.Inspections,p.Lookups,p.Prepared,p.Reuses,p.WordLoads});
                if(count>=0||mode==Acquisition.Point)
                    Trial("rooms",mode+label,"replay",()=>Run(false).Transfers);
                if(count==256)Trial("replace",mode.ToString(),"replay",()=>Run(true).Transfers);
            }
            Trial("directory","root"+count,"sample",()=>
            {
                int sum=0;
                for(int j=0;j<1024;j++)sum+=(int)v.GetCell(new(j%8,j%5,j%7));
                return sum;
            },1024);
        }
    }

    static void Contact()
    {
        foreach(var mode in Enum.GetValues<Connectivity>())
        {
            string name=mode.ToString();
            SmokeField f=null!;
            void Reset()=>f=Loaded(mode);
            Trial("pulse",name,"edit",()=>{f.Bind(Discharge.Passive,Port);return f.Links;},reset:Reset);
            Trial("wet",name,"replay",()=>
            {
                f.Bind(Discharge.Passive,Port);
                for(int j=0;j<8;j++)
                {
                    if(j==2)f.Bind(Discharge.Passive,More);
                    if(j==5)f.Bind(Discharge.Sealed,[]);
                    f.Advance(.025);sink^=f.Publish().Cells.Length;
                }
                return f.Transfers;
            },reset:Reset);
            Trial("deep",name,"replay",()=>{f.Advance(.025);return f.Transfers;},reset:Reset);
            Trial("startup",name,"build",()=>Loaded(mode).StoredContacts);
            Reset();
            long before=f.NeighborSearches;
            f.Bind(Discharge.Passive,Port);
            Log(new{kind="edit",name,f.Links,f.Derived,f.LastConstructed,f.EdgeCapacityBytes,searches=mode==Connectivity.Full?6*f.Records:f.NeighborSearches-before});
        }
    }

    static void Workshop()
    {
        foreach(var mode in Enum.GetValues<Connectivity>())
        foreach(string scene in new[]{"wind","heat","combined"})
        {
            Trial(scene,mode.ToString(),"replay",()=>
            {
                var r=new Room(true){CarrierEnabled=scene=="combined"};
                r.Smoke.UseConnectivity(mode);
                for(int i=0;i<16;i++)
                {
                    if(i is 4 or 9)r.Door(i==9);
                    if(i==12)r.SetSource(false);
                    r.Tick(scene=="heat"?Input.None:Input.Observed,scene=="wind"?Input.None:Input.Observed);
                }
                return r.Smoke.Transfers;
            });
        }
    }

    static Plume Full(Execution op,Publication sharing=Publication.Copy)
    {
        var f=new Plume(new(8,4)){Application=op,Publishing=sharing};
        for(int x=0;x<32;x++)for(int y=0;y<32;y++)for(int z=0;z<32;z++)
            f.Seed(new(x,y,z),.02);
        return f;
    }
    static Plume Layer(bool native,bool move=false)
    {
        var f=new Plume(new(8,4),adaptive:true){Transport=move,NativeLayers=native,Decay=.5};
        for(int x=0;x<32;x++)for(int y=28;y<32;y++)for(int z=0;z<32;z++)
            f.Seed(new(x,y,z),.02);
        f.Step();
        return f;
    }
    static void Operation()
    {
        foreach(var op in Enum.GetValues<Execution>())
        {
            foreach(bool decay in new[]{false,true})
            {
                Plume Replay()
                {
                    var f=Local(op:op,decay:decay);
                    for(int i=0;i<12;i++)f.Step();
                    f.Publish();return f;
                }
                var sample=Replay();
                Log(new{kind="application",op=op.ToString(),decay,sample.Applied,sample.Visits,sample.Transfers});
                Trial(decay?"decay":"short",op.ToString(),"replay",()=>Replay().Applied);
            }
            Plume full=null!;
            Trial("filled",op.ToString(),"replay",()=>{full.Step();return full.Publish().Values;},reset:()=>full=Full(op));
        }
        foreach(bool move in new[]{false,true})
        foreach(bool direct in new[]{false,true})
        {
            Plume Run()
            {
                var f=Layer(direct,move);
                for(int i=0;i<8;i++)f.Step();
                f.Publish();return f;
            }
            var a=Run();
            Log(new{kind="native",move,direct,a.Values,a.Payload,a.Applied,a.Refinements,a.Collapses,a.NativeBlocks,a.NativeValues});
            Trial(move?"layer":"uniform",direct?"Direct":"Expand","replay",()=>Run().Applied);
        }
    }

    static void Density()
    {
        foreach(int n in new[]{0,1,2,4,8,16,24,32,48,56,63,64})
        foreach(var op in Enum.GetValues<Execution>())
        {
            // Same touched set and change law. Include construction of each processing collection.
            var order=Enumerable.Range(0,64).OrderBy(j=>j*37%64).Take(n).ToArray();
            double[] delta=new double[64];byte[] ids=new byte[64];
            long Iterate()
            {
                ulong mask=0;int count=0;
                foreach(int i in order)
                {
                    delta[i]=i+1;
                    if(op==Execution.Indices)ids[count++]=(byte)i;
                    else if(op!=Execution.Full)mask|=1UL<<i;
                }
                double sum=0;
                if(op==Execution.Full||op==Execution.Hybrid&&BitOperations.PopCount(mask)>=32)
                {
                    for(int i=0;i<64;i++){sum+=delta[i];delta[i]=0;}
                }
                else if(op==Execution.Indices)
                    for(int j=0;j<count;j++){int i=ids[j];sum+=delta[i];delta[i]=0;}
                else for(;mask!=0;mask&=mask-1)
                {
                    int i=BitOperations.TrailingZeroCount(mask);sum+=delta[i];delta[i]=0;
                }
                return (long)sum;
            }
            Check(Iterate()==order.Sum(x=>x+1),"density");
            Trial("active"+n,op.ToString(),"apply",Iterate);
        }
    }
}
