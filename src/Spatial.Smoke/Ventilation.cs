namespace SpatialLab.Smoke;

public enum Discharge { Sealed, Passive, Local }
public enum Surface { Ceiling, East, West }

// Half-open quarter-meter ticks on the inside of the enclosure. Ceiling U=X,
// east U=Y, and both use signed V=Z. Geometry never implies an open face.
public readonly record struct Aperture(int Id,Surface Face,int U,int V,int Size)
{
    public Site Tile(int i,int j)=>Face==Surface.Ceiling?new(U+i,31,V+j):new(Face==Surface.East?15:-16,U+i,V+j);
    public double Area=>Size*Size/16d;
}
public readonly record struct Outlet(Aperture Opening,double Rate,double Mean);

public sealed class VentObservation
{
    readonly double[] outside;
    readonly Outlet[] outlets;
    public ReadOnlySpan<Outlet> Outlets=>outlets;
    double[]? export;
    public int StoredCells=>outside.Length;
    /// <summary>Contiguous compatibility export. First request on a dry lazy view materializes zeros.</summary>
    public ReadOnlySpan<double> ExteriorMass=>outside.Length!=0?outside:
        LazyInitializer.EnsureInitialized(ref export,()=>new double[Height*1024]);
    public int Height {get;}
    public readonly Discharge Law;
    public readonly double RoofNet,WallExit,OuterExit,Inventory;
    public readonly long Revision;
    internal VentObservation(double[] mass,Outlet[] rates,Discharge law,long revision,double roof,double wall,double outer,int height)
    {
        Height=height;
        outside=mass.Length==0?[]:(double[])mass.Clone();outlets=(Outlet[])rates.Clone();
        Law=law;Revision=revision;RoofNet=roof;WallExit=wall;OuterExit=outer;
        foreach(double m in outside)Inventory+=m;
    }
    public double Concentration(Site p)
    {
        if(p.X is < -16 or >=16 || p.Z is < -16 or >=16 || p.Y<32 || p.Y>=32+Height)
            throw new ArgumentOutOfRangeException();
        return outside.Length==0?0:outside[(p.Y-32)*1024+(p.Z+16)*32+p.X+16]*64;
    }
}

public sealed partial class SmokeField
{
    // Separate working set. A closed hatch does not discard a represented plume.
    sealed class Boundaries(int height,bool lazy)
    {
        internal readonly int Height=height;
        internal double[] Mass=lazy?[]:new double[1024*height],Delta=lazy?[]:new double[1024*height];
        internal readonly bool[] Open=new bool[1024];
        internal Outlet[] Rates=[];
        internal Tile[] Tiles=[];
        internal Discharge Law;
        internal double RoofNet,Wall,Outer;
        internal long Revision;
        internal VentObservation Publish()=>new(Mass,Rates,Law,Revision,RoofNet,Wall,Outer,Height);
    }
    readonly record struct Tile(Site P,int Slot,int Outside);
    Boundaries? boundary;
    /// <summary>Opt in to a scalar proof of inactivity for a disconnected, empty exterior.</summary>
    public bool SkipEmptyExterior { get; set; }
    public bool LazyExterior {get;init;}
    public long ExteriorStarts {get;private set;}
    public long ExteriorStops {get;private set;}
    void ClearExterior(Boundaries b)
    {
        if(!LazyExterior)Array.Clear(b.Mass);
        else if(b.Mass.Length!=0){b.Mass=[];b.Delta=[];ExteriorStops++;}
    }
    public long ExteriorCellsChecked { get; private set; }
    public long ExteriorStepsSkipped { get; private set; }
    public long ExteriorTicks {get;private set;}
    public long ExteriorContacts {get;private set;}
    public int ExteriorCells=>boundary?.Mass.Length??0;
    public double RoofNet=>boundary?.RoofNet??0;
    public double WallExit=>boundary?.Wall??0;
    public double OuterExit=>boundary?.Outer??0;
    public int RequestedTiles=>boundary?.Tiles.Length??0;
    public double CurrentRate
    {
        get
        {
            double q=0;
            if(boundary!=null)foreach(var port in boundary.Rates)q+=port.Rate;
            return q;
        }
    }

