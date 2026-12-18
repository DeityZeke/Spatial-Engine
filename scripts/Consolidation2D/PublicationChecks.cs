namespace Baseline;

static partial class Program
{
    static Plume Stationary(Publication policy,bool changing)
    {
        var f=new Plume(new(8,4)){Transport=false,Publishing=policy,Decay=changing?.1:0};
        for(int z=0;z<32;z+=4)for(int y=0;y<32;y+=4)for(int x=0;x<32;x+=4)
            f.Seed(new(x,y,z),.01);
        f.Set(1,default,1);
        return f;
    }
    static long Bits(double v)=>BitConverter.DoubleToInt64Bits(v);
    static void Publish()
    {
        foreach(var policy in Enum.GetValues<Publication>())
        {
            foreach(bool changing in new[]{false,true})
            {
                string scene=changing?"all":"one";
                Trial(scene,policy.ToString(),"replay",()=>
                {
                    var f=Stationary(policy,changing);
                    double sum=0;
                    for(int j=0;j<12;j++)
                    {
                        f.Step();
                        sum+=f.Publish().Read(default)!.Value;
                    }
                    return Bits(sum);
                });
            }
            foreach(int stride in new[]{0,1,4})
            {
                Trial("moving",policy+"P"+stride,"replay",()=>
                {
                    var f=Local(sharing:policy);
                    for(int j=1;j<=16;j++)
                    {
                        if(j==6)f.Set(1,Origin.Move(0,5),2);
                        f.Step();
                        if(stride!=0&&j%stride==0)for(int r=0;r<4;r++)sink^=Bits(f.Publish().Read(Origin)!.Value);
                    }
                    return f.Transfers;
                });
            }
            var g=Stationary(policy,false);
            var v=g.Publish();
            Trial("repeat",policy.ToString(),"acquire",()=>g.Publish().Values);
            Trial("repeat",policy.ToString(),"copy",()=>g.Copy().Values);
            Trial("repeat",policy.ToString(),"export",()=>{var a=new double[32768];v.Export(default,32,a);return Bits(a[0]);});
        }
    }
    static long Heap()=>GC.GetTotalMemory(true);
    static void Memory()
    {
        foreach(var mode in Enum.GetValues<Connectivity>())
        {
            var owners=new SmokeField[5];
            _=Loaded(mode);
            long start=Heap();
            for(int i=0;i<owners.Length;i++)owners[i]=Loaded(mode);
            long heap=Heap();
            foreach(var f in owners)f.Bind(Discharge.Passive,Port);
            long pulse=Heap();
            Log(new{kind="contacts",mode=mode.ToString(),bytes=(heap-start)/5,after=(pulse-start)/5,owners[0].EdgeCapacityBytes});
            GC.KeepAlive(owners);
        }
        foreach(var mode in Enum.GetValues<Acquisition>())
        {
            var geo=Shells(256).Acquire();
            var owners=new Plume[16];
            long start=Heap();
            for(int i=0;i<owners.Length;i++)
            {
                var f=owners[i]=Local(geo,mode);
                for(int j=0;j<12;j++)f.Step();
            }
            long heap=Heap();
            Log(new{kind="acquisitionHeap",mode=mode.ToString(),bytes=(heap-start)/16,owners[0].Payload});
            GC.KeepAlive(owners);
        }
        foreach(var policy in Enum.GetValues<Publication>())
        foreach(int count in new[]{0,1,2,4,8})
        {
            var history=new Observation?[count];
            var answers=new double?[count];
            long start=Heap();
            var f=Stationary(policy,false);
            var owner=Heap();
            long traffic=0,shared=0,copy=0;int layouts=0;
            for(int i=0;i<9;i++)
            {
                f.Step();
                long a=Bytes();
                var v=f.Publish();
                traffic+=Bytes()-a;shared+=v.SharedValues;copy+=v.Values-v.SharedValues;
                if(v.ReusedLayout)layouts++;
                if(i<count){history[i]=v;answers[i]=v.Read(default);}
            }
            long held=Heap();
            for(int i=0;i<count;i++)Check(history[i]!.Read(default)==answers[i],"retention");
            long t=Now();Array.Clear(history);long release=Now()-t;
            long current=Heap();
            Log(new{kind="ownership",policy=policy.ToString(),count,traffic,shared,copy,layouts,
                owner=owner-start,combined=held-start,current=current-start,reclaimed=held-current,release});
            GC.KeepAlive(f);
        }
    }

    static void Paced()
    {
        foreach(var policy in Enum.GetValues<Publication>())
        {
            var f=Stationary(policy,false);
            long[] calls=new long[128];
            f.Step();f.Publish();
            var cpu=Host.TotalProcessorTime;
            int gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
            var pause=GC.GetTotalPauseDuration();
            long a=Bytes();
            for(int i=0;i<128;i++)
            {
                long t=Now();
                f.Step();
                sink^=Bits(f.Publish().Read(default)!.Value);
                calls[i]=Now()-t;
            }
            long allocation=Bytes()-a;
            Log(new{kind="sustained",key=policy.ToString(),cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                calls,allocation,pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=Loh(),
                g0=GC.CollectionCount(0)-gc0,g1=GC.CollectionCount(1)-gc1,g2=GC.CollectionCount(2)-gc2});
        }
        var w=Shells(256);
        var air=w.Acquire();
        w.Set(new(5,1,4),N.PointOccupancy.Occupied);var closed=w.Publish();
        long begin=Now();
        Plume? live=null;
        for(int i=0;i<128;i++)
        {
            long due=begin+i*Stopwatch.Frequency/40;
            while(Now()<due)Thread.Sleep(1);
            long t=Now();
            if(i%16==0)live=Local(air,Acquisition.Neighborhood,Execution.Mask,Publication.Pages);
            int j=i%16;
            if(j==8)live!.Replace(closed);
            if(j==12)live!.Replace(air);
            long edit=Now();live!.Step();long step=Now();
            var v=live.Publish();long pub=Now();var sample=v.Read(Origin);long read=Now();
            for(int k=0;k<32;k++)sink^=Bits(live.Publish().Read(Origin)!.Value);
            long done=Now();
            Log(new{kind="paced",i,late=t-due,edit=edit-t,step=step-edit,pub=pub-step,read=read-pub,repeat=done-read,total=done-t,sample});
        }
    }
}
