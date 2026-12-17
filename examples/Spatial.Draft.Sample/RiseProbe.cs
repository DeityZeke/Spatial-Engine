using static SpatialLab.Draft.Atmosphere;
using SpatialLab.Smoke;

internal static partial class Program
{
    static object RiseProbe()
    {
        List<object> rows=[];
        foreach(int speed in new[]{2,6,8,12})
        foreach(string pos in new[]{"base","inside","inlet","outlet","side"})
        {
            if(speed!=8&&pos is not ("base" or "inside"))continue;
            var f=Empty(3);
            f.Bind(Discharge.Passive,Ports("low"));
            f.Acquire(new Local(f.Support,"low",speed));f.Advance(.25);
            SetSource(f,pos,true);
            Advance(f,240);
            double first=f.EastExport,weighted=0,mass=0;
            for(int k=0;k<60;k++)
            {
                Advance(f,4);
                var v=f.Publish();
                for(int x=-16;x<16;x++)for(int z=-4;z<4;z++)for(int y=4;y<8;y++)
                {
                    v.Read(new(x,y,z),out var a);v.Read(new(x,y+1,z),out var b);
                    double m=a.Concentration/64;
                    weighted+=m*1.5/(1+b.Concentration/1.5);mass+=m;
                }
            }
            Expand(f.Publish());
            rows.Add(new{pos,speed,rise=weighted/mass,stream=mass/60,capture=f.EastExport/24,late=(f.EastExport-first)/12});
            Guard();
        }
        return rows;
    }
}