    public void Bind(Discharge law,ReadOnlySpan<Aperture> openings,int exteriorHeight=16)
    {
        if(vent||half!=16||pitch==4||mode==SmokeMode.Halo||!Enum.IsDefined(law)||
           openings.Length>8||law==Discharge.Sealed&&openings.Length!=0||
           exteriorHeight is not(16 or 32)||boundary!=null&&boundary.Height!=exteriorHeight)
            throw new ArgumentException("Incompatible smoke boundary");
        if(boundary==null&&openings.Length==0){Invalidate();return;}
        var order=openings.ToArray();
        Array.Sort(order,(a,b)=>a.Id.CompareTo(b.Id));
        HashSet<(Surface,Site)> claimed=[];
        List<Tile> tiles=[];
        var rates=new Outlet[order.Length];
        for(int i=0;i<order.Length;i++)
        {
            var p=order[i];
            int bottom=p.Face==Surface.Ceiling?-16:0;
            if(!Enum.IsDefined(p.Face)||p.Size is not (1 or 2 or 4 or 8)||p.U<bottom||
               p.U>bottom+32-p.Size||p.V< -16||p.V>16-p.Size||i>0&&order[i-1].Id==p.Id)
                throw new ArgumentException("Invalid port");
            rates[i]=new(p,0,0);
            for(int u=0;u<p.Size;u++)for(int v=0;v<p.Size;v++)
            {
                var a=p.Tile(u,v);
                if(solids.Contains(a.Meter)||!claimed.Add((p.Face,a)))
                    throw new InvalidOperationException("Covered or duplicate aperture");
                tiles.Add(new(a,i,p.Face==Surface.Ceiling?(a.Z+16)*32+a.X+16:-1));
            }
        }
        // Validation precedes topology changes. No cached node references survive edits.
        if(sites+128*tiles.Count>262144||Splits+2*tiles.Count>100000)
            throw new InvalidOperationException("Insufficient refinement reserve");
        Invalidate();
        var b=boundary??=new(exteriorHeight,LazyExterior);
        if(pitch==0)foreach(var tile in b.Tiles)if(tile.Outside>=0)Find(tile.P)!.Roof=true;
        Supply=default;
        b.Rates=rates;b.Tiles=tiles.ToArray();b.Law=law;b.Revision++;
        Array.Clear(b.Open);
        foreach(var tile in b.Tiles)
        {
            if(tile.Outside>=0)b.Open[tile.Outside]=true;
            if(pitch==0)Touch(tile.P,false);
        }
        Connect();PinOpenings();
    }

    void PinOpenings()
    {
        if(boundary==null||pitch!=0)return;
        foreach(var tile in boundary.Tiles)
        {
            var n=Find(tile.P)!;
            if(n.Solid||n.H!=1)throw new InvalidOperationException("Lost opening support");
            n.Source=true; // Same merge veto as localized deposition.
            if(tile.Outside>=0)n.Roof=false;
        }
    }

