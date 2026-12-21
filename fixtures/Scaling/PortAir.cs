using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

// Thermal-independent air partition on the published one-metre lattice.
// Only the lift and its address map have a slot at every fine cell.
internal sealed partial class PortAir
{
    internal readonly record struct Leaf(int Cell,int Width,Vector3 Velocity);
    readonly record struct Tile(int Cell,int Axis,int Width);
    internal readonly OccupancyView Geometry;
    internal readonly ThermalGrid Domain;
    internal readonly WeatherResponse Wind;
    internal readonly int Axis;
    internal readonly int[] Owner;
    internal readonly List<Leaf> Leaves=[];
    internal readonly double[] Imbalance;
    internal readonly List<AirFace> Rates=[];
    internal readonly PortSolve Solve;
    internal readonly long WindTicks,PartitionTicks,ProjectionTicks,LiftTicks,BoundaryTicks;
    internal readonly long WindQueries,WindClasses,WindReads,WindWrites,Temporary;
    internal long Samples,Classes,Reads,Coarse,Mixed,Variation,InteriorLinks,Ports,PatchSolves,PatchIterations;
    internal double PortIn,PortOut,Peak,MaxRate,TileError;
    readonly int w,h,plane;
    readonly int[] stride;
    readonly bool adaptive;
    readonly record struct Local(int A,int B,int Axis);
    static readonly Local[] LocalLinks=LocalFaces();

    internal PortAir(WebCase scene,ThermalGrid domain,int axis,bool adaptive,bool adjustable=false,
        bool sealedEnds=false,bool stop=false,int cap=1400,int transfer=0,int circuit=0)
    {
        Domain=domain;
        Geometry=scene.Geometry;
        Axis=axis;
        this.adaptive=adaptive;
        w=domain.Width;h=domain.Height;plane=w*h;
        stride=[1,w,plane];
        if(domain.Count>131072 || domain.CellMetres!=1 || ((w|h|domain.Depth)&3)!=0 ||
            ((domain.Origin.X|domain.Origin.Y|domain.Origin.Z)&3)!=0 || Math.Abs(axis)!=1)
            throw new ArgumentException("Unsupported air domain");
        long t=Stopwatch.GetTimestamp();
        var input=scene with{Box=scene.Box with{Axis=axis}};
        Wind=new(input,16,4,1,out var work,out long temporary,out _);
        if(!Wind.Resolved || !Wind.Matches(input,16,1)) throw new InvalidOperationException("Wind unavailable");
        WindQueries=work.Queries;WindClasses=work.Classified;WindReads=work.FineReads;
        WindWrites=work.Writes;Temporary=temporary;
        WindTicks=Stopwatch.GetTimestamp()-t;
        t=Stopwatch.GetTimestamp();
        Owner=new int[domain.Count];
        Array.Fill(Owner,-1);
        Partition(Wind.Acquire(1),scene.Box.Width==8);
        var links=new List<PortLink>();
        var tiles=new List<Tile>();
        for(int a=0;a<Leaves.Count;a++)
        {
            var v=Leaves[a];
            int i=v.Cell;
            for(int k=0;k<3;k++)
            {
                int end=k==0?w:k==1?h:domain.Depth;
                if(i/stride[k]%end+v.Width==end) continue;
                int neighbor=i+v.Width*stride[k];
                int first=Owner[neighbor];
                int side=v.Width==4 && first>=0 && Leaves[first].Width==4?4:1;
                for(int z=0;z<v.Width;z+=side)
                for(int y=0;y<v.Width;y+=side)
                {
                    int j=neighbor+Across(k,y,z);
                    int b=Owner[j];
                    if(b<0) continue;
                    var u=Leaves[b];
                    double area=side*side;
                    double rate=stop?0:area*((double)v.Velocity[k]+u.Velocity[k])*.5;
                    links.Add(new(a,b,area*2/(v.Width+u.Width),rate));
                    tiles.Add(new(j-stride[k],k,side));
                }
            }
        }
        InteriorLinks=links.Count;
        PartitionTicks=Stopwatch.GetTimestamp()-t;
        t=Stopwatch.GetTimestamp();
        if(!sealedEnds)
        for(int a=0;a<Leaves.Count;a++)
        {
            var v=Leaves[a];
            int x=v.Cell%w;
            int sign=x==0?-1:x+v.Width==w?1:0;
            if(sign==0) continue;
            double area=v.Width*v.Width;
            double q=sign*area*(stop?0:adjustable?v.Velocity.X:(double)axis/(h*domain.Depth));
            links.Add(new(a,-1,adjustable?area*2/v.Width:0,q));
            tiles.Add(new(v.Cell+(sign<0?0:v.Width-1),sign<0?-1:0,v.Width));
        }
        Ports=links.Count-InteriorLinks;
        BoundaryTicks=Stopwatch.GetTimestamp()-t;
        t=Stopwatch.GetTimestamp();
        var edges=links.ToArray();
        if(circuit!=0)
        {
            if(!stop || adaptive || w!=8 || h!=4 || domain.Depth!=4 || Math.Abs(circuit)!=1)
                throw new ArgumentException("Requires the fine closed test circuit");
            // Known divergence-free rectangle, mirrored by changing its sign.
            for(int i=0;i<edges.Length;i++)
            {
                var tile=tiles[i];
                double q=(tile.Cell,tile.Axis) switch{(3,0) or (4,1)=>circuit,(11,0) or (3,1)=>-circuit,_=>0};
                edges[i]=edges[i] with{Q=q};
            }
        }
        Solve=PortProjection.Balance(Leaves.Count,edges,cap);
        ProjectionTicks=Stopwatch.GetTimestamp()-t;
        t=Stopwatch.GetTimestamp();
        if(transfer!=0)
        {
            Method=transfer;
            Imbalance=[];
            KeepConnections(tiles,edges);
            LiftTicks=Stopwatch.GetTimestamp()-t;
            return;
        }
        Imbalance=new double[domain.Count];
        Lift(tiles,edges);
        if(!adjustable && !sealedEnds && !stop &&
            (Math.Abs(PortIn-1)>1e-9 || Math.Abs(PortOut-1)>1e-9))
            throw new InvalidOperationException("Prescribed port changed");
        LiftTicks=Stopwatch.GetTimestamp()-t;
    }

