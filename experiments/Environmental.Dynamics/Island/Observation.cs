namespace IslandLab;

// Held frames copy the observations. No reference to evolving arrays or an implicit latest clock.
readonly record struct Reading(Cover Material, double GroundHeight, double LayerCentre,
    double SurfaceC, double Solar, double? Evaporation, double? Rain, double? Accumulation,
    double Store, double AirC, double U, double V, double W, double AnomalyPa, double? Vapour,
    double? Humidity, double? Cloud, double? Lake)
{
    public double Speed => Sqrt(U*U+V*V);
    public double? Toward => Speed==0 ? null : (Atan2(U,V)*180/PI+360)%360;
}
sealed class Frame
{
    // Per horizontal column: six surface fields followed by nine values for each layer.
    public readonly Scene S;
    public readonly double Time;
    readonly int[] bottom;
    readonly Cover[] type;
    readonly double[] values;
    int Stride => 6+9*S.Layers;
    public long Bytes => values.LongLength*8+8L*S.Area;
    public Frame(Atmosphere a)
    {
        S=a.S; Time=a.Time;
        bottom=(int[])a.Bottom.Clone(); type=(Cover[])a.Type.Clone();
        values=new double[Stride*S.Area];
        for(int j=0;j<S.Area;j++)
        {
            int p=j*Stride;
            values[p]=a.Ground[j]-273.15;
            values[p+1]=a.Sunlight[j];
            if(a.S.Moist)
            {
                values[p+2]=a.Evap[j]*3600;
                values[p+3]=a.RainRate[j]*3600;
                values[p+4]=a.Rainfall[j];
            }
            values[p+5]=a.Store[j];
            for(int k=bottom[j];k<S.Layers;k++)
            {
                int i=j+k*S.Area, h=p+6+k*9;
                values[h]=a.Air(i)-273.15;
                values[h+1]=a.X(i); values[h+2]=a.Y(i); values[h+3]=a.Z(i);
                values[h+4]=a.Pressure[i];
                if(!a.S.Moist) continue;
                values[h+5]=a.Vapour[i]*1000;
                values[h+6]=a.Vapour[i]*100/Exchange.Saturation(a.Air(i),a.Height(k));
                values[h+7]=a.Cloud[i]*1000;
                values[h+8]=a.Tag[i]*1000;
            }
        }
    }

    public Reading? Sample(double x,double y,double z,double at)
    {
        int j=S.Index(x,y);
        if(at!=Time || j<0) return null;
        int k=ObservationAxis.Cell(z,0,S.Ceiling,S.Dz,S.Layers);
        if(k<bottom[j])return null;
        int p=j*Stride, h=p+6+k*9;
        double? Moist(int i) => S.Moist?values[i]:null;
        return new(type[j],bottom[j]*S.Dz,(k+.5)*S.Dz,values[p],values[p+1],Moist(p+2),
            S.Rain?values[p+3]:null,S.Rain?values[p+4]:null,values[p+5],values[h],
            values[h+1],values[h+2],values[h+3],values[h+4],Moist(h+5),Moist(h+6),Moist(h+7),Moist(h+8));
    }

    // Integer encoding is only used by the browser. No clipping. Solid samples are masked by bottom.
    public void Write(BinaryWriter writer)
    {
        for(int j=0;j<S.Area;j++)
        for(int k=0;k<Stride;k++)
        {
            int multiplier=k<6 ? k switch { 0=>100,1=>10,2 or 3 or 4=>100000,_=>1000 } :
                ((k-6)%9) switch {0 or 4 or 6=>100,1 or 2 or 3=>10000,_=>100000};
            writer.Write(checked((int)Round(values[j*Stride+k]*multiplier)));
        }
    }
}
