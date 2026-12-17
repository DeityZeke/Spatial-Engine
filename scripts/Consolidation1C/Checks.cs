using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly int[] Counts=new[]{0,1,2,4,8,16,32,64,128,192,252,255,256,257,384,512,1024,2048,3072,
        3840,4032,4095,4096}.SelectMany(n=>new[]{n,4096-n}).Distinct().Order().ToArray();

    // Independent reference intersects individual occupied / unknown unit boxes.
    static BrickRayResult Oracle(Dictionary<GridPoint,PointOccupancy> map,VoxelRay ray)
    {
        WorldVoxelHit? nearest=null;
        double gap=double.PositiveInfinity;
        foreach(var (p,state) in map)
        {
            if(state==Empty)continue;
            double t0=0,t1=ray.MaxParameter;
            bool Axis(double o,double d,long lo)
            {
                if(d==0)return o>=lo&&o<lo+1;
                double a=(lo-o)/d,b=(lo+1-o)/d;
                t0=Math.Max(t0,d>0?a:b);
                t1=Math.Min(t1,d>0?b:a);
                return t0<t1;
            }
            var o=ray.Origin;var v=ray.Direction;
            if(!Axis(o.X,v.X,p.X)||!Axis(o.Y,v.Y,p.Y)||!Axis(o.Z,v.Z,p.Z))continue;
            if(state==Nonresident)gap=Math.Min(t0,gap);
            else if(!nearest.HasValue||nearest.Value.Interval.Enter>t0)nearest=new(p,new(t0,t1));
        }
        if(gap<(nearest?.Interval.Enter??double.PositiveInfinity))return new(RayProof.Unresolved,QueryStop.Nonresident,nearest);
        return nearest.HasValue?new(RayProof.Hit,QueryStop.Complete,nearest):default;
    }
    static void Match(BrickRayResult actual,BrickRayResult expected,string label)
    {
        bool Close(double a,double b)=>Math.Abs(a-b)<=1e-10*Math.Max(1,Math.Abs(b));
        Check(actual.Proof==expected.Proof&&actual.Stop==expected.Stop&&actual.Candidate?.Cell==expected.Candidate?.Cell&&
            (expected.Candidate is not {} h || actual.Candidate is {} r&&Close(r.Interval.Enter,h.Interval.Enter)&&
            Close(r.Interval.Exit,h.Interval.Exit)),label+" "+actual+" expected "+expected);
    }
    static void Checks()
    {
        foreach(var policy in Enum.GetValues<EncodingPolicy>())
        foreach(var mode in Enum.GetValues<Travel>())
        {
            var w=new ChunkWriter(policy,mode);
            var random=new Random(71623);
            var keys=Enumerable.Range(0,4096).ToArray();
            var p=new GridPoint(-1,-1,-1);
            var origin=w.Acquire();
            w.Set(p,Occupied);w.Discard();
            Check(w.Publish()==origin,"discard");
            w.Set(p,Occupied);w.Set(p,Empty);
            Check(w.Publish().Revision==1&&!w.Acquire().Entries().Any(),"cancel");
            foreach(bool shuffle in new[]{false,true})
            {
                if(shuffle)random.Shuffle(keys);
                int n=0;
                foreach(int next in Counts.Concat(Counts.Reverse()))
                {
                    var before=w.Acquire();
                    for(int j=Math.Min(n,next);j<Math.Max(n,next);j++)w.Set(Cell(keys[j]),next>n?Occupied:Empty);
                    Check(before==w.Acquire(),"pending leaked");
                    var after=w.Publish();
                    for(int j=0;j<4096;j++)
                    {
                        var q=Cell(keys[j]);
                        Check(before.GetCell(q)==(j<n?Occupied:Empty)&&after.GetCell(q)==(j<next?Occupied:Empty),"retained");
                    }
                    var b=after.Find(default);
                    Check(b.Count==next,"count");
                    if(policy!=EncodingPolicy.Hysteresis)
                        Check(b.Dense==(next>0&&next<4096&&(policy==EncodingPolicy.C0||next>=256&&(policy==EncodingPolicy.C1||next<=3840))),"threshold");
                    n=next;
                }
            }
            var truth=new Dictionary<GridPoint,PointOccupancy>();
            for(int batch=0;batch<40;batch++)
            {
                var before=w.Acquire();
                var old=new Dictionary<GridPoint,PointOccupancy>(truth);
                for(int j=0;j<64;j++)
                {
                    var q=new GridPoint(random.Next(-24,24),random.Next(-10,11),random.Next(-16,17));
                    truth[q]=random.Next(4) switch{0=>Nonresident,1=>Empty,_=>Occupied};
                    w.Set(q,truth[q]);
                }
                var after=w.Publish();
                foreach(var (q,x) in truth)Check(before.GetCell(q)==old.GetValueOrDefault(q,Empty)&&after.GetCell(q)==x,"random history");
                for(int j=0;j<20;j++)
                {
                    var o=new DomainPoint(random.Next(-25,26),random.Next(-10,11),random.Next(-16,17));
                    DomainPoint d=j switch{0=>new(1,1,1),1=>new(-1,-1,0),2=>new(-1,0,0),3=>new(.001,1,0),
                        4=>new(0,-1,0),5=>new(0,0,1),6=>new(1,0,0),7=>new(0,0,-1),8=>new(0,1,0),
                        _=>new(random.NextDouble()-.5,random.NextDouble()-.5,random.NextDouble()-.5)};
                    var ray=new VoxelRay(o,d,128);
                    var expected=Oracle(truth,ray);
                    Match(after.Cast(Bounds,ray),expected,ray.ToString());
                    Match(before.Cast(Bounds,ray),Oracle(old,ray),"old");
                    var any=after.Cast(Bounds,ray,RayQuery.Any);
                    Check(any.Proof==(expected.Candidate!=null?RayProof.Hit:expected.Proof),"any");
                }
            }
            var test=new ChunkWriter(policy,mode);
            test.Set(new(-1,0,0),Nonresident);test.Set(new(1048576,0,0),Occupied);
            var longRay=new VoxelRay(new(-2,.5,.5),new(1,0,0),1048579);
            var snap=test.Publish();
            var hit=snap.Cast(Bounds,longRay);
            Check(hit.Proof==RayProof.Unresolved&&hit.Candidate?.Interval.Enter==1048578,"long gap");
            Check(snap.Cast(Bounds,longRay,budget:0).Stop==QueryStop.WorkBudget,"limit");
            Check(snap.Cast(Bounds,longRay,budget:mode==Travel.Coarse?4:3).EarlierGap==QueryStop.Nonresident,"prior gap");
            test.Set(new(-1,0,0),Empty);
            var clean=test.Publish();
            Check(clean.Cast(Bounds,longRay).Proof==RayProof.Hit&&snap.Cast(Bounds,longRay)==hit,"clear gap");
            test.Set(new(1048576,0,0),Empty);
            Check(test.Publish().Cast(Bounds,longRay).Proof==RayProof.Miss,"retire");
            Log(new{kind="pass",policy=policy.ToString(),mode=mode.ToString(),randomBatches=40,rays=800,counts=Counts});
        }
    }
}
