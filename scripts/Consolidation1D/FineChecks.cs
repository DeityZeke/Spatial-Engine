using Micro;
namespace Baseline;
static partial class Program
{
    static CellAddress At(GridPoint p,int depth)=>Addressing.Grid.ResolveFinest(p,depth);
    static int[] Values(int mask)=>Enumerable.Range(0,64).Select(i=>
        20+((mask&4)!=0?i%4:0)+((mask&2)!=0?i&12:0)+((mask&1)!=0?i&48:0)).ToArray();

    static void FineChecks()
    {
        for(int mask=0;mask<8;mask++)
        foreach(var packing in Enum.GetValues<ScalarPacking>()){
            var a=Values(mask);
            var w=new ScalarWriter(default,256,a,packing);
            var old=w.Acquire();
            Check(ScalarView.Detect(a)==mask&&Enumerable.Range(0,64).All(i=>old.Get(i)==a[i]),"axes");
            w.Set(0,-100);
            var v=w.Publish();
            Check(old.Get(0)==20&&v.Axes==7&&v.Get(0)==-100,"promote");
            w.Set(0,20);Check(w.Publish().Axes==old.Axes,"condense");
        }
        foreach(int origin in new[]{0,-8192,12288,-4096}){
            var w=new Writer();
            GridPoint Offset(int x,int y,int z)=>new(origin+x,y,z);
            var p=Offset(0,0,0);
            // Eight logical 4 m cells, including rooms straddling a signed region boundary.
            foreach(var q in Cube(default,2))w.Replace(At(Offset((int)q.X*4096,(int)q.Y*4096,(int)q.Z*4096),2),Occupied);
            var full=w.Publish();
            void Door(PointOccupancy state){
                w.Replace(At(p,4),state);w.Replace(At(Offset(0,1024,0),4),state);
            }
            for(int i=0;i<4;i++){Door(Empty);Check(w.Publish().At(p).Value==Empty,"open");Door(Occupied);w.Publish();}
            Door(Empty);
            w.Replace(At(Offset(0,1024,2048),6),Empty);
            w.Replace(At(Offset(0,2048,3072),6),Empty);
            for(int y=0;y<8;y++)w.Replace(At(Offset(0,y*256,0),6),Occupied);
            w.Replace(At(Offset(768,768,768),14),Occupied);
            var changed=w.Publish();
            Check(changed.At(Offset(768,768,768)).Value==Occupied&&changed.At(Offset(769,768,768)).Value==Empty,"detail");
            Check(changed.At(Offset(0,1024,2048)).Value==Empty&&full.At(p).Value==Occupied,"window");
            foreach(var q in Cube(default,2).Skip(1))
                Check(changed.Logical(At(Offset((int)q.X*4096,(int)q.Y*4096,(int)q.Z*4096),2)).Occupancy==RegionOccupancy.Full,"unaffected");
            Log(new{kind="room",origin,initial=full.Measure(),changed=changed.Measure(),w.Last});
            w.Replace(At(Offset(0,1024,2048),6),Occupied);
            Check(w.Publish().At(Offset(0,2048,3072)).Value==Empty,"one window");
            w.Replace(At(p,2),Occupied);
            Check(w.Publish().Measure()==full.Measure()&&changed.At(Offset(769,768,768)).Value==Empty,"restore");
        }
        var writer=new Writer();
        GridPoint[] points=[default,new(1,0,0),new(16383,16383,16383)];
        foreach(var p in points)writer.Replace(At(p,14),Occupied);
        var detail=writer.Publish();
        for(int i=0;i<14;i++)Check(detail.Logical(At(default,i)).Occupancy==RegionOccupancy.Mixed,"virtual");
        Check(detail.Cast(Bounds,new(new(-1,.5,.5),new(1,0,0),5)).Stop==QueryStop.InspectionDepth,"unsupported ray");
        foreach(var p in points){
            writer.Replace(At(p,14),Empty);Check(writer.Publish().At(p).Value==Empty&&detail.At(p).Value==Occupied,"delete");
        }
        Check(writer.Acquire().Measure().Regions==0,"empty");
        foreach(var p in Cube(default,2))writer.Replace(At(p,14),Occupied);
        Check(writer.Publish().At(default).SourceDepth==13,"siblings");
        writer.FillRegion(default,Occupied);writer.Replace(At(default,9),Empty);
        var hole=writer.Publish();
        Check(hole.At(default).Value==Empty&&hole.At(new(64,0,0)).Value==Occupied,"hole");
        writer.Replace(At(default,9),Occupied);
        Check(writer.Publish().Measure().FineRecords==0,"hole restored");
        var rng=new Random(71623);
        var truth=new PointOccupancy[4096];Array.Fill(truth,Occupied);
        for(int trial=0;trial<256;trial++){
            int edge=1<<rng.Next(5);
            GridPoint tick=new(rng.Next(16)&-edge,rng.Next(16)&-edge,rng.Next(16)&-edge);
            var state=(PointOccupancy)rng.Next(3);
            writer.Replace(At(tick,14-BitOperations.Log2((uint)edge)),state);
            foreach(var q in Cube(tick,edge))truth[q.X+16*q.Y+256*q.Z]=state;
            var v=writer.Publish();
            for(int i=0;i<4096;i++)Check(v.At(Cell(i)).Value==truth[i],"random fine");
            var cls=truth.Contains(Nonresident)?RegionOccupancy.Unresolved:truth.All(t=>t==Occupied)?RegionOccupancy.Full:
                truth.All(t=>t==Empty)?RegionOccupancy.Empty:RegionOccupancy.Mixed;
            Check(v.Logical(At(default,10)).Occupancy==cls,"random class");
        }
        Log(new{kind="fine",random=256,depth=14,axes=8});
    }
}
