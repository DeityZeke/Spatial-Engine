using Tuned;
namespace Baseline;

static partial class Program
{
    static void FineJobs()
    {
        FineProofs();
        foreach(string layout in new[]{"plane","distributed","mm","scattered","object","window","partition","tunnel"})
        foreach(int count in new[]{0,1,2,4,8,16,32,64,128,256,512,1024,4096}){
            if(layout is not("plane" or "distributed")&&count is not(16 or 256 or 1024))continue;
            int depth=layout=="mm"?14:6;
            GridPoint Position(int i)=>layout switch{
                "distributed"=>new(i*16384,0,0),
                "mm"=>new(i%64,0,i/64),
                "scattered"=>new((i*37%64)*256,((i/64)*7%64)*256,(i*31%64)*256),
                "object"=>new((i%16)*512,(i/16%16)*512,(i/256)*512),
                "window"=>new(0,(i%32+8)*256,(i/32+8)*256),
                "partition"=>new((i%64)*256,(i/64)*256,0),
                "tunnel"=>new((i%64)*256,(i/64%8)*256,(i/512)*1280),
                _=>new(i%64*256,0,i/64*256)
            };
            bool hole=layout=="window";
            var state=hole?Empty:Occupied;
            var restore=hole?Occupied:Empty;
            var points=Enumerable.Range(0,count).Select(Position).ToArray();
            var w=new Writer();
            if(hole)w.FillRegion(default,Occupied);
            var t0=Now();long start=Bytes();
            foreach(var p in points)w.Replace(At(p,depth),state);
            var v=w.Publish();long build=Now()-t0,traffic=Bytes()-start;
            var storage=v.Measure();
            Check(storage.FineRecords==count&&points.All(p=>v.At(p).Value==state),"population "+layout+count);
            var q=Position(Math.Max(0,count-1));var a=At(q,depth);
            string scene=layout+count;
            var parent=At(default,0);
            long t=Now();var broad=v.Logical(parent);long elapsed=Now()-t;
            Check(broad.Occupancy==(count==0?RegionOccupancy.Empty:RegionOccupancy.Mixed),"parent "+scene);
            var expected=count==0?restore:state;
            Check(v.Logical(a).Occupancy==(expected==Occupied?RegionOccupancy.Full:RegionOccupancy.Empty),"fine class");
            Timed(scene,"Flat","sample",1,()=>(int)v.At(q).Value,true);
            Timed(scene,"Flat","match",1,()=>(int)v.Logical(a).Occupancy,true);
            if(count<=64||count==256)Timed(scene,"Flat","parent",1,()=>(int)v.Logical(parent).Occupancy,true);
            if(layout is "plane" or "mm"){
                // Read-only accelerator for the flat fixture, charged separately, no writer claims.
                var basis=v.Find(default);
                Dictionary<int,Tile> Group()=> (basis.Extra??[]).GroupBy(f=>Addressing.Index(new(f.X>>10,f.Y>>10,f.Z>>10)))
                    .ToDictionary(g=>g.Key,g=>basis with {Extra=g.ToArray()});
                long b=Bytes();var groups=Group();var indexBytes=Bytes()-b;
                PointOccupancy Read(GridPoint p){
                    var cell=new GridPoint(p.X>>10,p.Y>>10,p.Z>>10);
                    int id=Addressing.Index(cell);
                    if(!groups.TryGetValue(id,out var tile))return basis.Base(id);
                    foreach(var f in tile.Extra!)if(f.Contains((int)p.X,(int)p.Y,(int)p.Z))return f.State;
                    return tile.Base(id);
                }
                Check(points.Append(q).All(p=>Read(p)==v.At(p).Value),"flat group");
                Log(new{kind="group",scene,indexBytes,groups=groups.Count});
                Timed(scene,"Grouped","sample",1,()=>(int)Read(q),true);
                Timed(scene,"Grouped","index",1,()=>Group().Count,true);
            }
            bool present=count!=0;
            long Edit(){
                w.Replace(a,(present=!present)?state:restore);
                return w.Publish().Revision;
            }
            long firstBytes=Bytes();Edit();firstBytes=Bytes()-firstBytes;
            var changed=w.Acquire();var publication=w.Last;
            Edit();
            Check(v.At(q).Value==expected&&changed.At(q).Value!=expected&&w.Acquire().At(q).Value==expected,"fine held");
            Timed(scene,"Flat","edit",1,Edit,true);
            if(layout=="plane"&&count>0){
                Timed(scene,"Flat","insert",1,Edit,true,()=>{if(present)Edit();});
                Timed(scene,"Flat","remove",1,Edit,true,()=>{if(!present)Edit();});
            }
            // Clear a separate enclosing root without changing the registered workloads.
            var copy=new Writer();
            foreach(var p in points)if(p.X<16384)copy.Replace(At(p,depth),state);
            var last=copy.Publish();
            t=Now();copy.Direct(parent,Empty);var cleared=copy.PublishOne();long clear=Now()-t;
            Check(cleared.Measure().Regions==0,"condense");
            Log(new{kind="flat",scene,count,depth,storage,build,traffic,elapsed,publication,firstBytes,
                historical=last.Measure(),current=changed.Measure(),clear,cleared=cleared.Measure()});
        }
    }

