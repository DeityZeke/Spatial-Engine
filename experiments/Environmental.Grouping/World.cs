using static System.Math;
namespace Rooms;

enum Strategy { Common, Independent, Sleep, Incremental, Plain, Aligned }
sealed class World
{
    public readonly Zone[] Rooms;
    public readonly Door[] Edges;
    public readonly Topology Graph;
    public readonly int[] Widths,Visits;
    public Group[] Groups {get;private set;}=[];
    readonly Strategy policy;
    readonly int[] west,east;
    readonly bool[] exposed;
    public long RoomSweeps,HaloBytes,Slept,PlanPeak,GaugeCells;
    public int Plans,MaxSweeps;
    public double Div;
    public long Backing=>Rooms.Sum(z=>z.Payload)+Edges.Length*(32*16L+4)+Rooms.Length*13L+Graph.Backing+PlanPeak;
    public World(Scene scene,Strategy strategy)
    {
        policy=strategy;
        int n=scene.Count;
        Rooms=Enumerable.Range(0,n).Select(_=>new Zone(12,10,8,.25,.1)).ToArray();
        west=new int[n];east=new int[n];exposed=new bool[n];Visits=new int[n];
        Widths=new int[scene.Links.Length];
        Graph=new(n,scene.Links,strategy==Strategy.Incremental);
        Edges=scene.Links.Select(e=>new Door(e.A,e.B,Rooms[e.A],Rooms[e.B],0,0,e.Start,e.Width)).ToArray();
    }

    void Rebase(int anchor)
    {
        double shift=-Rooms[anchor].P[Rooms[anchor].Cells[0]];
        if(shift==0)return;
        for(int i=0;i<Rooms.Length;i++)
            if(Graph.Label[i]==anchor){Rooms[i].Shift(0,shift);GaugeCells+=960;}
    }
    public void Prepare(Edit[] edits)
    {
        if(edits.Length==0&&Plans!=0)return;
        Plans++;
        foreach(var (j,width) in edits)
        {
            var d=Edges[j];
            int a=Graph.Label[d.L],b=Graph.Label[d.R];
            // An old connected region has a single arbitrary constant. Shift
            // every member together, before the new stencil sees the neighbor.
            if(width>0&&a!=b&&policy!=Strategy.Common){Rebase(a);Rebase(b);}
            Graph.Set(j,width>0);
            d.Change(width);Widths[j]=width;
            d.Flux=default;
        }
        Array.Clear(west);Array.Clear(east);
        var members=new List<int>?[Rooms.Length];
        var links=new List<Door>?[Rooms.Length];
        for(int j=0;j<Edges.Length;j++)
        {
            var d=Edges[j];
            if(d.Count==0)continue;
            int mask=d.Mask(Widths[j]);
            if(((east[d.L]|west[d.R])&mask)!=0)throw new InvalidDataException("duplicate face");
            east[d.L]|=mask;west[d.R]|=mask;
            (links[Graph.Label[d.L]]??=[]).Add(d);
        }
        for(int i=0;i<Rooms.Length;i++)
        {
            Rooms[i].Configure(west,east,i);
            (members[Graph.Label[i]]??=[]).Add(i);
        }
        List<Group> groups=[];
        for(int i=0;i<Rooms.Length;i++)
        {
            if(members[i] is not {} ids)continue;
            var g=new Group(ids.ToArray(),Rooms,links[i]?.ToArray()??[]);
            g.Touched=ids.Exists(id=>exposed[id]);
            groups.Add(g);
        }
        Groups=groups.ToArray();
        PlanPeak=Max(PlanPeak,Groups.Sum(g=>g.Backing));
    }
    public void Advance(Forcing f)
    {
        Array.Clear(Visits);
        foreach(var g in Groups)
        {
            g.Sweeps=0;
            if(!g.Touched&&((f.Heat!=0||f.Smoke!=0)&&Graph.Label[f.Source]==g.Ids[0]||
                f.Impulse!=0&&Graph.Label[0]==g.Ids[0]))g.Touched=true;
            g.Active=g.Touched||policy is not (Strategy.Sleep or Strategy.Incremental);
            if(!g.Active){Slept+=g.Ids.Length;continue;}
            if(g.Touched)foreach(int i in g.Ids)exposed[i]=true;
            g.Begin();
        }
        if(f.Impulse!=0)
        {
            var z=Rooms[0];
            for(int k=2;k<6;k++)
            for(int y=0;y<4;y++)z.NextU[z.At(10,y,k)]+=f.Impulse;
        }
        foreach(var g in Groups)if(g.Active)g.Pressure();
        if(policy is Strategy.Common or Strategy.Aligned)
        {
            bool done;
            do
            {
                done=true;
                foreach(var g in Groups)done&=g.Sweep(false);
            }while(!done);
        }
        else foreach(var g in Groups)
            if(g.Active)while(!g.Sweep(policy==Strategy.Plain)){}
        foreach(var g in Groups)
        {
            if(!g.Active)continue;
            Div=Max(Div,g.Finish());
            foreach(int i in g.Ids)Visits[i]=g.Sweeps;
            RoomSweeps+=(long)g.Sweeps*g.Ids.Length;
            MaxSweeps=Max(MaxSweeps,g.Sweeps);
            foreach(var edge in g.Doors)HaloBytes+=16L*edge.Count*(1+2*g.Sweeps);
        }
        if(!(Div<=1e-5))throw new InvalidDataException($"divergence {Div}");
        if(f.Heat!=0||f.Smoke!=0)
        {
            var owner=Rooms[f.Source];
            for(int z=2;z<6;z++)
            for(int x=2;x<6;x++)
            {
                int i=owner.At(f.Source==0?x:11-x,0,z);
                owner.Heat[i]+=f.Heat*.1/(16*(1206*.25*.25*.25));
                owner.Mass[i]+=f.Smoke*.1/16;
            }
        }
        foreach(var g in Groups)if(g.Active)foreach(var z in g.Zones)z.Apply();
    }
    public void Step(Scene s,int t)
    {
        Prepare(s.Changes[t]);
        Advance(s.Input[t]);
    }
}