    void ExteriorStep(double dt)
    {
        if(boundary is not {} b)return;
        long start=Start();
        var m=b.Mass;var d=b.Delta;
        Array.Clear(d);
        Supply=ObserveHatch is int id?Probe(b,id):default;
        double extra=b.Law==Discharge.Local?.6:0;
        for(int i=0;i<b.Rates.Length;i++)b.Rates[i]=new(b.Rates[i].Opening,0,0);
        foreach(var tile in b.Tiles)
        {
            int i=pitch==0?-1:Index(tile.P);
            var n=pitch==0?Find(tile.P):null;
            double a=n==null?mass[i]*64:n.C;
            double rate=extra*a;
            if(tile.Outside>=0)
            {
                double other=m.Length==0?0:m[tile.Outside]*64;
                rate+=LocalRise(tile.P)*a/(1+other/1.5)+.36*(a-other);
            }
            else
            {
                bool closed=n?.Roof??(tile.P.Y==31?!b.Open[(tile.P.Z+16)*32+tile.P.X+16]:blocked[i+32]);
                rate+=4*Spread*(closed?.22:.035+.15*Math.Min(1,a*.25))*a;
            }
            double incoming=0;
            if(Drift!=null&&tile.Outside<0)
            {
                bool west=tile.P.X<0;
                double adv=west?-Carry(tile.P,0,1,1,Drift.Inlet,a):
                    Carry(tile.P.Shift(0,1),0,1,1,a,Drift.Inlet);
                rate+=adv;
                incoming=Math.Max(0,-adv)*dt/16;
            }
            rate/=16;
            double amount=rate*dt;
            if(n!=null){n.Change-=rate;n.Active|=amount!=0;if(amount<0)n.Incoming-=rate;}
            else{delta[i]-=amount;active[i]|=amount!=0;}
            if(tile.Outside>=0)
            {
                if(amount!=0&&m.Length==0)
                {
                    m=b.Mass=new double[b.Height*1024];
                    d=b.Delta=new double[m.Length];
                    ExteriorStarts++;
                }
                if(m.Length!=0)d[tile.Outside]+=amount;
                b.RoofNet+=amount;
            }
            else{if(tile.P.X<0)WestExport+=amount+incoming;else EastExport+=amount+incoming;
                b.Wall+=amount;imported+=incoming;escaped+=amount+incoming;}
            var o=b.Rates[tile.Slot];
            b.Rates[tile.Slot]=new(o.Opening,o.Rate+rate,o.Mean+a/(o.Opening.Size*o.Opening.Size));
            if(amount!=0)Transfers++;
        }
        // Wall exchange has already been applied. A closed roof alone cannot
        // establish inactivity because a historical plume can survive closure.
        if(m.Length==0)
        {
            ExteriorContacts+=b.Tiles.Length;
            ExteriorStepsSkipped++;
            if(trace)ExteriorTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
            return;
        }
        if (SkipEmptyExterior && !b.Open.Contains(true))
        {
            int i = 0;
            while (i < m.Length && m[i] == 0) i++;
            ExteriorCellsChecked += Math.Min(i + 1, m.Length);
            if (i == m.Length)
            {
                ExteriorContacts += b.Tiles.Length;
                ExteriorStepsSkipped++;
                if (trace) ExteriorTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
                return;
            }
        }
        // Same frozen face equations over the exterior. The roof is internal.
        void Pair(int i,int j,bool vertical)
        {
            double a=m[i]*64,c=m[j]*64;
            if(a==0&&c==0)return;
            double rate=vertical?(a==0?Rise:LocalRise(new(i%32-16,i/1024+32,i/32%32-16)))*a/(1+c/1.5)+.36*(a-c):
                4*Spread*(.035+.15*Math.Min(1,(a+c)*.25))*(a-c);
            if(!vertical&&Drift!=null)
                rate+=Carry(new(j%32-16,j/1024+32,j/32%32-16),j-i==1?0:2,1,1,a,c);
            double transfer=dt*rate/16;
            d[i]-=transfer;d[j]+=transfer;
            if(transfer!=0)Transfers++;
        }
        for(int i=0;i<m.Length;i++)
        {
            if(Drift!=null&&m[i]>0)
            {
                Site p=new(i%32-16,i/1024+32,i/32%32-16);
                double loss=dt*SideRate(p,1,1,m[i]*64);
                d[i]-=loss;b.Outer+=loss;escaped+=loss;
            }
            if((i&31)!=31)Pair(i,i+1,false);
            if((i&1023)<992)Pair(i,i+32,false);
            if(i+1024<m.Length)Pair(i,i+1024,true);
            else
            {
                double loss=m[i]==0?0:dt*4*LocalRise(new(i%32-16,i/1024+32,i/32%32-16))*m[i];d[i]-=loss;b.Outer+=loss;escaped+=loss;
                if(loss>0)Transfers++;
            }
        }
        ExteriorContacts+=m.Length*3-m.Length/16-1024+b.Tiles.Length;
        double keep=Math.Exp(-Decay*dt);
        bool wet=false;
        for(int i=0;i<m.Length;i++)
        {
            m[i]+=d[i];Require(m[i]);
            if(Decay>0)Lose(ref m[i],keep);
            wet|=m[i]!=0;
        }
        if(LazyExterior&&!wet)ClearExterior(b);
        if(trace)ExteriorTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
    }
}
