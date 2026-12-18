using System.Diagnostics;

namespace SpatialLab.Smoke;

/// <summary>Experimental single writer. Null geometry declares a known clear enclosure.</summary>
public sealed partial class SmokeField
{
    readonly int half,pitch;
    readonly bool vent,trace;
    readonly SmokeMode mode;
    public Condensation Policy {get;}
    readonly SortedList<int,(Site P,double Q)> emitters=[];
    HashSet<GridPoint> solids=[];
    OccupancyView? geometry;
    double issued,escaped,decayed,displaced,retired;
    public double Seconds {get;private set;}
    public int Sources=>emitters.Count;
    public int Records=>pitch>0?mass.Length-solids.Count*(64/(pitch*pitch*pitch)):leaves.Count;
    public int Links=>edges.Count+Derived;
    public long EdgeCapacityBytes=>40L*(edges.Capacity+(repair?.Spare.Capacity??0));
    public long ScratchBytes=>8L*delta.Length;
    public int PeakRecords {get;private set;}
    public long Steps {get;private set;}
    public long Transfers {get;private set;}
    public long Evaluations {get;private set;}
    public int Splits {get;private set;}
    public int Merges {get;private set;}
    public double LastStep {get;private set;}
    public double Rise {get;set;}=1.5;
    public double Spread {get;set;}=1;
    public double Decay {get;set;}
    public enum Phase { Connect,Split,Inspect,Transport,Commit,Decay,Merge,Source }
    public readonly long[] Ticks=new long[8];
    long Start()=>trace?Stopwatch.GetTimestamp():0;
    void End(Phase p,long t){if(trace) Ticks[(int)p]+=Stopwatch.GetTimestamp()-t;}

    public SmokeField(SmokeMode mode,bool openTop=false,int widthMeters=8,OccupancyView? occupancy=null,bool diagnostics=false,Condensation policy=Condensation.Cubic)
    {
        if(!Enum.IsDefined(mode) || widthMeters is <8 or >2048 || widthMeters%8!=0 ||
            widthMeters>8 && (mode!=SmokeMode.Adaptive || occupancy!=null)) throw new ArgumentException();
        if(!Enum.IsDefined(policy) || policy!=Condensation.Cubic && (mode!=SmokeMode.Adaptive || widthMeters!=8))
            throw new ArgumentException("Policies require a bounded adaptive room");
        Policy=policy;
        half=2*widthMeters;this.mode=mode;vent=openTop;trace=diagnostics;
        pitch=mode switch{SmokeMode.Fine=>1,SmokeMode.Meter=>4,_=>0};
        if(pitch!=0) InitDense();
        else if(half==16)
        {
            for(int x=-16;x<16;x+=16) for(int y=0;y<32;y+=16) for(int z=-16;z<16;z+=16)
                Root(new(x,y,z));
            if(mode==SmokeMode.Halo) foreach(var root in roots.Values) Split(root);
            Connect();
        }
        if(occupancy.HasValue) Replace(occupancy.Value);
        PeakRecords=Records;
    }

    public void Replace(OccupancyView view)
    {
        if(half!=16) throw new InvalidOperationException("Extension must be known clear");
        if(view.Lattice.GetCellSize(view.Lattice.MaxDepth)!=new DomainPoint(1,1,1))
            throw new InvalidOperationException("Expected meter geometry");
        HashSet<GridPoint> next=[];
        for(int x=-4;x<4;x++) for(int y=0;y<8;y++) for(int z=-4;z<4;z++)
        {
            GridPoint p=new(x,y,z);
            switch(view.GetCell(p))
            {
                case PointOccupancy.Occupied:next.Add(p);break;
                case PointOccupancy.Empty:break;
                default:throw new InvalidOperationException("Unresolved occupancy");
            }
        }
        foreach(var e in emitters.Values)
            if(next.Contains(e.P.Meter)) throw new InvalidOperationException("Remove covered emitter first");
        if(boundary!=null)foreach(var tile in boundary.Tiles)
            if(next.Contains(tile.P.Meter))throw new InvalidOperationException("Close covered outlet first");
        Invalidate();solids=next;geometry=view;
        if(pitch!=0)
        {
            for(int i=0;i<mass.Length;i++)
                if(blocked[i]=next.Contains(Position(i).Meter)){displaced+=mass[i];mass[i]=0;}
            return;
        }
        foreach(var root in roots.Values)
        {
            var p=root.P;
            bool mixed=false;
            for(int i=0;i<64;i++) if(next.Contains(Child(p,i,4).Meter)){mixed=true;break;}
            if(mixed && root.Kids==null) Split(root);
            if(root.Kids==null) continue;
            foreach(var cube in root.Kids)
            {
                cube.Solid=next.Contains(cube.P.Meter);
                if(!cube.Solid) continue;
                if(cube.Kids!=null)
                {
                    foreach(var n in cube.Kids) displaced+=n.M;
                    sites-=cube.Kids.Length;cube.Kids=null;
                }
                displaced+=cube.M;cube.M=0;
            }
        }
        dirty=true;Connect();
    }

