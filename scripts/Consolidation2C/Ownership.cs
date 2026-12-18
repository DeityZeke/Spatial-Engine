namespace Baseline;

static partial class Program
{
    static SmokeField Restore(Stream stream)
    {
        var f=SmokeField.LoadStart(stream);
        for(int i=0;i<4;i++)Check(f.Remove(i),"source");
        return f;
    }
    static SmokeView? deep;
    static Plume Loaded(bool adaptive)
    {
        if(deep==null)
        {
            using var file=File.OpenRead("docs/evidence/sandbox.6b/C0-1024.br");
            deep=Restore(file).Publish();
        }
        var f=new Plume(new(8,4),adaptive:adaptive);
        foreach(var c in deep.Cells)
            if(c.Mass>0)f.Seed(new(c.P.X+16,c.P.Y,c.P.Z+16),c.Mass);
        return f;
    }

    static void Deep()
    {
        foreach(string key in new[]{"C0","C3"})
        {
            using var file=File.OpenRead($"docs/evidence/sandbox.6b/{key}-1024.br");
            var f=Restore(file);
            var v=f.Publish();
            double weighted=0;int depth=0;
            for(int y=31;y>=0;y--)
            {
                int n=0;
                for(int x=-16;x<16;x++)
                for(int z=-16;z<16;z++)
                {
                    v.Read(new(x,y,z),out var c);
                    if(c.Concentration>=.1)n++;
                    weighted+=c.Concentration/64*(y+.5)*.25;
                }
                if(depth==31-y&&n>=512)depth++;
            }
            Log(new{kind="deep",key,f.Seconds,v.Ledger,depth=depth*.25,centroid=weighted/v.Ledger.Current,
                f.Records,f.Links,slabs=v.Cells.ToArray().Count(c=>c.Slab)});
            f.Advance(.025);
            if(key!="C0")continue;
            var expected=f.Publish();
            var plume=Loaded(true);
            plume.Step();
            double max=0;
            foreach(var c in expected.Cells)
                max=Math.Max(max,Math.Abs(plume.Publish().Read(new(c.P.X+16,c.P.Y,c.P.Z+16))!.Value-c.Mass));
            Check(max<1e-10,"loaded");
            Log(new{kind="loaded",max,plume.Values,plume.Active,mass=Audit(plume)});
        }
    }
    static long Heap()=>GC.GetTotalMemory(true);
    static void Memory()
    {
        foreach(int lane in new[]{0,1,2})
        {
            var f=Room(lane,"walls");
            long a=Bytes();var v=f.Publish();long pub=Bytes()-a;
            var outside=v.Ventilation!;
            a=Bytes();double m=outside.Concentration(new(0,32,0));long read=Bytes()-a;
            a=Bytes();m+=outside.ExteriorMass[0];long export=Bytes()-a;
            a=Bytes();var g=Room(lane,"walls");long init=Bytes()-a;
            Log(new{kind="lazy",lane,pub,read,export,init,g.ExteriorCells,m});
        }
        foreach(string choice in new[]{"empty","single","wide","slab","full"})
        foreach(int e in new[]{4,8,16})
        foreach(bool adaptive in new[]{false,true})
        {
            if(e!=4&&choice!="single")continue;
            Plume Make()=>choice switch
            {
                "empty"=>new(new(65536,4),adaptive:adaptive),
                "slab"=>Layer(adaptive),"full"=>Loaded(adaptive),
                _=>Run(steps:choice=="wide"?24:12,edge:e,adaptive:adaptive)
            };
            _=Make().Publish();
            var owners=new Plume[12];
            long before=Heap(),start=Bytes();
            for(int i=0;i<owners.Length;i++)owners[i]=Make();
            long traffic=(Bytes()-start)/owners.Length,held=Heap();
            foreach(var plume in owners)plume.Publish();
            long views=Heap();
            var f=owners[0];
            Log(new{kind="ownership",choice,e,adaptive,traffic,heap=(held-before)/owners.Length,
                viewHeap=(views-held)/owners.Length,f.Values,f.Active,f.Slots,f.Blocks,f.Payload,f.Capacity,
                f.Inspections,f.Visits,f.Transfers,f.Crossings,f.Collapses});
            GC.KeepAlive(owners);
        }
        foreach(int count in new[]{0,1,2,4,8})
        {
            var f=Run(steps:4);
            var held=new Observation?[count];
            var masses=new double?[count];
            long tokens=0;
            for(int i=0;i<8;i++)
            {
                f.Step();
                var v=f.Publish();
                if(i<count){held[i]=v;masses[i]=v.Read(Origin);tokens+=v.Values;}
            }
            f.Step();Audit(f);
            long before=Heap();
            for(int i=0;i<count;i++)Check(held[i]!.Read(Origin)==masses[i],"isolation");
            long t=Now();Array.Clear(held);long release=Now()-t;
            long after=Heap();
            Log(new{kind="readers",count,tokens,release,reclaimed=before-after,current=f.Values});
            GC.KeepAlive(f);
        }
        foreach(int steps in new[]{1,10000,1000000})
        {
            var idle=new Plume(new(65536,4));
            idle.Step();var view=idle.Publish();
            long a=Bytes(),t=Now();
            for(int i=0;i<steps;i++)idle.Step();
            long ticks=Now()-t,bytes=Bytes()-a;
            Check(bytes==0&&ReferenceEquals(view,idle.Publish()),"idle cost");
            Log(new{kind="idle",steps,ticks,bytes,idle.Values,idle.Inspections,idle.Seconds});
        }
    }

    static void Paced()
    {
        var w=new N.OccupancyWorld();
        var air=w.Acquire();w.Replace(default,4,N.PointOccupancy.Occupied);var solid=w.Publish();
        var f=new Plume(new(256,4,air)){Provider=p=>new(.2,0,1.7)};
        Observation? old=null;
        long start=Now();
        for(int i=0;i<160;i++)
        {
            long deadline=start+i*Stopwatch.Frequency/40;
            while(Now()<deadline)Thread.Sleep(1);
            long a=Bytes(),t=Now();
            if(i%16==0){f.Replace(air);f.Set(1,new(2,1,2),1);}
            if(i%16==10)f.Remove(1);
            if(i%16==14)f.Replace(solid);
            long edit=Now();
            f.Step();long step=Now();
            var v=f.Publish();long pub=Now();
            var value=v.Read(new(2,1,2));long read=Now();
            for(int j=0;j<32;j++)sink^=Bits(v.Read(new(2,1,2))??0);
            long end=Now(),bytes=Bytes()-a;
            if(i%16==8)old=v;
            if(i%16==15)Check(f.Blocks==0&&old!.Read(new(2,1,2))>0,"cycle");
            Log(new{kind="paced",i,late=t-deadline,edit=edit-t,step=step-edit,pub=pub-step,read=read-pub,
                repeat=end-read,total=end-t,bytes,value,f.Blocks,f.Values,f.Starts,f.Stops,f.Inspections,
                age=f.Seconds-(i+1)*Plume.Dt});
        }
        Audit(f);
    }
}
