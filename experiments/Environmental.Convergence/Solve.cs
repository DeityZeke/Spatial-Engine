namespace Rooms;

struct Work
{
    public int Sweeps, Tests, Events, Pairs, Shifts, ShiftCells, Scans, Samples;
    public int ExactSweeps, Edited, Structural, Recovery, Triggered, TriggerAt;
    public double Correction, Divergence, PeakResidual;
    public readonly int CopyBytes => 16*Pairs;
}

// One pressure clock. Every stopping decision is based on this run's own corrections.
sealed class Solve
{
    public readonly Zone[] Rooms;
    public readonly Door[] Edges;
    readonly int[] east, west;
    readonly double[] offset;
    readonly Mode mode;
    int geometry = -1, recovery;
    public Work W;
    public long Backing => Rooms.Sum(z=>z.Payload)+Edges.Length*32L*16+Rooms.Length*16;

    public Solve(int count, Mode policy)
    {
        mode=policy;
        Rooms=new Zone[count];
        Edges=new Door[count-1];
        east=new int[count]; west=new int[count]; offset=new double[count];
        for(int i=0;i<count;i++)
        {
            Rooms[i]=new Zone(12,10,8,.25,.1);
            if(i>0) Edges[i-1]=new Door(i-1,i,Rooms[i-1],Rooms[i],0,0,2,4);
        }
    }

    void Configure(Forcing f)
    {
        geometry=f.Doors;
        for(int i=0;i<Edges.Length;i++)
        {
            var door=Edges[i];
            int width=f.Width(i);
            door.Change(width);
            east[i]=west[i+1]=door.Mask(width);
        }
        for(int i=0;i<Rooms.Length;i++) Rooms[i].Configure(west,east,i);
    }

    void Refresh()
    {
        foreach(var d in Edges)
        {
            if(d.Count==0) continue;
            d.Copy(-1);
            W.Pairs+=d.Count;
            W.Events++;
        }
    }

    // A cut in a sealed tree has zero net through-flow. Start a fresh pressure
    // gauge after each closed edge, preserving independent component offsets.
    double Adjust()
    {
        double maximum=0;
        foreach(var d in Edges)
        {
            if(d.Count==0) { offset[d.R]=0; continue; }
            double delta=d.Mean(false);
            maximum=Math.Max(maximum,Math.Abs(delta));
            offset[d.R]=offset[d.L]+delta;
        }
        // Finish the prefix before shifting any interior used by a later edge.
        foreach(var d in Edges)
        {
            if(d.Count==0) continue;
            Rooms[d.R].Shift(0,offset[d.R]);
            d.Shift(offset[d.L],offset[d.R]);
            W.Shifts++;
            W.ShiftCells+=960;
        }
        return maximum;
    }

    // Read only the local pressure stencil and already refreshed ghost cell.
    // All ports touch two open x neighbors, two z neighbors, and either
    // one or two y neighbors (bottom row has a Neumann floor).
    internal static double ResidualAt(Zone z,int i,bool floor)
    {
        double predicted=z.NextU[i]-z.NextU[i-1]+z.NextV[i]-z.NextV[i-z.Row]+z.NextW[i]-z.NextW[i-z.Plane];
        double[] p=z.P;
        double neighbors=p[i-1]+p[i+1]+p[i+z.Row]+p[i-z.Row]+p[i+z.Plane]+p[i-z.Plane];
        return 4*Math.Abs(predicted+(floor?5:6)*p[i]-neighbors);
    }

    double Scan()
    {
        double peak=0;
        foreach(var d in Edges)
        {
            W.Samples+=2*d.Count;
            for(int k=0;k<d.Count;k++)
            {
                var p=d.Faces[k];
                peak=Math.Max(peak,ResidualAt(Rooms[d.L],p.I,k%8==0));
                peak=Math.Max(peak,ResidualAt(Rooms[d.R],p.J,k%8==0));
            }
        }
        W.Scans++;
        W.PeakResidual=Math.Max(W.PeakResidual,peak);
        return peak;
    }

    void Project()
    {
        bool open=geometry!=0;
        bool structural=open && W.Edited!=0 && mode is Mode.Structural or Mode.Recovery;
        bool recovering=open && mode==Mode.Recovery && recovery>0 && !structural;
        if(structural) W.Structural=1;
        if(recovering) W.Recovery=1;
        if(recovery>0) recovery--;
        if(mode==Mode.Recovery && W.Edited!=0) recovery=4;
        bool exact=!open || mode==Mode.Exact || structural || recovering;
        double maximum=0;
        if(open) Refresh();
        while(true)
        {
            if(++W.Sweeps>400) throw new InvalidDataException("Pressure cap");
            if(exact && open) W.ExactSweeps++;
            for(int color=0;color<2;color++)
            {
                foreach(var room in Rooms) maximum=Math.Max(maximum,room.Relax(color));
                if(exact && open) Refresh();
            }
            if(!exact && W.Sweeps%2!=0) continue;
            if(!exact) Refresh();
            if(open) maximum=Math.Max(maximum,Adjust());
            W.Tests++;
            W.Correction=maximum;
            if(!exact && mode==Mode.Residual && Scan()>.01)
            {
                W.Triggered=1;
                W.TriggerAt=W.Sweeps;
                exact=true;
            }
            else if(maximum<2e-8) break;
            maximum=0;
        }
        foreach(var z in Rooms) z.Correct();
        foreach(var d in Edges) if(d.Count!=0) d.Normal(false);
    }

    public void Step(Forcing f)
    {
        W=default;
        if(geometry!=f.Doors)
        {
            if(geometry!=-1 || f.Doors!=0) W.Edited=1;
            Configure(f);
        }
        foreach(var d in Edges) if(d.Count!=0) d.PredictHalo();
        foreach(var z in Rooms) z.Predict();
        if(f.Impulse!=0)
        {
            var z=Rooms[0];
            for(int k=2;k<6;k++)
            for(int y=0;y<4;y++) z.NextU[z.At(10,y,k)]+=f.Impulse;
        }
        foreach(var d in Edges) if(d.Count!=0) d.Normal(true);
        foreach(var z in Rooms) z.BeginPressure();
        Project();
        foreach(var z in Rooms) W.Divergence=Math.Max(W.Divergence,z.TransferInterior());
        if(!(W.Divergence<=1e-5)) throw new InvalidDataException("Divergence");
        foreach(var d in Edges) d.Transfer();
        var owner=Rooms[f.Source];
        for(int z=2;z<6;z++)
        for(int x=2;x<6;x++)
        {
            int i=owner.At(f.Source==0?x:11-x,0,z);
            owner.Heat[i]+=f.Heat*.1/(16*(1206*.25*.25*.25));
            owner.Mass[i]+=f.Smoke*.1/16;
        }
        foreach(var z in Rooms) z.Apply();
    }
}
