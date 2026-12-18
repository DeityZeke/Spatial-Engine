namespace EF;

static partial class Study
{
    readonly record struct Box(int X,int Y,int Z,int Width,int Height,int Depth);
    readonly record struct RowData(Box Bounds,double Value);
    static Box Bounds(int i)=>new(i*4,1,2,4,4,4);
    static bool Present(int i,int c,bool sparse)=>!sparse || (i+3*c)%16==0;

    // Index = stable declaration ID. Even an unattached box must survive publication.
    sealed class Layout
    {
        readonly Dictionary<int,RowData>[] owned=[];
        readonly Dictionary<int,Box>? empty;
        readonly Dictionary<int,double>[] shared=[];
        readonly Box[] boxes=[];
        readonly byte[] mask=[];
        readonly double[][] direct=[];
        readonly int channels;

        public Layout(int n,int k,bool sparse,int mode)
        {
            channels=k;
            int capacity=sparse?(n+15)/16:n;
            if(mode==0)
            {
                owned=Enumerable.Range(0,k).Select(_=>new Dictionary<int,RowData>(capacity)).ToArray();
                empty=new(sparse?n*(16-k)/16:0);
            }
            else
            {
                boxes=new Box[n];
                if(mode==1) shared=Enumerable.Range(0,k).Select(_=>new Dictionary<int,double>(capacity)).ToArray();
                else
                {
                    mask=new byte[n];
                    direct=Enumerable.Range(0,k).Select(_=>new double[n]).ToArray();
                }
            }
            for(int i=0;i<n;i++)
            {
                Box b=Bounds(i);
                if(empty==null) boxes[i]=b;
                bool any=false;
                for(int c=0;c<k;c++)
                    if(Present(i,c,sparse))
                    {
                        Set(i,c,b,i+c+1);
                        any=true;
                    }
                if(!any) empty?.Add(i,b);
            }
        }

        public Layout(Layout from)
        {
            channels=from.channels;
            owned=from.owned.Select(d=>new Dictionary<int,RowData>(d)).ToArray();
            empty=from.empty==null?null:new(from.empty);
            shared=from.shared.Select(d=>new Dictionary<int,double>(d)).ToArray();
            boxes=(Box[])from.boxes.Clone();
            mask=(byte[])from.mask.Clone();
            direct=from.direct.Select(d=>(double[])d.Clone()).ToArray();
        }

        public RowData Get(int i,int c)
        {
            if(empty!=null) return owned[c].GetValueOrDefault(i);
            if(shared.Length>0) return shared[c].TryGetValue(i,out var x)?new(boxes[i],x):default;
            return (mask[i]&(1<<c))!=0?new(boxes[i],direct[c][i]):default;
        }

        public Box Geometry(int i)
        {
            if(empty==null) return boxes[i];
            foreach(var d in owned) if(d.TryGetValue(i,out var row)) return row.Bounds;
            return empty[i];
        }

        public void Set(int i,int c,Box b,double v)
        {
            if(empty!=null)
            {
                owned[c][i]=new(b,v);
                empty.Remove(i);
            }
            else if(shared.Length>0) shared[c][i]=v;
            else
            {
                mask[i]|=(byte)(1<<c);
                direct[c][i]=v;
            }
        }

        public void Remove(int i,int c)
        {
            if(empty!=null)
            {
                if(!owned[c].Remove(i,out var row)) return;
                foreach(var d in owned) if(d.ContainsKey(i)) return;
                empty[i]=row.Bounds;
            }
            else if(shared.Length>0) shared[c].Remove(i);
            else mask[i]&=(byte)~(1<<c);
        }

        public void Move(int i,Box b)
        {
            if(empty==null) boxes[i]=b;
            else if(empty.ContainsKey(i)) empty[i]=b;
            else foreach(var d in owned)
                if(d.TryGetValue(i,out var row)) d[i]=new(b,row.Value);
        }

        public double Sum()
        {
            double sum=0;
            for(int c=0;c<channels;c++)
            {
                if(empty!=null)
                    foreach(var row in owned[c].Values) sum+=row.Bounds.X+row.Value;
                else if(shared.Length>0)
                    foreach(var (i,v) in shared[c]) sum+=boxes[i].X+v;
                else
                    for(int i=0;i<mask.Length;i++)
                        if((mask[i]&(1<<c))!=0) sum+=boxes[i].X+direct[c][i];
            }
            return sum;
        }

