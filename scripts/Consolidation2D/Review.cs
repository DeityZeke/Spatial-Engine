namespace Baseline;

static partial class Program
{
    static void Clear()=>Review(true);
    static void Review(bool clear=false)
    {
        // Matched, pre-change S3. The same 32^3 initial condition, application and observation.
        foreach(bool full in new[]{true,false})
        {
            var v=Shells(256).Acquire();
            Frozen.Plume old=null!;
            void Reset()
            {
                old=new(new(full?8:4096,4,full?null:v));
                if(full)
                {
                    for(int x=0;x<32;x++)for(int y=0;y<32;y++)for(int z=0;z<32;z++)
                        old.Seed(new(x,y,z),.02);
                }
                else old.Set(1,new(18,3,18),2);
            }
            long Advance()
            {
                for(int j=0;j<(full?1:12);j++)old.Step();
                return old.Publish().Values;
            }
            var name=full?"denseControl":"plumeControl";
            Trial(name,"Frozen","replay",Advance,reset:Reset);
            foreach(bool opt in new[]{false,true})
            {
                Plume current=null!;
                void Prepare()=>current=full?Full(opt?Execution.Mask:Execution.Full):Local(v,opt?Acquisition.Neighborhood:Acquisition.Point);
                long Update()
                {
                    for(int j=0;j<(full?1:12);j++)current.Step();
                    return current.Publish().Values;
                }
                Prepare();Reset();Check(Advance()==Update(),"payload");
                foreach(var (p,m) in old.Publish().Inventory())
                    Check(current.Publish().Read(new(p.X,p.Y,p.Z))==m,"frozen state");
                Trial(name,opt?"Candidate":"OriginalPolicy","replay",Update,reset:Prepare);
            }
        }
        // Single independent repeat. Preserve all first results, do not pool.
        if(!clear){Access();Contact();}
        Operation();
    }
}
