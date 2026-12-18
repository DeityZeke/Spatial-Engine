using Spatial.Objects;

namespace Baseline;
static partial class Program
{
    static void Objects()
    {
        foreach(int n in new[]{8,128,2048})
        foreach(bool packed in new[]{false,true})
        {
            var rng=new Random(71623);
            int extent=packed?8:128;
            var data=Enumerable.Range(0,n).Select(i=>{
                long x=rng.Next(-extent,extent),y=rng.Next(-extent,extent),z=rng.Next(-extent,extent);
                return new Box(x,y,z,x+2,y+2,z+2);
            }).ToArray();
            data[0]=new(-1,0,0,1,2,2);
            var scene=(packed?"packed":"sparse")+n;
            var output=new long[n];
            var q=new Box(-4,-4,-4,4,4,4);
            bool Hit(Box b)=>b.X<q.EndX&&b.Y<q.EndY&&b.Z<q.EndZ&&b.EndX>q.X&&b.EndY>q.Y&&b.EndZ>q.Z;
            int Linear(Box[] boxes)
            {
                int count=0;
                for(int j=0;j<n;j++)if(Hit(boxes[j]))output[count++]=j;
                return count;
            }
            ObjectIndex Build()
            {
                var w=new ObjectIndex();
                for(int j=0;j<n;j++)w.Set(j,data[j]);
                w.Publish();
                return w;
            }
            // Equal-sized two-unit boxes. Bucket by the lower X face, then exact filter and sort.
            ILookup<long,int> Group(Box[] boxes)=>Enumerable.Range(0,n).ToLookup(j=>boxes[j].X>>3);
            int Query(ILookup<long,int> index,Box[] boxes)
            {
                int count=0;
                for(long b=(q.X-1)>>3;b<=((q.EndX-1)>>3);b++)
                    foreach(int id in index[b])if(Hit(boxes[id]))output[count++]=id;
                Array.Sort(output,0,count);
                return count;
            }
            var w=Build();
            var view=w.Acquire();
            var grouped=Group(data);
            var truth=output.Take(Linear(data)).ToArray();
            void Verify(int count)=>Check(truth.Length==count&&output.AsSpan(0,count).SequenceEqual(truth),"ordered "+scene);
            Verify(Query(grouped,data)); Verify(view.Query(q,output));
            Pair(scene,"Array","read",()=>Linear(data));
            Pair(scene,"Objects","read",()=>view.Query(q,output));
            Pair(scene,"Lookup","read",()=>Query(grouped,data));
            Pair(scene,"Objects","build",()=>Build().Acquire().Revision);
            Pair(scene,"Array","build",()=>data.ToArray().Length);
            Pair(scene,"Lookup","build",()=>Group(data).Count);
            foreach(var op in new[]{"within","cross","batch","remove"})
            {
                int k=op=="batch"?Math.Min(n,32):1;
                var changed=data.ToArray();
                for(int i=0;i<k;i++){
                    var b=data[i];int dx=op=="within"?-1:32;
                    changed[i]=b with{X=b.X+dx,EndX=b.EndX+dx};
                }
                long Move()
                {
                    for(int i=0;i<k;i++)if(op=="remove")w.Remove(i);else w.Set(i,changed[i]);
                    var v=w.Publish();
                    int found=v.Query(q,output);
                    for(int i=0;i<k;i++)w.Set(i,data[i]);
                    w.Publish();
                    return found;
                }
                var ids=Enumerable.Range(0,n).Where(i=>(op!="remove"||i>0)&&Hit(changed[i])).Select(i=>(long)i).ToArray();
                Check(Move()==ids.Length&&output.AsSpan(0,ids.Length).SequenceEqual(ids),"edit");
                Verify(view.Query(q,output));
                Pair(scene,"Objects",op,Move);
                if(op!="batch")continue;
                // Two fresh versions and one ordered discovery. Inputs already contain the edits.
                Pair(scene,"Lookup",op,()=>{
                    int total=Query(Group(changed),changed);
                    GC.KeepAlive(Group(data));return total;
                });
                Pair(scene,"Array",op,()=>{
                    int total=Linear(changed.ToArray());
                    GC.KeepAlive(data.ToArray());return total;
                });
            }
            Log(new{kind="objects",scene,n,found=truth.Length,groups=grouped.Count});
        }
    }
}
