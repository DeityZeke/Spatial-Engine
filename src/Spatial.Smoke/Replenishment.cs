namespace SpatialLab.Smoke;

// Gross here separates signed FACE transfers. Rise and diffusion on the
// same face already constitute one signed transfer. No simulation writes.
public readonly record struct SupplyRates(double West,double East,double North,double South,double Below,
    double Incoming,double Returning,double Through,double Back,double Mean);

public sealed partial class SmokeField
{
    public int? ObserveHatch
    {
        get;
        set { if(field!=value)Supply=default;field=value; }
    }
    public SupplyRates Supply {get;private set;}

    internal double PatchQuantity(Aperture p)
    {
        double sum=0;
        for(int i=0;i<p.Size;i++)for(int j=0;j<p.Size;j++)
        {
            var pos=p.Tile(i,j);
            sum+=pitch==0?Find(pos)!.M:mass[Index(pos)];
        }
        return sum;
    }
    SupplyRates Probe(Boundaries b,int id)
    {
        Span<double> sides=stackalloc double[5];sides.Clear();
        double inward=0,outward=0,through=0,back=0,mean=0;
        foreach(var tile in b.Tiles)
        {
            var port=b.Rates[tile.Slot].Opening;
            if(port.Id!=id||tile.Outside<0)continue;
            Site p=tile.P;
            double a=pitch==0?Find(p)!.C:mass[Index(p)]*64;
            mean+=a/(port.Size*port.Size);
            double other=b.Mass.Length==0?0:b.Mass[tile.Outside]*64;
            double q=(Rise*a/(1+other/1.5)+.36*(a-other)+(b.Law==Discharge.Local?.6*a:0))/16;
            through+=Math.Max(0,q);back+=Math.Max(0,-q);
            for(int k=0;k<5;k++)
            {
                int axis=k==4?1:k<2?0:2;
                var neighbor=p.Shift(axis,k%2==0?-1:1);
                if(neighbor.X is < -16 or >=16||neighbor.Z is < -16 or >=16||
                    k<4 && neighbor.X>=port.U&&neighbor.X<port.U+port.Size&&neighbor.Z>=port.V&&neighbor.Z<port.V+port.Size)
                    continue;
                double c,d;bool closed;
                if(pitch==0)
                {
                    var n=Find(neighbor)!;
                    if(n.Solid)continue;
                    c=n.C;d=(1+n.Size(axis))/8d;closed=n.Roof;
                }
                else
                {
                    int j=Index(neighbor);
                    if(blocked[j])continue;
                    c=mass[j]*64;d=.25;closed=k!=4&&!b.Open[(neighbor.Z+16)*32+neighbor.X+16];
                }
                double gradient=(c-a)/d;
                double transfer=(k==4?Rise*c/(1+a/1.5)+.09*gradient:
                    Spread*(closed?.22:.035+.15*Math.Min(1,(c+a)*.25))*gradient)/16;
                sides[k]+=transfer;
                inward+=Math.Max(0,transfer);outward+=Math.Max(0,-transfer);
            }
        }
        return new(sides[0],sides[1],sides[2],sides[3],sides[4],inward,outward,through,back,mean);
    }
}