    int Across(int k,int u,int v)=>u*stride[(k+1)%3]+v*stride[(k+2)%3];
    void Partition(WeatherView view,bool channel)
    {
        var g=Domain;
        Vector3 Read(int x,int y,int z)
        {
            var s=view.Sample(HeatExperiment.Point(g.Center(x,y,z)));
            Samples++;
            if(s.State<=SpatialLab.Flow.AirState.Solid || !float.IsFinite(s.Velocity.LengthSquared()))
                throw new InvalidOperationException("Invalid air sample");
            return s.Velocity;
        }
        int size=adaptive?4:1;
        for(int z=0;z<g.Depth;z+=size)
        for(int y=0;y<h;y+=size)
        for(int x=0;x<w;x+=size)
        {
            int i=g.Index(x,y,z);
            var o=new GridPoint(g.Origin.X+x,g.Origin.Y+y,g.Origin.Z+z);
            bool mixed=false;
            if(adaptive)
            {
                var l=Geometry.Lattice;
                var region=Geometry.Classify(l.ResolveFinest(o,l.MaxDepth-2));
                Classes++;
                if(region.Stop!=QueryStop.Complete) throw new InvalidOperationException("Unavailable region");
                if(region.Occupancy==RegionOccupancy.Full) continue;
                if(region.Occupancy is not (RegionOccupancy.Empty or RegionOccupancy.Mixed))
                    throw new InvalidOperationException("Unknown region");
                mixed=region.Occupancy==RegionOccupancy.Mixed;
                if(mixed) Mixed++;
                bool near=channel?o.X is -4 or 0:
                    o.X is -20 or -16 or -12 && o.Y==0 && o.Z==-4;
                if(!mixed && !near)
                {
                    Vector3 sum=default,low=new(float.PositiveInfinity),high=new(float.NegativeInfinity);
                    for(int n=0;n<8;n++)
                    {
                        var v=Read(x+3*(n&1),y+3*((n>>1)&1),z+3*(n>>2));
                        sum+=v;
                        low=Vector3.Min(low,v);high=Vector3.Max(high,v);
                    }
                    if((high-low).Length()<=.5)
                    {
                        for(int j=0;j<64;j++) Owner[i+Offset(j)]=Leaves.Count;
                        Leaves.Add(new(i,4,sum/8));
                        Coarse++;
                        continue;
                    }
                    Variation++;
                }
            }
            for(int j=0;j<size*size*size;j++)
            {
                int dx=j&3,dy=(j>>2)&3,dz=j>>4;
                if(!adaptive || mixed)
                {
                    Reads++;
                    var occ=Geometry.GetCell(new(o.X+dx,o.Y+dy,o.Z+dz));
                    if(occ==PointOccupancy.Occupied) continue;
                    if(occ!=PointOccupancy.Empty) throw new InvalidOperationException("Unavailable point");
                }
                Owner[i+Offset(j)]=Leaves.Count;
                Leaves.Add(new(i+Offset(j),1,Read(x+dx,y+dy,z+dz)));
            }
        }
    }
    int Offset(int j)=>(j&3)+((j>>2)&3)*w+(j>>4)*plane;
    static Local[] LocalFaces()
    {
        var result=new List<Local>();
        for(int i=0;i<64;i++)
        for(int k=0;k<3;k++)
            if(((i>>(2*k))&3)<3) result.Add(new(i,i+(1<<(2*k)),k));
        return result.ToArray();
    }

