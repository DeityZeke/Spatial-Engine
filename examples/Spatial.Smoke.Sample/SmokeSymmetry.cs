using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{

    static void Symmetry()
    {
        List<object> rows=[];
        foreach(var mode in Enum.GetValues<SmokeMode>())
        {
            var a=new SmokeField(mode);var b=new SmokeField(mode);var c=new SmokeField(mode);
            Source(a,-14,-13);Source(b,14,-13);Source(c,13,-14);
            var first=new SmokeField(mode);var second=new SmokeField(mode);
            for(int i=0;i<3;i++)
            {
                Source(first,i-1,0,i+1,i);Source(second,1-i,0,3-i,2-i);
            }
            double mirror=0,rotation=0,order=0;
            for(int sec=1;sec<=8;sec++)
            {
                if(sec==4){Off(first,1);Off(second,1);}
                for(int j=0;j<40;j++)
                {
                    a.Advance(.025);b.Advance(.025);c.Advance(.025);
                    first.Advance(.025);second.Advance(.025);
                }
                var av=a.Publish();var bv=b.Publish();var cv=c.Publish();
                var f=first.Publish();var g=second.Publish();
                Audit(av);Audit(bv);Audit(cv);Audit(f);Audit(g);
                Check(f.Cells.SequenceEqual(g.Cells) && Math.Abs(f.Ledger.Emitted-6*sec+2*Math.Max(0,sec-3))<1e-9,"order");
                var u=Expand(av,out _);var v=Expand(bv,out _);var w=Expand(cv,out _);
                double xmean=0,zmean=0;
                for(int i=0;i<u.Length;i++)
                {
                    int x=i%32,y=(i/32)%32,z=i/1024;
                    mirror=Math.Max(mirror,Math.Abs(u[i]-v[i-x+31-x]));
                    rotation=Math.Max(rotation,Math.Abs(u[i]-w[31-z+32*y+1024*x]));
                    xmean+=u[i]*(x+.5);zmean+=u[i]*(z+.5);
                }
                rows.Add(new{mode,sec,mirror,rotation,order,x=xmean/u.Sum()/4-4,z=zmean/u.Sum()/4-4,
                    a.Records,first.Sources,combined=f.Ledger,peak=f.Cells.ToArray().Max(cell=>cell.Concentration)});
            }
            Save(rows);
            Check(mirror<1e-8 && rotation<1e-8,"transform");
        }
        Save(rows);
    }
}
