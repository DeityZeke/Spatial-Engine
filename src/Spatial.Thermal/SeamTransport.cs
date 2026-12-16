namespace SpatialLab.Thermal;

public sealed partial class RefinedThermalField
{
    // Isolated periodic 8 x 4 x 4 metre control. Physical x=4 and wrap x=8
    // are distinct interfaces. All transfers read the two frozen 3C bricks.
    internal (double SeamJ,double WrapJ) SeamStep(double speed,double dt)
    {
        if(Grid.Width!=2 || Grid.Count!=2 || _blocks[0].Fine || !_blocks[1].Fine ||
            (_blocks[0].Mask|_blocks[1].Mask)!=0 || !(dt>0 && Math.Abs(speed)*dt<=.8) ||
            _air.Conductivity!=0 || !double.IsFinite(dt)) throw new InvalidOperationException();
        var coarse=_blocks[0];
        var fine=_blocks[1];
        coarse.Next[0]=coarse.Energy[0];
        fine.Energy.CopyTo(fine.Next,0);
        double seam=0,wrap=0;
        for(int row=0;row<64;row+=4)
        {
            seam+=Face(coarse,0,fine,row);
            for(int j=row;j<row+3;j++) Face(fine,j,fine,j+1);
            wrap+=Face(fine,row+3,coarse,0);
        }
        foreach(var b in _blocks) (b.Energy,b.Next)=(b.Next,b.Energy);
        Substeps++;
        SimulationSeconds+=dt;
        _dirty=true;
        return (seam,wrap);

        double Face(Block a,int i,Block b,int j)
        {
            double density=speed>0?a.Energy[i]/(a.Fine?1:64):b.Energy[j]/(b.Fine?1:64);
            double joules=speed*dt*density;
            a.Next[i]-=joules;
            b.Next[j]+=joules;
            return joules;
        }
    }
}
