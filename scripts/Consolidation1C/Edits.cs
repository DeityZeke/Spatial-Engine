using ChunkLab;
namespace Baseline;
static partial class Program
{
    static void Edits()
    {
        foreach(var m in All.Concat(["T1","T2"]))
        {
            bool dup=m is "A3" or "C0" or "C2";
            Timed("roots256",m,"build",1,()=>Roots(m,256).Read().Revision,dup);
            var reader=Roots(m,256);
            Add("roots256",m,"acquire",1,()=>reader.Read().Revision);
            GridPoint p=new(1,0,0);
            if(m!="A4")foreach(bool publish in new[]{false,true})
            {
                var phase=Roots(m,256);
                bool bit=false;
                void Stage()=>phase.Set(p,(bit=!bit)?Occupied:Empty);
                if(publish)Add("roots256",m,"publish",1,()=>phase.Read(true).Revision,Stage);
                else Add("roots256",m,"stage",1,()=>{Stage();return bit?1:0;},()=>phase.Read(true));
            }
            foreach(int held in Holds)
            {
                if(m=="A4"&&held>0)continue;
                var s=Roots(m,256);
                var ring=new Observation[held];
                bool bit=false;int head=0;
                long Cycle(){
                    if(held!=0)ring[head++%held]=s.Read();
                    s.Set(p,(bit=!bit)?Occupied:Empty);return s.Read(true).Revision;
                }
                var old=s.Read();Cycle();
                Check(s.Read().GetCell(p)==Occupied&&(m=="A4"||old.GetCell(p)==Empty),"visible");
                Timed("held"+held,m,"single",1,Cycle,dup&&held is 0 or 8);
            }
            foreach(string op in new[]{"brick","multi","bucket","spread","repeat","cancel","stream","boundary","insert"})
            {
                var s=Roots(m,256);
                bool bit=false;
                var positions=op=="bucket"?Enumerable.Range(0,65536).Where(i=>ChunkView.Bucket(new(i,0,0))==0)
                    .Take(64).Select(i=>new GridPoint(16*i,3,1)).ToArray():
                    Enumerable.Range(0,op is "insert" or "boundary"?1:64).Select(i=>op switch{
                        "repeat" or "cancel"=>p,"brick"=>new GridPoint(i%4,i/4%4,4+i/16),
                        "multi"=>Cell(i*61+1),"stream" or "boundary"=>new(8192+i*16,0,0),
                        "insert"=>new(128*16,32,0),_=>new(i*16,3,1)}).ToArray();
                long Batch(){
                    bit=!bit;
                    for(int i=0;i<positions.Length;i++)
                        s.Set(positions[i],(op=="cancel"?i%2==0:op=="repeat"?(i%2==1)==bit:bit)?Occupied:Empty);
                    return s.Read(true).Revision;
                }
                Batch();SnapshotWork(s,m,op+"+");Batch();SnapshotWork(s,m,op+"-");
                Check(positions.All(q=>s.Read().GetCell(q)==Empty),m+op);
                Timed("roots256",m,op,1,Batch,dup);
            }
            if(m is "A3" or "C0" or "C1" or "C2")
            {
                bool bit=false;
                var whole=new Owner(m);
                Timed("full",m,"replace",1,()=>{
                    bit=!bit;
                    for(int i=0;i<4096;i++)whole.Set(Cell(i),bit?Occupied:Empty);
                    return whole.Read(true).Revision;
                },dup);
            }
        }
        foreach(var m in new[]{"C0","C1","C2","Hysteresis"})
        foreach(int n in new[]{1,128,254,255,256,3840,4095})
        {
            var s=Load(m,Enumerable.Repeat(Occupied,n).ToArray());
            bool bit=false;
            long Step(){s.Set(Cell(n),(bit=!bit)?Occupied:Empty);return s.Read(true).Revision;}
            Step();SnapshotWork(s,m,"n"+n+"+");Step();SnapshotWork(s,m,"n"+n+"-");
            Timed("n"+n,m,"oscillate",1,Step,m=="C2");
            if(n!=255)continue;
            foreach(bool up in new[]{false,true})
            {
                var phase=Load(m,Enumerable.Repeat(Occupied,n).ToArray());
                void Change(bool add){phase.Set(Cell(n),add?Occupied:Empty);phase.Read(true);}
                Add("n255",m,up?"promote":"demote",1,()=>{Change(up);return phase.Read().Revision;},()=>Change(!up));
            }
        }
    }
    static void SnapshotWork(Owner s,string m,string op)
    {
        if(s.Custom is {} w) Log(new{kind="copy",m,op,w.Changed,w.Copied,w.Promotions,w.Demotions,w.CopiedPayload,w.FrozenPayload,w.Rescans});
        if(s.Fixed is {} f) Log(new{kind="copy",m,op,f.ChangedChunks,f.CopiedEntries});
    }
}