        public (long bytes,int slots,int copies) Payload()
        {
            int rows=owned.Sum(d=>d.EnsureCapacity(0)), values=shared.Sum(d=>d.EnsureCapacity(0));
            int dense=direct.Sum(d=>d.Length);
            // x64 model, incl. hash bucket, next, hash, key and alignment.
            return (52L*rows+28L*values+40L*(empty?.EnsureCapacity(0)??0)+24L*boxes.Length+
                mask.Length+8L*dense,rows+values+dense,boxes.Length+owned.Sum(d=>d.Count)+(empty?.Count??0));
        }
    }

    static void Storage()
    {
        using var file=Table("storage","n,k,density,layout,live,spareSlots,boxes,backingB,heldB,heapB,heapWithHeldB");
        foreach(int n in new[]{100,10000,100000})
        foreach(int k in new[]{1,4,8})
        foreach(bool sparse in new[]{true,false})
        foreach(int mode in Order(3))
            Test(n,k,sparse,mode);

        void Test(int n,int k,bool sparse,int mode)
        {
            string name=new[]{"owned","shared","direct"}[mode], density=sparse?"sparse":"all";
            string key=$"A.{n}.{k}.{density}.{name}.";
            long baseline=GC.GetTotalMemory(true);
            Layout layout=new(n,k,sparse,mode);
            long heap=GC.GetTotalMemory(true)-baseline;
            Layout held=new(layout);
            long retained=GC.GetTotalMemory(true)-baseline;
            var (bytes,slots,copies)=layout.Payload();
            int live=0;
            double sum=0;
            for(int i=0;i<n;i++)
            {
                Check(layout.Geometry(i)==Bounds(i),"empty declaration");
                for(int c=0;c<k;c++)
                {
                    RowData expected=default;
                    if(Present(i,c,sparse))
                    {
                        expected=new(Bounds(i),i+c+1);
                        sum+=expected.Bounds.X+expected.Value;
                        live++;
                    }
                    Check(layout.Get(i,c)==expected && held.Get(i,c)==expected,"channel read");
                }
            }
            Check(layout.Sum()==sum,"iteration");
            file.WriteLine($"{n},{k},{density},{name},{live},{slots-live},{copies},{bytes},{held.Payload().bytes},{heap},{retained}");
            Box moved=Bounds(n+1);
            layout.Move(0,moved);
            layout.Remove(0,0);
            Check(layout.Geometry(0)==moved && layout.Get(0,0)==default && held.Get(0,0)==new RowData(Bounds(0),1),"snapshot");
            layout.Move(0,Bounds(0));
            layout.Set(0,0,layout.Geometry(0),1);
            Check(layout.Sum()==held.Sum(),"restore");
            int[] ids=new int[4096], channels=new int[4096];
            Random random=new(157);
            for(int j=0;j<ids.Length;j++) (ids[j],channels[j])=(random.Next(n),random.Next(k));
            Bench(key+"create",()=>new Layout(n,k,sparse,mode).Get(0,0).Value,1,11);
            Bench(key+"publish",()=>new Layout(layout).Get(0,0).Value,1,11);
            Bench(key+"read",()=>{
                double result=0;
                for(int j=0;j<ids.Length;j++)
                {
                    var row=layout.Get(ids[j],channels[j]);
                    result+=row.Bounds.X+row.Value;
                }
                return result;
            },4);
            Bench(key+"scan",layout.Sum,n==100?100:1);
            Bench(key+"movePair",()=>{
                layout.Move(0,moved);
                layout.Move(0,Bounds(0));
                return layout.Geometry(0).X;
            },2048);
            Bench(key+"cycle",()=>{
                layout.Remove(0,0);
                layout.Set(0,0,layout.Geometry(0),1);
                return layout.Get(0,0).Value;
            },2048);
            Check(layout.Sum()==sum && held.Sum()==sum,"cost path stability");
        }
    }
}
