namespace Baseline;
static partial class Program
{
    static void Travel(bool distance){
        foreach(int d in distance?new[]{16,64,256,4096,65536}:new[]{16})
        foreach(string name in distance?new[]{"remote","cluster","return"}:
            new[]{"air","beside","tiny","opening","aligned","alternating","coarseFirst","fineFirst","cluster","levels","gap","late","signed","shallow","oblique","inside","unknown"}){
            var w=new Writer();var old=new Tuned.Writer();
            void Set(int x,PointOccupancy s){w.Set(new(x,0,0),s);old.Set(new(x,0,0),s);}
            void Fine(int x,int y,int depth,PointOccupancy s){
                var p=new GridPoint(x*1024,y,0);w.Replace(p,depth,s);old.Replace(Grid.ResolveFinest(p,depth),s);
            }
            int mid=d/2;
            if(name is "remote" or "beside")Fine(mid,768,14,Occupied);
            if(name=="tiny")Fine(mid,0,14,Occupied);
            if(name is "opening" or "aligned" or "alternating" or "levels" or "return"){
                for(int j=0;j<(name=="opening"?1:3);j++){
                    int x=mid+j*2;
                    Set(x,Occupied);
                    int depth=name=="levels"?6+j:6;
                    for(int a=0;a<1024;a+=Edge(depth)){
                        var p=new GridPoint(x*1024+a,name=="alternating"&&j==1?256:0,0);
                        w.Replace(p,depth,Empty);old.Replace(Grid.ResolveFinest(p,depth),Empty);
                    }
                }
            }
            if(name=="coarseFirst"){Set(1,Occupied);Fine(3,0,8,Occupied);}
            if(name=="fineFirst"){Set(4,Occupied);Fine(1,0,8,Occupied);}
            if(name=="cluster")for(int j=0;j<64;j+=2){
                var p=Space.Add(Pos(j),mid*1024,0,0);
                w.Replace(p,6,Occupied);old.Replace(Grid.ResolveFinest(p,6),Occupied);
            }
            if(name=="gap"){Fine(1,0,6,Nonresident);Set(4,Occupied);}
            if(name=="late"){Fine(3,0,6,Nonresident);Set(1,Occupied);}
            if(name is "inside" or "unknown")Fine(0,0,6,name=="inside"?Occupied:Nonresident);
            if(name is "signed" or "shallow" or "oblique")Fine(1,0,6,Occupied);
            var v=w.Publish();var c=old.Publish();
            var ray=new VoxelRay(new(name=="signed"?-8:0,1.0/2048,1.0/2048),
                new(1,name=="shallow"?1e-9:name=="oblique"?.117:0,name=="oblique"?.047:0),d);
            var cost=new Work();var a1=v.Cast(World,ray,counters:cost);
            var hit=v.Cast(World,ray);
            Check(hit.Proof==a1.Proof&&hit.Candidate==a1.Candidate,"trace mismatch");
            var scene=name+d;
            Log(new{kind="trace",scene,cost,hit});
            Timed(scene,"mixed","closest",()=> (int)v.Cast(World,ray).Proof);
            Timed(scene,"mixed","any",()=> (int)v.Cast(World,ray,RayQuery.Any).Proof);
            if(name is "air" or "remote" or "beside"){
                Check(hit.Proof==v.Base.Cast(World,ray).Proof,"base");
                Timed(scene,"G0","closest",()=> (int)v.Base.Cast(World,ray).Proof);
            }
            if(d<=64){
                int level=Math.Max(4,v.Entries().Select(e=>e.Depth).DefaultIfEmpty(4).Max());
                var wide=v.Cast(World,ray,uniform:level);
                Check(wide.Proof==hit.Proof&&Math.Abs(wide.Span.Enter-hit.Span.Enter)<1e-9,"uniform "+name);
                Timed(scene,"uniform","closest",()=> (int)v.Cast(World,ray,uniform:level).Proof);
                GridBounds box=new(new(-16,-16,-16),new(64,16,16));
                var exactRay=ray with{Origin=new(ray.Origin.X,0,0)};
                var test=c.FineCast(box,exactRay,1000000);
                if(name is "shallow" or "oblique"){
                    Check(test.Stop==QueryStop.InspectionDepth,"C limit");continue;
                }
                var match=v.Cast(box,exactRay);
                Check(test.Proof==match.Proof&&test.Candidate?.Cell==(match.Candidate is {} e?Cell(e.Tick):(GridPoint?)null),"C "+name);
                Timed(scene,"C","dyadic",()=> (int)c.FineCast(box,exactRay,1000000).Proof);
                Timed(scene,"mixed","dyadic",()=> (int)v.Cast(box,exactRay).Proof);
            }
        }
    }
    static void Extent(){
        Distributions();
        foreach(int n in new[]{256,4096,65536}){
            var w=Scene("remote",n);
            w.Replace(new(32768,0,0),6,Occupied);
            var v=w.Publish();
            foreach(int size in new[]{2097152,4194304}){
                var cost=new Work();var ray=new VoxelRay(new(0,.375,.375),new(1,0,0),65536);
                var hit=v.Cast(new(new(-size,-16,-16),new(size,16,16)),ray,counters:cost);
                Check(hit.Proof==RayProof.Miss,"extent");
                Log(new{kind="extent",n,size,cost,stats=v.Stats(),slots=v.Base.Measure().Slots});
            }
        }
        foreach(var mode in Enum.GetValues<Ordinary.Travel>()){
            var w=new Ordinary.Writer(true,mode:mode);
            w.Set(new(0,1,0),Occupied);w.Set(new(1048576,0,0),Occupied);
            var v=w.Publish();
            var ray=new VoxelRay(new(0,.5,.5),new(1,0,0),1048577);
            Check(v.Cast(World,ray).Candidate?.Cell.X==1048576,"million");
            var t=Now();for(int i=0;i<8;i++)sink+=(int)v.Cast(World,ray).Proof;
            Log(new{kind="million",mode=mode.ToString(),ticks=Now()-t,slots=v.Measure().SummarySlots});
        }
        var mixed=Scene("remote").Acquire();
        var work=new Work();var r=new VoxelRay(new(0,.5,.5),new(1,0,0),1048576);
        Check(mixed.Cast(World,r,counters:work).Proof==RayProof.Miss,"mixed million");
        Log(new{kind="millionMixed",work});
    }
}
