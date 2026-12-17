using ChunkLab;
using Tuned;
namespace Baseline;

static partial class Program
{
    static GridPoint[] Positions(string kind)
    {
        var random=new Random(71623);
        return Enumerable.Range(0,512).Select(i=>kind switch {
            "repeat"=>Cell(1234),"sequential"=>Cell(i),"near"=>Cell(1232+i%8),
            "moving"=>new GridPoint(i-256,3,3),
            "world"=>new GridPoint(random.Next(-256,256),random.Next(16),random.Next(16)),
            _=>Cell(random.Next(4096))
        }).ToArray();
    }
    static void Parts()
    {
        var map=Pattern("checker");
        var a=new Owner("C");
        var b=new Owner("L2");
        for(int i=-16;i<16;i++)
        for(int j=0;j<4096;j++)
            if(map[j]==Occupied){
                var p=Cell(j) with {X=16*i+(j&15)};
                a.Set(p,Occupied);b.Set(p,Occupied);
            }
        var c=a.Read(true).Path!;
        var l=b.Read(true).Chunks!;
        var tt=c.Table[0]!;
        int index=View.Search(tt,default);
        var tile=tt[index].Tile;
        var block=l.Find(default);
        var bits=(ulong[])tile.Data!;
        foreach(string scene in new[]{"checker","world","moving","near","repeat","sequential"}){
            var ps=Positions(scene);
            void Probe(string model,string op,Func<GridPoint,long> sample)
            {
                Timed(scene,model,op,ps.Length,()=>{
                    long n=0;foreach(var p in ps)n+=sample(p);return n;
                },true);
            }
            foreach(var p in ps)Check(c.GetCell(p)==l.GetCell(p)&&c.GetCell(p)==map[StorageFixture.Local(p)],"signed point");
            // Direct complete queries avoid the extra per-element probe call.
            Timed(scene,"C","point",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)c.GetCell(p);return n;},true);
            Timed(scene,"L2","point",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)l.GetCell(p);return n;},true);
            Probe("C","resolved",p=>(int)tile.Base(Addressing.Index(p)));
            Probe("L2","resolved",p=>(int)block.Point(Address.Encode(LocalOrder.Nested,p)));
            if(scene!="checker")continue;
            Probe("C","region",p=>Addressing.Region(p).X);
            Probe("L2","region",p=>ChunkView.Key(p).X);
            Probe("C","bucket",p=>Addressing.Bucket(p));
            Probe("L2","bucket",p=>ChunkView.Bucket(p));
            Probe("C","lookup",p=>c.Find(ChunkView.Key(p)).Count);
            Probe("L2","lookup",p=>l.Find(ChunkView.Key(p)).Count);
            Probe("C","address",p=>Addressing.Index(p));
            Probe("L2","address",p=>Address.Encode(LocalOrder.Nested,p));
            var records=tt.Select(e=>e.Tile).ToArray();
            Probe("C","copy",p=>{var t=records[index];return (int)t.Base(Addressing.Index(p));});
            Probe("C","ref",p=>{ref readonly var e=ref records[index];return (int)e.Base(Addressing.Index(p));});
            Probe("C","bits",p=>{int i=Addressing.Index(p);return (long)(bits[i>>6]>>i)&1;});
            foreach(var shape in new[]{"checker","mixed","brick64","spread64"}){
                var t=Load("C",Pattern(shape)).Read().Path!.Find(default);
                Log(new{kind="form",shape,t.Info});
                Probe(shape,"kind",p=>(int)t.Kind);
                Probe(shape,"gap",p=>(long)((t.Unknown?[Addressing.Index(p)>>6]??0)&1));
                Probe(shape,"extra",p=>t.Extra?.Length??0);
                Probe(shape,"base",p=>(int)t.Base(Addressing.Index(p)));
            }
        }
        foreach(string m in new[]{"C","L2"}){
            var owner=Roots(m,256);
            bool bit=false;
            Timed("sites256",m,"change",1,()=>{
                owner.Set(new(2,0,0),(bit=!bit)?Occupied:Empty);return owner.Read(true).Revision;
            },true);
            if(m=="C")foreach(var (name,f) in Roots(m,256).Path!.Phases(default))
                Timed("sites256",m,name,1,f,true);
        }
    }
}
