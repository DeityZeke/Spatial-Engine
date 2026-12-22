using Spatial.Next;
using static Spatial.Next.PointOccupancy;

// Specialization of the pinned hash for (x,0,0). Check against public census.
static int Partition(long x)
{
    unchecked
    {
        ulong v=(ulong)x*0x9E3779B185EBCA87UL;
        v^=v>>33;
        v*=0xFF51AFD7ED558CCDUL;
        return (int)(v^(v>>33))&255;
    }
}
Console.WriteLine("roots,distribution,mode,bucket,summarySlots,directoryB,change,copied,rescanned,partitions,oldB,newB");
foreach(int count in new[]{1,64,1024,4096})
foreach(string kind in new[]{"line","translated","concentrated"})
foreach(var mode in Enum.GetValues<Travel>())
{
    var w=new OccupancyWorld(mode);
    w.Set(default,Occupied);
    long key=kind=="translated"?1L<<44:0;
    for(int i=1;i<count;i++)
    {
        do key++;while(kind=="concentrated"&&Partition(key)!=0);
        w.Set(new(key*16,0,0),Occupied);
    }
    var prior=w.Publish();
    var stats=prior.Measure();
    int local=stats.Population[0];
    if(stats.Regions!=count||kind=="concentrated"&&local!=count)throw new Exception("layout");
    w.Set(new(1,0,0),Occupied);
    var changed=w.Publish();
    void Report(string action){
        var r=w.Last;
        if(r.Roots!=1||r.Partitions!=1||r.Copied!=local-(action=="remove"?1:0))throw new Exception("work");
        Console.WriteLine($"{count},{kind},{mode},{local},{stats.SummarySlots},{stats.DirectoryBytes},{action},{r.Copied},{r.Rescanned},{r.Partitions},{r.OldPayload},{r.NewPayload}");
    }
    Report("edit");
    w.Replace(default,16,Empty);
    var after=w.Publish();
    Report("remove");
    if(prior.GetCell(default)!=Occupied||prior.GetCell(new(1,0,0))!=Empty||
        changed.GetCell(new(1,0,0))!=Occupied||after.GetCell(default)!=Empty||after.Measure().Regions!=count-1)
        throw new Exception("history");
}
