global using Detail;
global using static Detail.Space;
global using static SpatialLab.PointOccupancy;
namespace Baseline;
static partial class Program
{
    static readonly Policy[] All=Enum.GetValues<Policy>();
    static readonly int[] Sweep=[0,1,2,3,4,8,12,16,24,31,32,33,40,48,56,60,63,64];
    static readonly GridBounds World=new(new(-2097152,-32,-32),new(2097152,32,32));
    static GridPoint Pos(int i)=>new(i%4*256,i/4%4*256,i/16*256);
    static GridPoint Plane(int i)=>new(i%64*256,0,i/64*256);
    static void Timed(string s,string m,string op,Func<long> fn,int n=1,Action? reset=null){
        Add(s,m,op,n,fn,reset);Add(s,m+"-dup",op,n,fn,reset);
    }
    static void Register(string id){
        switch(id){
            case "checks":Verify();break;
            case "ordinary":OrdinaryReads(false);break;
            case "optional":OrdinaryReads(true);break;
            case "local":LocalReads();break;
            case "detail":DetailReads(false);break;
            case "scale":DetailReads(true);break;
            case "edits":Edits();break;
            case "build":Build();break;
            case "ownership":Ownership();break;
            case "lifetime":Lifetime();break;
            case "construction":Construction();break;
            case "extent":Extent();break;
            case "rays":Travel(false);break;
            case "distance":Travel(true);break;
            case "play":Play();break;
            case "material":Material();break;
            default:throw new ArgumentException(id);
        }
    }

    // Independently expanded binary octree, eight physical siblings at every split.
    sealed class Node(PointOccupancy value){
        Node[]? children;
        PointOccupancy state=value;
        static int Oct(GridPoint p,int h)=>(p.X>=h?1:0)|(p.Y>=h?2:0)|(p.Z>=h?4:0);
        static GridPoint Offset(GridPoint p,int h)=>new(p.X%h,p.Y%h,p.Z%h);
        public void Paint(GridPoint p,int n,PointOccupancy v,int size=1024){
            if(n==size){children=null;state=v;return;}
            children??=Enumerable.Range(0,8).Select(i=>new Node(state)).ToArray();
            int h=size/2;
            children[Oct(p,h)].Paint(Offset(p,h),n,v,h);
        }
        public PointOccupancy Read(GridPoint p,int size=1024)=>children==null?state:children[Oct(p,size/2)].Read(Offset(p,size/2),size/2);
        public Volume Sum(int size=1024){
            if(children==null)return Volume.Of(state,(long)size*size*size);
            Volume s=default;foreach(var c in children)s+=c.Sum(size/2);return s;
        }
    }
    static void Verify(){
        int groups=0;
        foreach(var policy in All){
            var w=new Writer(policy);
            var tree=new Node(Empty);
            var rng=new Random(71623);
            var ring=new Queue<(View v,Volume sum)>();
            for(int i=0;i<192;i++){
                int d=rng.Next(4,15);
                var p=Align(new(rng.Next(1024),rng.Next(1024),rng.Next(1024)),d);
                var value=(PointOccupancy)rng.Next(3);
                var old=w.Acquire();
                w.Replace(p,d,value);tree.Paint(p,Edge(d),value);
                Check(w.Acquire()==old,"staged");
                var v=w.Publish();var sum=tree.Sum();
                Check(v.Measure(default,4)==sum&&v.Measure(default,0).Solid==sum.Solid&&v.Measure(default,0).Unknown==sum.Unknown,"sum "+i);
                ring.Enqueue((v,sum));if(ring.Count>8)ring.Dequeue();
                foreach(var saved in ring)Check(saved.v.Measure(default,4)==saved.sum,"history");
                for(int j=0;j<16;j++){
                    var q=j==0?p:new(rng.Next(1024),rng.Next(1024),rng.Next(1024));
                    Check(v.Point(q)==tree.Read(q)&&v.Resolve(q).Read(q)==tree.Read(q),"recursive");
                }
                groups++;
            }
            for(int d=0;d<=14;d++){
                GridPoint p=new(-Edge(d),0,0);
                w.Replace(default,0,Empty);w.Replace(p,d,Occupied);var v=w.Publish();
                Check(v.Measure(p,d).Kind==RegionOccupancy.Full&&v.Point(new(-1,0,0))==Occupied&&v.Point(default)==Empty,"negative");
                w.Replace(new(-16384,0,0),0,Empty);w.Publish();
            }
            foreach(bool invert in new[]{false,true}){
                var basis=invert?Occupied:Empty;
                // Across publications an explicit parent may survive until the last child restores inheritance.
                w.Set(default,basis);w.Publish();
                for(int step=0;step<128;step++){
                    int n=step<64?step+1:127-step;
                    w.Replace(Pos(step<64?step:n),6,step<64?(invert?Empty:Occupied):basis);
                    var snapshot=w.Publish();
                    ulong bits=n==64?ulong.MaxValue:(1UL<<n)-1;
                    Check(snapshot.ReadMask(default,6)==new Mask(invert?~bits:bits,0,0),"incremental "+policy+" "+step);
                    if(n is 0 or 64)Check(!snapshot.Refined,"incremental collapse");
                }
                foreach(int n in Sweep.Concat(Sweep.Reverse())){
                    w.Set(default,basis);
                    for(int i=0;i<n;i++)w.Replace(Pos(i),6,invert?Empty:Occupied);
                    var v=w.Publish();var word=v.ReadMask(default,6);
                    ulong expected=n==64?ulong.MaxValue:(1UL<<n)-1;
                    Check(word==new Mask(invert?~expected:expected,0,0),"mask "+policy+" "+n+" "+word);
                    if(n is 0 or 64)Check(!v.Refined,"collapse");
                }
            }
            for(int d=6;d<=14;d++){
                w.Set(default,Empty);
                for(int j=0;j<64;j+=2)w.Replace(Shift(Pos(j),d-6),d,Occupied);
                Check(w.Publish().ReadMask(default,d).Solid==0x5555555555555555UL,"depth "+d);
            }
            w.Set(default,Nonresident);w.Replace(default,5,Occupied);w.Replace(default,6,Empty);
            w.Replace(default,14,Occupied);var held=w.Publish();
            var local=held.Resolve(default);
            w.Restore(default,6);
            Check(w.Publish().Point(new(1,0,0))==Occupied,"restore");
            w.Set(default,Empty);w.Set(default,Occupied);w.Discard();Check(w.Publish().Point(default)==Occupied,"discard");
            w.Replace(default,0,Empty);w.Replace(default,14,Nonresident);w.Replace(default,14,Empty);
            var now=w.Publish();
            Check(!now.Refined&&now.Point(default)==Empty&&local.Read(default)==Occupied&&held.Point(new(1,0,0))==Empty,"delete");
            w.Replace(new(-1,0,0),14,Occupied);w.Set(default,Nonresident);
            var cross=w.Publish().ReadMask(new(-1,0,0),14);
            Check((cross.Solid&1)==1&&(cross.Gap&2)==2,"cross");
            w.Replace(new(1L<<40,0,0),14,Occupied);
            Check(w.Publish().Point(new(1L<<40,0,0))==Occupied,"distant");
        }
        Log(new{kind="proofs",groups});
        RayChecks();
    }
}
