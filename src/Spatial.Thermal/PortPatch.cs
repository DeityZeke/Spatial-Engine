namespace SpatialLab.Thermal;

// Single controlled 3C transport step. The patch has zero conductivity and no
// active heater during this step. All entering reservoir air is at 20 C.
public sealed partial class RefinedThermalField
{
    internal (double Limit,double Boundary,double ToReceiver,int Transfers) PatchTransfer(
        ThermalGrid fine,OccupancyView geometry,IReadOnlyList<AirFace> faces,DomainPoint receiver,double dt)
    {
        if(!_geometry.SharesPublicationWith(geometry) || fine.Origin!=Grid.Origin ||
            fine.CellMetres!=1 || fine.Width!=4*Grid.Width || fine.Height!=4*Grid.Height ||
            fine.Depth!=4*Grid.Depth || SourceCount!=0 || _air.Conductivity!=0 || _solid.Conductivity!=0)
            throw new InvalidOperationException("Patch input");
        (int block,int slot) Address(int i)
        {
            if(i==-1) return (-1,0);
            int x=i%fine.Width,y=i/fine.Width%fine.Height,z=i/(fine.Width*fine.Height);
            int b=Grid.Index(x/4,y/4,z/4),j=(x&3)+4*(y&3)+16*(z&3);
            if(((_blocks[b].Mask>>j)&1)!=0) throw new InvalidOperationException("Solid patch face");
            return (b,_blocks[b].Slot(j));
        }
        var target=Address(fine.Locate(receiver));
        double limit=StableSeconds;
        foreach(var b in _blocks) Array.Clear(b.Next);
        foreach(var f in faces)
        {
            var a=Address(f.A);var b=Address(f.B);
            if(a==b) continue;
            var donor=f.Q>0?a:b;
            if(donor.block>=0) _blocks[donor.block].Next[donor.slot]+=Math.Abs(f.Q);
        }
        foreach(var b in _blocks)
        for(int j=0;j<b.Energy.Length;j++)
        {
            if(b.Next[j]>0) limit=Math.Min(limit,.8*(b.Fine?1:64)/b.Next[j]);
            b.Next[j]=b.Energy[j];
        }
        if(dt==0) return (limit,0,0,0);
        if(!(dt>0 && dt<=limit)) throw new ArgumentOutOfRangeException(nameof(dt));
        double external=0,received=0;
        int transfers=0;
        foreach(var f in faces)
        {
            var a=Address(f.A);var b=Address(f.B);
            if(a==b) continue;
            var donor=f.Q>0?a:b;
            var dest=f.Q>0?b:a;
            double j=0;
            if(donor.block>=0)
            {
                var source=_blocks[donor.block];
                j=Math.Abs(f.Q)*dt*source.Energy[donor.slot]/(source.Fine?1:64);
                source.Next[donor.slot]-=j;
            }
            if(dest.block>=0) _blocks[dest.block].Next[dest.slot]+=j;
            else external-=j;
            if(dest==target) received+=j;
            transfers++;
        }
        if(external!=0) throw new InvalidOperationException("Fixture requires zero excess at ports");
        foreach(var b in _blocks) (b.Energy,b.Next)=(b.Next,b.Energy);
        SimulationSeconds+=dt;
        Substeps++;
        _dirty=true;
        return (limit,external,received,transfers);
    }
}
