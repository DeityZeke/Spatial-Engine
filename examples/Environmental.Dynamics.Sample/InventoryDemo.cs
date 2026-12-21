using System.Text.Json;
using static ExchangeKind;

static class InventoryDemo
{
    const int X=18,Z=11,N=X*Z,Turn=54,End=88;
    static int Cell(int x,int z)=>x*Z+z;
    static readonly int cavity=Cell(12,2);
    static void Check(bool ok){if(!ok)throw new InvalidDataException("inventory replay");}
    static bool Solid(int x,int z)=>x==8&&z<6||Math.Abs(x-12)+Math.Abs(z-2)==1;
    static SectionGrid Room()
    {
        byte[] flags=new byte[N];
        for(int x=0;x<X;x++)
        for(int z=0;z<Z;z++)
            if(!Solid(x,z))
                flags[Cell(x,z)]=(byte)(1+(x+1<X&&!Solid(x+1,z)?2:0)+(z+1<Z&&!Solid(x,z+1)?4:0));
        return new(X,Z,1,1,flags);
    }
    static int[] Circuit()
    {
        List<int> path=[];
        void To(int x,int z)
        {
            if(path.Count==0){path.Add(Cell(x,z));return;}
            int i=path[^1];
            while(i!=Cell(x,z))
            {
                i+=x==i/Z?Math.Sign(z-i%Z):Z*Math.Sign(x-i/Z);
                path.Add(i);
            }
        }
        To(1,2);To(5,2);To(5,6);To(15,6);To(15,9);To(1,9);To(1,3);
        return path.ToArray();
    }
    static object Capture(Inventory q)
    {
        var h=q.Publish();
        return new{h.Time,h.AirMass,q.Budget,Stores=h.Stores.ToArray(),Transfers=q.Transfers.ToArray(),
            Cells=h.Values.ToArray().Select((v,i)=>(v,i)).Where(p=>p.v!=0).Select(p=>new[]{p.i,p.v})};
    }
    public static void Run(string? output)
    {
        var grid=Room();var path=Circuit();
        double[] u=new double[N],w=new double[N];
        for(int k=0;k<path.Length;k++)
        {
            int i=path[k],j=path[(k+1)%path.Length];
            (Math.Abs(j-i)==1?w:u)[Math.Min(i,j)]=.75*Math.Sign(j-i);
        }
        var forward=new Movement(grid,u,w,1);
        var reverse=new Movement(grid,u.Select(v=>-v).ToArray(),w.Select(v=>-v).ToArray(),1);
        List<object> frames=[];
        double east=0,west=0,peakError=0;
        foreach(bool swap in new[]{false,true})
        {
            var smoke=new InventoryPlan("Smoke",grid,swap?Scheme.T0:Scheme.T2,
                new(1,Emit,Cell(2,2),.35,.55,10),new(2,Collect,Cell(10,6),0,End,.25,0,.4),
                new(3,Lose,Cell(6,9),0,End,.035));
            var dust=new InventoryPlan("Dust",grid,swap?Scheme.T2:Scheme.T0,
                new(1,Pickup,Cell(4,2),2,16,.75,9),new(2,Collect,Cell(15,6),0,End,.24,0,20));
            double[] seed=new double[N];seed[cavity]=.5;
            Inventory Make(InventoryPlan plan)=>new(plan,seed);
            var s=Make(smoke);var d=Make(dust);
            var rs=Make(smoke);var rd=Make(dust);
            var held=s.Publish();
            // Complete each single-owner run before advancing either combined pair.
            Inventory.Snapshot[] Alone(InventoryPlan p)
            {
                var one=Make(p);
                var states=new Inventory.Snapshot[End+1];states[0]=one.Publish();
                for(int t=0;t<End;t++)
                {
                    one.Advance(t,t+1,t<Turn?forward:reverse);states[t+1]=one.Publish();
                }
                return states;
            }
            var single=Alone(smoke);var mineral=Alone(dust);
            void Verify(Inventory q,Inventory reversed,Inventory.Snapshot alone)
            {
                Check(q.Values.SequenceEqual(alone.Values)&&q.Values.SequenceEqual(reversed.Values)&&
                    q.Stores.SequenceEqual(alone.Stores)&&q.Stores.SequenceEqual(reversed.Stores)&&
                    q.Values[cavity]==.5&&q.Budget==reversed.Budget);
                var b=q.Budget;
                double free=q.Values.ToArray().Sum()-.5;
                double error=Math.Max(Math.Abs(free-b.Released+b.Removed),
                    Math.Abs(free+q.Stores.ToArray().Sum()-(q.Plan==dust?9:0)-b.Added+b.Lost));
                peakError=Math.Max(error,peakError);
                Check(error<1e-9);
                for(int i=0;i<N;i++)if(!grid.Air(i))Check(q.Values[i]==0);
            }
            for(int t=0;t<=End;t++)
            {
                Verify(s,rs,single[t]);Verify(d,rd,mineral[t]);
                if(!swap)
                {
                    double downstream=d.Values[(9*Z)..].ToArray().Sum()-.5+d.Stores[1];
                    Check(Math.Abs(east-west-downstream)<1e-9);
                }
                if(!swap&&output!=null)frames.Add(new{t,smoke=Capture(s),dust=Capture(d),
                    singleSmoke=single[t].AirMass,singleDust=mineral[t].AirMass,east,west});
                if(t==End)break;
                bool back=t>=Turn;
                var motion=back?reverse:forward;
                // Dust T0 only. No endpoint acts on either side of x=9 m.
                // One square metre per face, one second. Both signs measured before transport.
                if(!swap)
                {
                    east+=.75*d.Values[Cell(8,back?9:6)];
                    west+=.75*d.Values[Cell(9,back?6:9)];
                }
                s.Advance(t,t+1,motion);d.Advance(t,t+1,motion);
                rd.Advance(t,t+1,motion);rs.Advance(t,t+1,motion);
                // Read-heavy consumer. The forward pair has no probes during the swapped run.
                var probe=rs.Publish();
                for(int k=0;k<512;k++)Check(probe.Read(1,k%Z)==rs.Values[Z+k%Z]);
            }
            Check(held.Time==0&&held.Read(2,2)==0&&s.Stores[1]==.4&&d.Stores[0]==0&&d.Stores[1]>0);
            if(!swap)
            {
                Check(east>0&&west>0);
                Console.WriteLine($"Smoke air {s.AirMass:R} g, captured {s.Stores[1]:R}, lost {s.Budget.Lost:R}. Dust air {d.AirMass:R}, ground {d.Stores[0]}, deposited {d.Stores[1]:R} g");
                Console.WriteLine($"Dust cross x=9 m east {east:R}, west {west:R}, net {east-west:R}, gross {east+west:R} g");
            }
        }
        if(output!=null)File.WriteAllText(output,JsonSerializer.Serialize(new{X,Z,Turn,path,
            solids=Enumerable.Range(0,N).Where(i=>!grid.Air(i)),frames}));
        Console.WriteLine($"PASS alone, combined, reversed owners and swapped schemes. Peak component residual {peakError:R} g");
    }
}
