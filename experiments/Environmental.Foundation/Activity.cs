namespace EF;

static partial class Study
{
    readonly record struct Site(int X,int Y,int Z);
    readonly record struct Link(int From,int To,double Area);
    readonly record struct Observation(int Id,double Temperature,double Speed);

    // Indexed room origins. Each complete room has the same four-port loop.
    sealed class Sites
    {
        readonly Dictionary<Site,int> index;
        readonly Loop[] states;
        readonly Link[] links;
        readonly List<int> active=new(2);
        readonly Site limit;
        public readonly Site Last;
        public int Work, Ports;
        public long Payload=>24L*index.EnsureCapacity(0)+4L*index.EnsureCapacity(0)+
            states.Length*(8+12*8+4*8)+16L*links.Length+8;
        public Sites(Site extent,int rooms,int connected)
        {
            limit=extent;
            index=new(rooms);
            states=new Loop[rooms];
            links=new Link[4*connected];
            for(int i=0;i<rooms;i++)
            {
                Last=i==0?default:new(8192+(i%128)*32,0,8192+i/128*64);
                if(!Inside(Last)) throw new InvalidDataException("extent");
                index.Add(Last,i);
                states[i]=new();
                if(i<connected)
                    for(int j=0;j<4;j++) links[4*i+j]=new(4*i+j,4*i+(j+1)%4,2.5);
            }
        }
        bool Inside(Site p)=>p.X>=0 && p.Y>=0 && p.Z>=0 &&
            p.X<limit.X && p.Y<limit.Y && p.Z<limit.Z;
        public int Find(Site p)=>Inside(p)?index.GetValueOrDefault(p,-1):-1;
        public int Wake(Site p)
        {
            int i=Find(p);
            if(i<0 || 4*i>=links.Length || active.Contains(i)) return 0;
            for(int j=0;j<4;j++)
            {
                var link=links[4*i+j];
                if(link.From!=4*i+j || link.To!=4*i+(j+1)%4 || link.Area!=2.5)
                    throw new InvalidDataException("loop topology");
            }
            active.Add(i);
            return 4;
        }
        public void Sleep()=>active.RemoveAt(active.Count-1);
        public double Tick(int step)
        {
            double sum=0;
            foreach(int i in active)
            {
                states[i].Step(step);
                sum+=states[i].Speed;
                Work++;
                Ports+=4;
            }
            return sum;
        }
        public Observation[] Publish()
        {
            Observation[] view=new Observation[active.Count];
            for(int j=0;j<view.Length;j++)
            {
                int i=active[j];
                view[j]=new(i,states[i].T[0],states[i].Speed);
            }
            return view;
        }
    }

    static void Activity()
    {
        using var log=Table("activity","case,x,y,z,rooms,links,activeCompartments,loopSteps,activeLinkVisits,backingB,heapB,publishB,speed");
        Site large=new(1024000,256000,1024000);
        (string name,Site extent,int rooms,int linked)[] cases=[
            ("base",new(1024,256,1024),1,1),("double",new(2048,256,1024),1,1),
            ("expanded",large,1,1),("resident",large,8193,1),("connected",large,8193,8193)];
        double? speed=null;
        foreach(int id in Order(cases.Length))
        {
            var (name,extent,rooms,linked)=cases[id];
            string key="H."+name+".";
            long start=GC.GetTotalMemory(true);
            Sites world=new(extent,rooms,linked);
            long bytes=GC.GetTotalMemory(true)-start;
            Check(world.Find(extent)==-1 && world.Find(world.Last)==rooms-1,"index");
            Bench(key+"init",()=>new Sites(extent,rooms,linked).Find(default),1,11);
            Bench(key+"idle",()=>world.Tick(0),8192);
            Bench(key+"lookup",()=>world.Find(world.Last),8192);
            Check(world.Work==0 && world.Tick(0)==0,"idle");
            Bench(key+"wakeSleep",()=>{
                int links=world.Wake(default);
                world.Sleep();
                return links;
            },2048);
            Check(world.Wake(world.Last)==(linked==rooms?4:0),"remote connectivity");
            if(linked==rooms) world.Sleep();
            Check(world.Wake(default)==4 && world.Wake(default)==0,"wake");
            var held=world.Publish();
            for(int i=0;i<1200;i++) world.Tick(i);
            double u=world.Publish()[0].Speed;
            speed??=u;
            Check(u==speed && held[0].Speed==0 && world.Work==1200 && world.Ports==4800,"active work");
            log.WriteLine($"{name},{extent.X},{extent.Y},{extent.Z},{rooms},{4*linked},4,{world.Work},{world.Ports},{world.Payload},{bytes},24,{u}");
            Bench(key+"publish",()=>world.Publish()[0].Speed,1024);
            Bench(key+"tick",()=>world.Tick(0),2048);
        }
    }
}