    static void FineProofs()
    {
        var world=new GridBounds(new(-16,-16,-16),new(16,16,16));
        int rays=0;
        foreach(int sign in new[]{-1,1})
        foreach(string shape in new[]{"solid","hole","beside","nested","unknown","remote","wall"}){
            var w=new Writer();
            int x=sign<0?-1:0;
            var map=new Dictionary<GridPoint,PointOccupancy>();
            void Set(int i,int j,int k,int side,PointOccupancy state){
                w.Replace(At(new(x*1024+i*128,j*128,k*128),7-BitOperations.Log2((uint)side)),state);
                foreach(var p in Cube(new(x*8+i,j,k),side))map[p]=state;
            }
            if(shape is "hole" or "nested"){
                Set(0,0,0,8,Occupied);
                for(int i=0;i<8;i+=2)Set(i,2,2,2,Empty);
                if(shape=="nested")Set(3,2,2,1,Occupied);
            }else if(shape=="wall"){
                for(int j=0;j<8;j++)for(int k=0;k<8;k++)if(j!=2||k!=2)Set(5,j,k,1,Occupied);
            }else{
                Set(5,shape=="remote"?34:shape=="beside"?3:2,2,1,Occupied);
                if(shape=="unknown")Set(1,2,2,1,Nonresident);
            }
            var v=w.PublishLocal();
            VoxelRay[] set=[new(new(x-1,.25,.25),new(1,0,0),3),new(new(x+2,.25,.25),new(-1,0,0),3),
                new(new(x-1,0,.25),new(1,.125,0),3),new(new(x,0,0),new(1,1,1),1),
                new(new(x,.25,0),new(1,0,1),1),new(new(x+1,1,1),new(-1,-1,-1),1)];
            foreach(var ray in set){
                var o=ray.Origin;var d=ray.Direction;
                var truth=Oracle(map,new(new(o.X*8,o.Y*8,o.Z*8),new(d.X*8,d.Y*8,d.Z*8),ray.MaxParameter));
                var answer=v.FineCast(world,ray);
                Check(answer.Proof==truth.Proof&&answer.Stop==truth.Stop&&answer.Candidate?.Interval.Enter==truth.Candidate?.Interval.Enter,"fine ray "+shape);
                if(answer.Candidate is {} candidate){
                    var q=truth.Candidate!.Value.Cell;
                    Check(candidate.Cell==new GridPoint(q.X>>3,q.Y>>3,q.Z>>3)&&candidate.Interval.Exit>candidate.Interval.Enter,"ordinary support");
                }
                Check(v.FineCast(world,ray,0).Stop==QueryStop.WorkBudget,"zero");
                rays++;
            }
            var probe=set[0];
            if(shape=="hole"||shape=="beside"||shape=="wall")Check(v.FineCast(world,probe).Proof==RayProof.Miss,"through");
            if(shape=="solid")Check(v.FineCast(world,probe).Candidate?.Interval==new RayInterval(1.625,1.75),"interval");
            Check(v.FineCast(world,new(new(0,0,0),new(1,.3,0),4)).Stop==QueryStop.InspectionDepth,"fallback");
            if(sign>0)Timed(shape,"Local","fineRay",1,()=>(int)v.FineCast(world,probe).Proof,true);
        }
        var mm=new Writer();
        mm.Replace(At(new(1023,0,0),14),Occupied);
        var micro=mm.PublishLocal();
        var line=new VoxelRay(new(0,0,0),new(1,0,0),1);
        Check(micro.FineCast(world,line).Candidate?.Interval==new RayInterval(1023.0/1024,1)&&
            micro.FineCast(world,line,100).Stop==QueryStop.WorkBudget,"millimetre");
        Log(new{kind="fineProofs",rays});
    }
}
