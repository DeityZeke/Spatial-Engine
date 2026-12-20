using System.Text.Json;

internal sealed class Log(Box box)
{
    internal readonly List<long[]> States=[];
    internal readonly List<object> Rows=[];
    internal readonly List<(Page Page,RoomView View,Pair[] Masks)> History=[];
    internal void Add(Page p,RoomView view,IEnumerable<(RoomPoint,int,RoomPoint,int)> edges,
        IEnumerable<(int,int,double)> streams,long[] counters,double[] energy,long classes,long reads,
        long[] ticks,long payload)
    {
        var data=new List<long>(counters);
        void Real(double value)=>data.Add(BitConverter.DoubleToInt64Bits(value));
        void At(RoomPoint point)
        {
            data.Add(point.X-box.Min.X);data.Add(point.Y-box.Min.Y);data.Add(point.Z-box.Min.Z);
        }
        foreach(var v in energy) Real(v);
        Check(Math.Abs(energy[5])<=energy[6],"energy residual");
        foreach(var (a,i,b,j) in edges){At(a);data.Add(i);At(b);data.Add(j);}
        foreach(var (from,to,rate) in streams){data.Add(from);data.Add(to);Real(rate);}
        int active=0;
        foreach(var c in view.Cells)
        {
            At(c.P);data.Add(c.H);data.Add(c.Solid?1:0);data.Add(c.Active?1:0);
            if(c.Active)active++;
            Real(c.Energy);Real(c.Capacity);Real(c.Temperature);Real(view.Sample(c.P));
        }
        States.Add(data.ToArray());
        Pair[] masks=Enumerable.Range(0,box.Size).Select(i=>Get(p,box.At(i))).ToArray();
        foreach(var c in view.Cells)
        {
            var q=c.P.Block(16);
            var mask=masks[box.Slot(Origin(q))].Require();
            Check(c.H==16 ? mask==(c.Solid?ulong.MaxValue:0) : c.Solid==((mask&(1UL<<c.P.Index(q,4)))!=0));
        }
        int prior=History.Count-1;
        int changed=prior<0?box.Size:masks.Where((m,i)=>m!=History[prior].Masks[i]).Count();
        bool acquired=prior<0 || !ReferenceEquals(History[prior].Page,p);
        History.Add((p,view,masks));
        Rows.Add(new {stage=prior+1,counters,active,energy,classes,reads,payload,ticks=ticks.ToArray(),
            changed,requested=acquired?box.Size:0,fetched=acquired?p.Fetched:0});
    }
    static Pair Get(Page p,RoomPoint o)=>p.Kind<=Lane.Clone?Gather.Direct(p.Core,Origin(o)):p.Read(o);
    internal void Compare(Log expected)
    {
        Check(expected.States.Count==States.Count);
        for(int i=0;i<States.Count;i++)
        {
            Check(States[i].SequenceEqual(expected.States[i]),"state "+i);
            var (p,v,masks)=History[i];
            Check(masks.SequenceEqual(expected.History[i].Masks));
            for(int j=0;j<box.Size;j++) Check(Get(p,box.At(j))==masks[j],"old geometry");
            foreach(var c in v.Cells) Check(v.Sample(c.P)==c.Temperature,"old view");
        }
    }
    internal void Save(string caseId,Lane lane)
    {
        Console.WriteLine(JsonSerializer.Serialize(new{caseId,lane=lane.ToString(),rows=Rows}));
    }
}
