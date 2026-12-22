using Spatial.Next;
using System.Text.Json;
using static System.Diagnostics.Stopwatch;
using static Study;
using static Scene;
using static Spatial.Next.PointOccupancy;

static partial class Audit
{
    public static int Roots,Cells;
    static int groups,rejected,parents,skipped;
    static double distance;
    static List<string>? trace;
    static void Reset(){
        Roots=Cells=groups=rejected=parents=skipped=0;distance=0;
    }
    public static bool Visit(GridPoint g,RayInterval span,bool present){
        groups++;
        if(!present){rejected++;distance+=span.Exit-span.Enter;}
        trace?.Add((present?"G":"E")+g.X);
        return present;
    }
    public static bool Parent(GridPoint p,RayInterval span,bool skip){
        parents++;
        if(skip){skipped++;distance+=span.Exit-span.Enter;}
        trace?.Add((skip?"S":"P")+p.X);
        return skip;
    }
    static int Intersections(OccupancyView v,VoxelRay r,GridBounds box){
        if(v.Envelope is not {} e||!CellRayStepper.Clip(r,e,out var a)||!CellRayStepper.Clip(r,box,out var b))return 0;
        RayInterval span=new(Math.Max(a.Enter,b.Enter),Math.Min(a.Exit,b.Exit));
        if(span.Exit<=span.Enter)return 0;
        var stepper=new CellRayStepper(r,All,v.GroupShift+4,span);
        int n=0;
        while(stepper.MoveNext(out _,out _))n++;
        return n;
    }
    static void Traversal(string dir,string id){
        using var rays=new StreamWriter(dir+"/rays.csv");
        rays.WriteLine("policy,scene,length,budget,intersections,groups,rejects,parents,skips,skipCells,roots,cells,charged,proof,stop,gap,hitX,enter,exit,ns,bytes");
        using var widths=new StreamWriter(dir+"/widths.csv");
        widths.WriteLine("policy,layout,n,G,M,writerB,summaryB,buildB,buildNs,Dsteps,reuse,editB,editNs,historySummaryB");
        string[] modes=id switch{
            "Policy"=>["W4","W8","W16","W32","W64","W128","W256","Parent","Logical"],
            "S64Six"=>["Direct","Clip","Coarse"],_=>["Coarse"]
        };
        foreach(string mode in modes){
            foreach(var scene in new[]{"late","miss","gap","partial","early","near","outside","exterior","dense","tunnel","above","below","angled"}){
                foreach(int length in scene=="late"?new[]{1,4,16,64,256,1024,4096,16384}:new[]{16}){
                    var (world,r)=Corridor(mode,length,scene);
                    var v=world.Acquire();
                    if(scene=="above")r=Along(.5,16390,99);
                    if(scene=="below")r=Along(.5,16390,-.001);
                    if(scene=="angled")r=r with {Direction=new(1,.00001,0)};
                    int geometric=Intersections(v,r,All);
                    foreach(long limit in length==16?new long[]{0,1,2,4,8,32,64,65,66,67,68,80,81,82,83,128,256,1024,long.MaxValue}:new[]{long.MaxValue}){
                        Reset();
                        long a=A(),t=GetTimestamp();var h=v.Cast(All,r,budget:limit);
                        double ns=Delta(GetTimestamp(),t);long bytes=A()-a;
                        int charged=Roots+Cells+groups+(mode=="Parent"?parents:0);
                        Require(charged<=limit&&(h.Stop!=QueryStop.WorkBudget||charged==limit),"charged");
                        rays.WriteLine($"{mode},{scene},{length},{limit},{geometric},{groups},{rejected},{parents},{skipped},{distance*Math.Sqrt(1+r.Direction.Y*r.Direction.Y)},{Roots},{Cells},{charged},{h.Proof},{h.Stop},{h.EarlierGap},{h.Candidate?.Cell.X},{h.Candidate?.Interval.Enter},{h.Candidate?.Interval.Exit},{ns},{bytes}");
                    }
                }
            }
            if(id=="Policy")foreach(var shape in new[]{"line","sheet","offset","sparse","neighbors","shared","distant"}){
                var p=Input(shape,4096);
                var w=World(mode);
                long a=A(),t=GetTimestamp();
                w.SetCells(p,Occupied);var v=w.Publish();
                double build=Delta(GetTimestamp(),t);long bytes=A()-a;
                int s=v.GroupShift;
                var counts=p.GroupBy(k=>Floor(k,s+4)).ToDictionary(g=>g.Key,g=>g.Count());
                var held=new OccupancyView[32];
                int flips=0,reuse=0;
                double elapsed=0;long allocated=0;
                for(int i=0;i<256;i++){
                    held[i%32]=w.Acquire();
                    var key=p[i/2*31];var group=Floor(key,s+4);
                    bool change=counts[group]==1;
                    if(change)flips++;
                    a=A();t=GetTimestamp();
                    w.Set(key,i%2==0?Empty:Occupied);var view=w.Publish();
                    elapsed+=Delta(GetTimestamp(),t);allocated+=A()-a;
                    bool same=ReferenceEquals(view.Summary,held[i%32].Summary);
                    Require(same!=change,"width change");if(same)reuse++;
                }
                var summaries=new Dictionary<object,long>(ReferenceEqualityComparer.Instance);
                foreach(var snap in held)AddSummary(snap,summaries);
                AddSummary(w.Acquire(),summaries);
                widths.WriteLine($"{mode},{shape},{p.Length},{counts.Count},{counts.Keys.Select(Space.Parent).Distinct().Count()},{Private(w)},{Summary(v)},{bytes},{build},{flips},{reuse},{allocated/256d},{elapsed/256},{summaries.Values.Sum()}");
            }
        }
        using var log=new StreamWriter(dir+"/extent.csv");
        log.WriteLine("halfWidth,offset,gap,remote,n,summaryB,writerB,publishB,publishNs,lookups,rootProbes,rayNs,proof");
        foreach(long offset in new[]{0L,1L<<42,-(1L<<42)})
        foreach(long gap in new[]{16384L,1L<<24,1L<<38})
        foreach(int remote in new[]{0,1,64,4096}){
            var w=World("Coarse");
            for(int j=0;j<64;j++)w.Set(new(offset+j*16,0,0),Occupied);
            for(int j=0;j<remote;j++)w.Set(new(offset+gap+j*1024,0,0),Nonresident);
            w.Publish();
            foreach(long extent in new[]{4096L,8192L,1L<<45}){
                GridBounds b=new(new(offset-extent,-extent,-extent),new(offset+extent,extent,extent));
                long bytes=0;double edit=0,query=0;
                Reset();
                RayResult h=default;
                for(int j=0;j<32;j++){
                    long a=A(),t=GetTimestamp();w.Set(new(offset+256,0,0),j%2==0?Empty:Occupied);
                    w.Publish();var v=w.Acquire();
                    edit+=Delta(GetTimestamp(),t);bytes+=A()-a;
                    t=GetTimestamp();h=v.Cast(b,Along(offset-1024,4096));
                    query+=Delta(GetTimestamp(),t);
                    Require(h.Candidate?.Cell.X==offset,"extent");
                }
                log.WriteLine($"{extent},{offset},{gap},{remote},{64+remote},{Summary(w.Acquire())},{Private(w)},{bytes/32d},{edit/32},{groups/32},{Roots/32},{query/32},{h.Proof}");
            }
        }
    }