    void Lift(List<Tile> tiles,PortLink[] edges)
    {
        var g=Domain;
        var q=new double[g.Count*3];
        var west=new double[g.Count/w];
        double Low(int i,int k)
        {
            int d=k==0?w:k==1?h:g.Depth;
            if(i/stride[k]%d==0) return k==0?-west[i/w]:0;
            return q[3*(i-stride[k])+k];
        }
        double Net(int i)=>q[3*i]+q[3*i+1]+q[3*i+2]-Low(i,0)-Low(i,1)-Low(i,2);
        for(int a=0;a<edges.Length;a++)
        {
            var f=tiles[a];
            int k=Math.Max(0,f.Axis);
            double value=edges[a].Q/(f.Width*f.Width);
            for(int u=0;u<f.Width;u++) for(int v=0;v<f.Width;v++)
            {
                int i=f.Cell+Across(k,u,v);
                if(f.Axis<0) west[i/w]=value; else q[3*i+k]=value;
            }
        }
        var rhs=new double[64];
        var local=new PortLink[LocalLinks.Length];
        foreach(var leaf in Leaves)
        {
            if(leaf.Width==1) continue;
            int origin=leaf.Cell;
            for(int k=0;k<3;k++)
            for(int u=0;u<4;u++) for(int v=0;v<4;v++)
            {
                int i=origin+Across(k,u,v);
                double low=Low(i,k),high=q[3*(i+3*stride[k])+k];
                for(int j=0;j<3;j++) q[3*(i+j*stride[k])+k]=low+(high-low)*((j+1)*.25);
            }
            double peak=0;
            for(int j=0;j<64;j++) peak=Math.Max(peak,Math.Abs(rhs[j]=Net(origin+Offset(j))));
            if(peak<=1e-11) continue;
            // Local unknowns are increments on the 144 strictly internal faces.
            for(int j=0;j<local.Length;j++) local[j]=new(LocalLinks[j].A,LocalLinks[j].B,1,0);
            var solve=PortProjection.Balance(64,local,128,rhs);
            PatchSolves++;
            PatchIterations+=solve.Iterations;
            for(int j=0;j<local.Length;j++)
                q[3*(origin+Offset(local[j].A))+LocalLinks[j].Axis]+=local[j].Q;
        }
        for(int a=0;a<edges.Length;a++)
        {
            var tile=tiles[a];int k=Math.Max(0,tile.Axis);
            double actual=0;
            for(int u=0;u<tile.Width;u++) for(int v=0;v<tile.Width;v++)
            {
                int i=tile.Cell+Across(k,u,v);
                actual+=tile.Axis<0?west[i/w]:q[3*i+k];
            }
            TileError=Math.Max(TileError,Math.Abs(actual-edges[a].Q));
        }
        void Emit(int a,int b,int axis,double rate)
        {
            if(rate==0) return;
            if(Owner[a]<0 || b>=0 && Owner[b]<0) throw new InvalidOperationException("Leak");
            MaxRate=Math.Max(MaxRate,Math.Abs(rate));
            Rates.Add(new(a,b,axis,rate));
            Imbalance[a]+=rate;
            if(b>=0) Imbalance[b]-=rate;
            else if(rate<0) PortIn-=rate;
            else PortOut+=rate;
        }
        for(int i=0;i<g.Count;i++)
        {
            if(i%w==0) Emit(i,-1,-1,west[i/w]);
            Emit(i,i%w==w-1?-1:i+1,1,q[3*i]);
            Emit(i,i+w,2,q[3*i+1]);
            Emit(i,i+plane,3,q[3*i+2]);
        }
        foreach(double r in Imbalance) Peak=Math.Max(Peak,Math.Abs(r));
        if(!(Math.Max(Peak,TileError)<=1e-9)) throw new InvalidOperationException("Fine imbalance");
    }

    internal AirFlux Bind(HeatExperiment e)
    {
        var g=e.Grid;
        if(Method!=0) throw new InvalidOperationException("Use consumer binding");
        if(!Geometry.SharesPublicationWith(e.Field.Materials.Geometry) || g.Origin!=Domain.Origin ||
            (g.Width,g.Height,g.Depth,g.CellMetres)!=(w,h,Domain.Depth,1))
            throw new InvalidOperationException("Incompatible thermal input");
        for(int i=0;i<Owner.Length;i++)
            if((Owner[i]<0)!=e.Field.Materials.Occupied[i]) throw new InvalidOperationException("Material mismatch");
        return new(e.Field.Materials,Rates,3*g.Count+g.Count/w);
    }
}
