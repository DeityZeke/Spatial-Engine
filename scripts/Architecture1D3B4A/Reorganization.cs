using System.Diagnostics;
using Spatial.Next;

// Standalone instrumented screening diagnostic, excluded from timing.
static class Reorganization
{
    static (int depth,int nodes,int slots,int leaves,int max) Walk(object? graph){
        if(graph is Branch branch){
            var sub=branch.Slots.Select(Walk).ToArray();
            return (1+sub.Max(x=>x.depth),1+sub.Sum(x=>x.nodes),branch.Slots.Length+sub.Sum(x=>x.slots),sub.Sum(x=>x.leaves),sub.Max(x=>x.max));
        }
        if(graph is Dictionary<GridPoint,Block> d)return (0,0,d.Capacity,0,d.Count);
        return graph is Array a?(0,0,0,1,a.Length):default;
    }
    static void Main(string[] args){
        using var file=new StreamWriter(args[0]);
        file.WriteLine("id,forced,round,n,op,depth,nodes,slots,leaves,max,ns,bytes");
        foreach(var name in new[]{"Adaptive","Trie","Mutable","Published"})
        foreach(bool forced in name is "Adaptive" or "Trie"?new[]{false,true}:new[]{false}){
            var state=new Map(name,[],forced);
            var keys=Layouts.Make("collision",128);
            for(int j=0;j<4;j++)for(int i=0;i<256;i++){
                int k=i<128?i:255-i;
                long before=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                state=state.Update(keys[k],i<128?Map.One:default);
                double ns=Stopwatch.GetElapsedTime(t).TotalNanoseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                var r=Walk(state.Backing);
                file.WriteLine($"{name},{forced},{j},{(i<128?i+1:k)},{(i<128?"add":"remove")},{r.depth},{r.nodes},{r.slots},{r.leaves},{r.max},{ns},{bytes}");
            }
        }
    }
}