    static void Frames(string dir,string id){
        using var log=new StreamWriter(dir+"/frames.jsonl");
        foreach(string name in new[]{"support","last","swap","gap","stream","late","dense"}){
            var w=World(id=="Policy"?"Parent":"Coarse");
            var cells=new Dictionary<int,PointOccupancy>();
            OccupancyView? held=null;
            int step=0;
            void Edit(int[] removals,int[] additions,int unknown=int.MinValue){
                var old=w.Acquire();
                long a=A(),t=GetTimestamp();
                foreach(int k in removals)w.Set(new(k*16,0,0),Empty);
                foreach(int k in additions)w.Set(new(k*16,0,0),k==unknown?Nonresident:Occupied);
                var v=w.Publish();double ns=Delta(GetTimestamp(),t);long bytes=A()-a;
                foreach(int k in removals)cells.Remove(k);
                foreach(int k in additions)cells[k]=k==unknown?Nonresident:Occupied;
                var line=Along(1,16384);
                held??=v;
                var runs=new List<object>();
                foreach(int budget in new[]{0,1,2,4,8,16,32,64,72,80,90,128,4096}){
                    Reset();trace=[];
                    var h=v.Cast(All,line,budget:budget);
                    runs.Add(new{budget,trace,groups,rejected,parents,skipped,distance,Roots,Cells,proof=h.Proof.ToString(),stop=h.Stop.ToString(),earlier=h.EarlierGap.ToString(),x=h.Candidate?.Cell.X,enter=h.Candidate?.Interval.Enter,exit=h.Candidate?.Interval.Exit});
                    trace=null;
                }
                var counts=cells.Keys.GroupBy(k=>k>>6).ToDictionary(g=>g.Key,g=>g.Count());
                Verify(v,cells.ToDictionary(p=>new GridPoint(p.Key,0,0),p=>p.Value),w);
                log.WriteLine(JsonSerializer.Serialize(new{name,step,cells,counts,runs,ns,bytes,revision=v.Revision,same=ReferenceEquals(v.Summary,old.Summary),
                    published=Summary(v),writer=Private(w),history=held.Cast(All,line).Proof.ToString()}));step++;
            }
            switch(name){
                case "support":Edit([],Enumerable.Range(0,40).ToArray());Edit([5],[5],5);Edit([1],[]);Edit([5],[5]);break;
                case "last":Edit([],[0,128,768]);Edit([128],[]);Edit([],[128]);break;
                case "swap":Edit([],[0,128,768]);Edit([128],[140]);Edit([140],[128]);break;
                case "gap":Edit([],[0,768]);Edit([],[128],128);Edit([128],[128]);Edit([128],[]);break;
                case "stream":Edit([],Enumerable.Range(48,16).ToArray());for(int j=0;j<8;j++)Edit(Enumerable.Range(48+4*j,4).ToArray(),Enumerable.Range(64+4*j,4).ToArray());break;
                case "late":Edit([],[0,768]);Edit([768],[960]);break;
                case "dense":Edit([],Enumerable.Range(0,128).ToArray());Edit([1],[]);break;
            }
        }
    }
}