// Private arrays, value reads. Retention never pins a mutable zone or schedule.
sealed class View
{
    readonly int[] labels;
    readonly int[] widths;
    readonly double[] values;
    public readonly int Tick;
    public int Payload=>4*(labels.Length+widths.Length+1)+8*values.Length;
    public View(World w,int tick)
    {
        Tick=tick;labels=(int[])w.Graph.Label.Clone();widths=(int[])w.Widths.Clone();
        values=Capture(w.Rooms);
    }
    public View(Solve historical,Forcing f,int tick)
    {
        Tick=tick;
        widths=new int[historical.Edges.Length];labels=new int[historical.Rooms.Length];
        for(int j=0;j<widths.Length;j++)
        {
            widths[j]=f.Width(j);
            labels[j+1]=widths[j]==0?j+1:labels[j];
        }
        values=Capture(historical.Rooms);
    }
    static double[] Capture(Zone[] rooms)
    {
        var values=new double[1920*rooms.Length];
        int k=0;
        foreach(var z in rooms)foreach(int i in z.Cells)
        {
            values[k++]=z.T[i];values[k++]=z.M[i];
        }
        return values;
    }
    public double Read(int room,int cell)=>values[room*1920+2*cell+1]*64;
    public ulong Hash()
    {
        ulong v=(ulong)Tick;
        foreach(int i in labels)v=unchecked(v*31+(uint)i);
        foreach(int i in widths)v=unchecked(v*31+(uint)i);
        foreach(double x in values)v=unchecked(v*31+BitConverter.DoubleToUInt64Bits(x));
        return v;
    }
}
