using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{
    static double[] Expand(SmokeView view,out int[] size)
    {
        var a=new double[32768];size=new int[32768];
        foreach(var c in view.Cells)
        {
            for(int z=c.P.Z+16;z<c.P.Z+16+c.H;z++)
            for(int y=c.P.Y;y<c.P.Y+c.Height;y++)
            for(int x=c.P.X+16;x<c.P.X+16+c.H;x++)
            {
                int i=x+32*y+1024*z;
                if(size[i]!=0) throw new ArithmeticException("overlapping leaves");
                size[i]=c.Slab?-4:c.H;a[i]=c.Concentration;
            }
        }
        return a;
    }
    static OccupancyView Shelf()
    {
        var w=new OccupancyWorld(new(4,4,4,4));
        for(int x=-4;x<4;x++) for(int z=-4;z<4;z++)
        {
            if(x>=-3 && x<2 && z>=-2 && z<2) w.StageCell(new(x,3,z),true);
            if(x< -1) w.StageCell(new(x,5,z),true);
            if(x==1) w.StageCell(new(x,7,z),true);
            if(x==3 || x==2 && z!=0) w.StageCell(new(x,4,z),true);
        }
        return w.Publish();
    }
    static void Integrated()
    {
        List<object> rows=[];
        var fixture=task=="features"?Shelf():(OccupancyView?)null;
        bool open=task=="plume";
        var fields=Enum.GetValues<SmokeMode>().Select(m=>new SmokeField(m,open,occupancy:fixture,diagnostics:true)).ToArray();
        var hits=new int[4];var clears=new int[4];
        foreach(var f in fields) Source(f);
        int duration=fixture.HasValue?16:open?12:76;
        for(int second=1;second<=duration;second++)
        {
            double[] fine=[];
            double center=0,depth=0;
            for(int d=0;d<4;d++)
            {
                var f=fields[d];
                if(second==49) Off(f);
                if(second==53) f.Decay=1;
                if(fixture.HasValue && second==5) Source(f,10);
                if(fixture.HasValue && second==9) Off(f);
                for(int k=0;k<40;k++) f.Advance(.025);
                var v=f.Publish();
                double ledger=Audit(v);
                Check(Math.Abs(v.Ledger.Emitted-2*Math.Min(second,fixture.HasValue?8:48))<1e-9,"lifetime");
                var a=Expand(v,out var h);
                if(d==0) fine=a;
                double cx=0,cy=0,cz=0,r2=0,peak=0,sum=0,topSq=0,mae=0,local=0,seam=0,seamScale=0;
                double[] profile=new double[32],cover=new double[32];
                int[] count=new int[32];
                int floor=0,outside=0;
                int active=0;
                foreach(var c in v.Cells) if(c.Active)active++;
                for(int i=0;i<a.Length;i++)
                {
                    if(h[i]==0){Check(a[i]==0 && fine[i]==0,"solid");continue;}
                    double x=(i%32-15.5)/4,z=(i/1024-15.5)/4;
                    int y=i/32%32;
                    double c=a[i],err=Math.Abs(c-fine[i]);
                    mae+=err;local=Math.Max(local,err);
                    void Seam(int b)
                    {
                        if(h[b]==0||h[b]==h[i]) return;
                        seam=Math.Max(seam,Math.Max(err,Math.Abs(a[b]-fine[b])));
                        seamScale=Math.Max(seamScale,Math.Max(fine[i],fine[b]));
                    }
                    if(i%32!=31) Seam(i+1);
                    if(y!=31) Seam(i+32);
                    if(i<31744) Seam(i+1024);
                    if(y<4 && (Math.Abs(x)>1||Math.Abs(z)>1)){outside++;if(c>=.10)floor++;}
                    count[y]++;profile[y]+=c;sum+=c;
                    if(c>=.10) cover[y]++;
                    peak=Math.Max(peak,c);
                    cx+=c*x;cy+=c*(y+.5)*.25;cz+=c*z;r2+=c*(x*x+z*z);
                    if(y==31)topSq+=c*c;
                }
                double Height(double fraction)
                {
                    double m=0;
                    for(int j=0;j<32;j++){m+=profile[j];if(m>=sum*fraction)return sum==0?0:(j+.5)/4;}
                    return 8;
                }
                double p10=Height(.1),p50=Height(.5),p90=Height(.9);
                double roof=profile.Skip(28).Sum()/64;
                if(hits[d]==0 && roof>=.01) hits[d]=second;
                if(second>52 && clears[d]==0 && sum/64<.01) clears[d]=second;
                for(int j=0;j<32;j++)
                {
                    profile[j]/=Math.Max(count[j],1);cover[j]/=Math.Max(count[j],1);
                }
                double cv=profile[31]==0?0:Math.Sqrt(Math.Max(0,topSq/count[31]-profile[31]*profile[31]))/profile[31];
                double thickness=.25*cover.Reverse().TakeWhile(a=>a>=.5).Count();
                if(sum>0){cx/=sum;cy/=sum;cz/=sum;r2/=sum;}
                double spread=Math.Sqrt(Math.Max(0,r2-cx*cx-cz*cz));
                if(d==0){center=cy;depth=thickness;}
                double drift=Math.Sqrt(cx*cx+cz*cz);
                mae/=count.Sum();
                double mean=sum/count.Sum(),referenceMean=fine.Sum()/count.Sum();
                double localLimit=.2+.25*fine.Max(),seamLimit=.1+.2*seamScale,meanLimit=.015+.15*referenceMean;
                double heightError=Math.Abs(cy-center),layerError=Math.Abs(thickness-depth);
                bool accurate=mae<=meanLimit && local<=localLimit && seam<=seamLimit && heightError<=.5 && layerError<=.5;
                var below=v.Quantity(new(-12,8,-8),new(8,12,8));
                var above=v.Quantity(new(-16,16,-16),new(16,32,16));
                var left=v.Quantity(new(-4,0,-4),new(4,8,4));
                var right=v.Quantity(new(8,0,-4),new(12,8,4));
                Check(Math.Abs(sum/64-v.Ledger.Current)<1e-8,"volume integral");
                rows.Add(new{second,d,v.Ledger,error=ledger,mean,cx,cy,cz,spread,drift,p10,p50,p90,profile,cover,cv,
                    peak,roof,thickness,bottom=(double)floor/outside,mae,local,seam,seamLimit,localLimit,meanLimit,
                    heightError,layerError,accurate,below,above,left,right,f.Steps,f.Records,f.Sites,f.PeakRecords,
                    f.Links,active,f.Splits,f.Merges,f.Transfers,f.LastStep,f.Evaluations,ticks=f.Ticks.ToArray()});
            }
            Guard();
            if(second%8==0 || second==duration) Save(new{rows,hits,clears});
        }
    }
}
