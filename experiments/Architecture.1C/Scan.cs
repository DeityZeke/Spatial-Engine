// One diagnostic after cross-process instability in the shared, multi-lane Scan.
// Preselected cases only. No changes to the consumer or its acceptance rows.
internal static partial class Proof
{
    interface IScan
    {
        ulong Read(RoomPoint origin);
    }
    readonly struct OriginalScan(SpatialLab.Pilot.RoomHeat heat,OccupancyView view):IScan
    {
        public ulong Read(RoomPoint p)=>heat.Original(view,p);
    }
    readonly struct CopyScan(OccupancyView view):IScan
    {
        public ulong Read(RoomPoint p)=>Gather.Public(view,Origin(p)).Require();
    }
    readonly struct CompactScan(OccupancyView view):IScan
    {
        public ulong Read(RoomPoint p)=>Gather.Direct(view,Origin(p)).Require();
    }
    readonly struct PointScan(N.OccupancyView view):IScan
    {
        public ulong Read(RoomPoint p)=>Page.Points(view,Origin(p)).Require();
    }
    readonly struct NativeScan(N.OccupancyView view):IScan
    {
        public ulong Read(RoomPoint p)=>Page.Native(view,Origin(p)).Require();
    }
    readonly struct PreparedScan(Box box,Pair[] words):IScan
    {
        public ulong Read(RoomPoint p)=>words[box.Slot(Origin(p))].Require();
    }
    static long Scan<T>(Box box,T access) where T:struct,IScan
    {
        long sum=0;
        for(int i=0;i<box.Size;i++) sum=31*sum+(long)access.Read(box.At(i));
        return sum;
    }
    static List<Case> Separate()
    {
        List<Case> result=[];
        foreach(string name in new[]{"acquire8","random","empty"})
        {
            Box box=name=="random"?Box.Mixed:name=="empty"?Box.Medium:Box.Small;
            Edit[] edits=name=="acquire8"?[new(new(7,7,7)),new(new(1,1,1))]:box.Pattern(name);
            Writer Make(Lane l)
            {
                var w=new Writer(l,box);
                if(name=="acquire8"){w.Apply(edits[..1]);w.Publish();w.Apply(edits[1..]);}
                else w.Apply(edits);
                return w;
            }
            var c=Make(Lane.C).Publish().Core;
            var e=Make(Lane.E);
            var g=Make(Lane.G);
            var v=e.Publish().Next!;
            var original=Trial.New(Box.Small,new Writer(Lane.A,Box.Small).Publish());
            result.Add(new(name,"A",()=>Scan(box,new OriginalScan(original,c))));
            result.Add(new(name,"B",()=>Scan(box,new CopyScan(c))));
            result.Add(new(name,"C",()=>Scan(box,new CompactScan(c))));
            result.Add(new(name,"D",()=>Scan(box,new PointScan(v))));
            result.Add(new(name,"E",()=>Scan(box,new NativeScan(v))));
            if(name!="random")continue;
            g.Publish();
            foreach(int n in new[]{1,2,4,16})
            {
                result.Add(new("reuse"+n,"E",()=>{
                    var scan=new NativeScan(e.Publish().Next!);
                    long sum=0;
                    for(int i=0;i<n;i++)sum+=Scan(box,scan);
                    return sum;
                }));
                result.Add(new("reuse"+n,"G",()=>{
                    var scan=new PreparedScan(box,g.Publish().Words!);
                    long sum=0;
                    for(int i=0;i<n;i++)sum+=Scan(box,scan);
                    return sum;
                }));
            }
        }
        return result;
    }
}