    public void Set(int id,Site p,double rate)
    {
        if(!double.IsFinite(rate)||rate<0 || rate>1000 || p.X< -half||p.X>=half||p.Y<0||p.Y>=32||
            p.Z< -16||p.Z>=16||solids.Contains(p.Meter)) throw new ArgumentOutOfRangeException();
        if(!emitters.ContainsKey(id) && Sources>=128) throw new InvalidOperationException("Source cap");
        emitters[id]=(p,rate);
    }
    public bool Remove(int id)=>emitters.Remove(id);

    double Limit(int h)
    {
        double maxRise=Temperature==null?Rise:Rise*Math.Max(1,Influence(Temperature.MaximumCelsius));
        if(Drift!=null)return .8/(4*(maxRise+Drift.OutgoingBound)+16*(.88*Spread+.18+(ShearMixing?.36:0)));
        if(boundary!=null)return .8/(4*(maxRise+(boundary.Law==Discharge.Local?1.2:0))+16*(.88*Spread+.18));
        double length=h*.25;
        return .8/(maxRise/length+(.88*Spread+.18)/(length*length));
    }

    public void Advance(double duration)
    {
        if(!(duration>0 && Seconds+duration<=1200.00000001 && Rise>=0 && Rise<=4 && Spread>=0 &&
            Spread<=3 && Decay>=0 && Decay<=4)) throw new ArgumentOutOfRangeException();
        double end=Seconds+duration;
        while(end-Seconds>1e-12)
        {
            if(++Steps>100000 || Evaluations>12_000_000_000L) throw new InvalidOperationException("Step budget");
            plane=lower=cross=down=back=fall=feed=lift=0;
            if(pitch==0) Prepare();
            double dt=LastStep=Math.Min(end-Seconds,Limit(pitch==0?minimum:pitch));
            if(pitch!=0)DenseFlux(dt);
            if(ProbeY.HasValue){UpAtLayer+=plane*dt;UpAtStream+=lower*dt;Across+=cross*dt;
                DownLayer+=down*dt;DownStream+=fall*dt;BackAcross+=back*dt;Feed+=feed*dt;Lift+=lift*dt;}
            ExteriorStep(dt);
            long t=Start();
            if(pitch!=0)ApplyDense();
            else
            {
                foreach(var n in leaves)
                {
                    if(vent&&Drift!=null&&n.M>0)
                    {
                        double sideExit=SideRate(n.P,n.H,n.Height,n.C);
                        n.Change-=sideExit;escaped+=dt*sideExit;
                    }
                    n.M+=dt*n.Change;
                    if(vent && n.P.Y+n.Height==32)
                    {
                        double loss=dt*(n.C==0?Rise:LocalRise(n.P,n.H,n.Height))*n.C*n.Area;
                        escaped+=loss;n.M-=loss;
                        if(loss>0){Transfers++;n.Active=true;}
                    }
                    Require(n.M);
                }
            }
            End(Phase.Commit,t);
            t=Start();
            double keep=Math.Exp(-Decay*dt);
            if(Decay>0)
            {
                if(pitch!=0) for(int i=0;i<mass.Length;i++) Lose(ref mass[i],keep);
                else foreach(var n in leaves) Lose(ref n.M,keep);
            }
            End(Phase.Decay,t);
            t=Start();
            double deposit=Decay*dt<1e-6?dt*(1-Decay*dt/2+Decay*dt*Decay*dt/6):(1-keep)/Decay;
            for(int i=0;i<Sources;i++)
            {
                var (p,q)=emitters.Values[i];
                issued+=q*dt;decayed+=q*(dt-deposit);
                if(pitch!=0){mass[Index(p)]+=q*deposit;if(q>0) active[Index(p)]=true;}
                else if(q>0){var n=Find(p)!;n.M+=q*deposit;n.Active=true;}
            }
            End(Phase.Source,t);
            Seconds+=dt;
            if(Decay>0 && Sources==0 && Total()<1e-7)
            {
                retired+=Total();
                if(boundary!=null)ClearExterior(boundary);
                if(pitch!=0) Array.Clear(mass);
                else foreach(var n in leaves) n.M=0;
            }
            if(pitch==0 && Seconds+1e-10>=nextMerge){Merge();nextMerge+=.5;}
        }
        Seconds=end;
    }
    static void Require(double m)
    {
        if(!(m>=0 && double.IsFinite(m))) throw new ArithmeticException("Negative or nonfinite mass");
    }
    void Lose(ref double m,double keep){double old=m;m*=keep;decayed+=old-m;}
    double Total()
    {
        double total=0;
        if(pitch!=0) foreach(double m in mass) total+=m;
        else foreach(var n in leaves) total+=n.M;
        if(boundary!=null)foreach(double m in boundary.Mass)total+=m;
        return total;
    }
    public SmokeView Publish()
    {
        var cells=new SmokeCell[Records];
        int slot=0;
        if(pitch!=0)
        {
            for(int i=0;i<mass.Length;i++) if(!blocked[i])
                cells[slot++]=new(Position(i),pitch,mass[i],active[i],false,false);
        }
        else foreach(var n in leaves)
            cells[slot++]=new(n.P,n.H,n.M,n.Active,Seconds-n.Born<.5 && n.H<16,n.Eligible,n.Slab);
        return new(cells,solids,half,pitch,new(initial,issued,imported,escaped,decayed,displaced,retired,Total()),Seconds,geometry,boundary?.Publish());
    }
}
