using static SpatialLab.Scaling.HeaterRoom;
using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void RoomAccuracy()
    {
        List<object> rows=[];
        int[] arrival=new int[5];
        var fields=Enumerable.Range(0,5).Select(m=>Create(m,true)).ToArray();
        foreach(var h in fields) h.Heater(1,First,0);
        for(int step=0;step<3600;step++)
        {
            foreach(var h in fields)
            {
                if(step==0) h.Heater(1,First,800);
                if(step==60) h.Heater(1,Second,800);
                if(step==120) h.Remove(1);
                h.Advance(.1);
            }
            if(step%10!=9) continue;
            int sec=(step+1)/10;
            if(sec>24 && sec is not (60 or 120 or 240 or 360)) continue;
            RoomBudget();
            RoomView reference=fields[0].Publish();
            var centroids=new Vector3[5];
            var box=new RoomPoint(8,8,8);
            double refA=reference.Joules(default,box),refB=reference.Joules(new(16,0,0),new(24,8,8));
            double refPeak=reference.Cells.ToArray().Max(c=>c.Temperature);
            for(int m=0;m<5;m++)
            {
                var h=fields[m];
                VerifyRoom(h);
                var v=h.Publish();
                var edge=h.Seam();
                double peak=0,trough=double.MaxValue,seam=0,local=0,sum=0,front=0;
                double cx=0,cy=0,cz=0;
                int index=0;
                foreach(var c in v.Cells)
                {
                    double temp=c.Temperature;
                    peak=Math.Max(peak,temp);trough=Math.Min(trough,temp);
                    cx+=(c.P.X+.5*c.H)*.25*c.Energy;
                    cy+=(c.P.Y+.5*c.H)*.25*c.Energy;
                    cz+=(c.P.Z+.5*c.H)*.25*c.Energy;
                    for(int z=c.P.Z;z<c.P.Z+c.H;z++)
                    for(int y=c.P.Y;y<c.P.Y+c.H;y++)
                    for(int x=c.P.X;x<c.P.X+c.H;x++)
                    {
                        double diff=Math.Abs(temp-reference.Sample(new(x,y,z)));
                        sum+=diff*diff;
                        if(y<8 && z<8 && (x<8 || x is >=16 and <24)) local=Math.Max(local,diff);
                        if(edge[index]) seam=Math.Max(seam,diff);
                        if(y==3 && z==3 && temp>20.05) front=Math.Max(front,(x+.5)*.25);
                    }
                    index++;
                }
                double joules=h.Energy;
                centroids[m]=new((float)(cx/joules),(float)(cy/joules),(float)(cz/joules));
                double centroid=Vector3.Distance(centroids[0],centroids[m]);
                double probe=v.Sample(new(6,3,3));
                if(probe>20.05 && arrival[m]==0) arrival[m]=sec;
                double a=v.Joules(default,box),b=v.Joules(new(16,0,0),new(24,8,8));
                double peakError=Math.Abs(peak-refPeak),localCap=Math.Max(.15,.15*(refPeak-20));
                rows.Add(new{m,sec,peak,trough,probe,front,peakError,local,seam,centroid,center=centroids[m],
                    rms=Math.Sqrt(sum/32768),a,b,refA,refB,localCap,
                    pass=new{peak=peakError<=Math.Max(.1,.1*(refPeak-20)),local=local<=localCap,seam=seam<=localCap,
                        centroid=centroid<=Math.Max(.1,.05*centroids[0].Length()),
                        a=Math.Abs(a-refA)<=Math.Max(50,.1*refA),b=Math.Abs(b-refB)<=Math.Max(50,.1*refB)},
                    detail=Detail(h),ticks=h.Ticks.ToArray()});
            }
        }
        var arrivalPass=arrival.Select(i=>i>0 && arrival[0]>0 && Math.Abs(i-arrival[0])<=Math.Max(1,.2*arrival[0])).ToArray();
        Save("roomAccuracy",new{checks,rows,arrival,arrivalPass,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"ROOM ACCURACY {checks}");
    }

    static void RoomSlab()
    {
        List<object> rows=[];
        var original=new RefinementFixture("localized");
        double[] reference=new double[131072];
        double fineMean=0,coarseMean=0;
        foreach(string key in new[]{"fine","coarse","patch","C2","C4"})
        {
            RoomBudget();
            long start=Stopwatch.GetTimestamp();
            ThermalField? dense=null;
            RefinedThermalField? patch=null;
            RoomHeat? heat=null;
            if(key is "fine" or "coarse") dense=original.Dense(key=="fine"?1:4);
            else if(key=="patch") patch=original.Refined(1);
            else
            {
                heat=new(key=="C2"?2:4,new(-128,-32,-128),new(128,96,128),original.Geometry.Acquire(),4,
                    empty:original.Empty,solid:original.Solid);
                if(key=="C2")
                {
                    for(int z=-16;z<=16;z+=16)
                    for(int y=-16;y<=16;y+=16)
                    for(int x=-32;x<=0;x+=16) heat.Refine(new(x,y,z),4,true);
                    heat.Refine(new(-16,0,0),4);
                }
                for(int i=0;i<64;i++) heat.Heater(i,new(-16+4*(i%4),i/4%4*4,i/16*4),100);
            }
            long ready=Stopwatch.GetTimestamp();
            for(int i=0;i<48;i++)
            {
                if(dense!=null) dense.Advance(1);
                else if(patch!=null) patch.Advance(1);
                else heat!.Advance(1);
            }
            long end=Stopwatch.GetTimestamp();
            var d=dense?.Publish();
            var p=patch?.Publish();
            var v=heat?.Publish();
            long published=Stopwatch.GetTimestamp();
            double mean=0,max=0,seam=0,sum=0,line=0;
            int[] widths=new int[reference.Length];
            double[] errors=new double[reference.Length];
            int records=dense?.Grid.Count??patch?.LeafCount??heat!.Count;
            if(v!=null)
                foreach(var cell in v.Cells)
                for(int z=0;z<cell.H/4;z++)
                for(int y=0;y<cell.H/4;y++)
                for(int x=0;x<cell.H/4;x++)
                    widths[cell.P.X/4+32+x+64*(cell.P.Y/4+8+y+32*(cell.P.Z/4+32+z))]=cell.H/4;
            for(int i=0;i<reference.Length;i++)
            {
                int x=i%64-32,y=i/64%32-8,z=i/2048-32;
                DomainPoint pos=new(x+.5,y+.5,z+.5);
                double sample=d?.Sample(pos)??p?.Sample(pos)??v!.Sample(new(x*4,y*4,z*4));
                if(v==null) widths[i]=p?.CellMetresAt(pos)??dense!.Grid.CellMetres;
                if(key=="fine") reference[i]=sample;
                if(x is >=-4 and <0 && y is >=0 and <4 && z is >=0 and <4) mean+=sample/64;
                double diff=errors[i]=Math.Abs(sample-reference[i]);
                if(x is >=-8 and <4 && y is >=-4 and <8 && z is >=-4 and <8) max=Math.Max(max,diff);
                if(y==1 && z==1 && x is >=-12 and <12) line=Math.Max(line,diff);
                sum+=diff*diff;
            }
            for(int i=0;i<reference.Length;i++)
            {
                void Compare(int j)
                {
                    if(widths[i]!=widths[j]) seam=Math.Max(seam,Math.Max(errors[i],errors[j]));
                }
                if(i%64>0) Compare(i-1);
                if(i/64%32>0) Compare(i-64);
                if(i>=2048) Compare(i-2048);
            }
            if(key=="fine") fineMean=mean;
            if(key=="coarse") coarseMean=mean;
            double residual=d?.Measure().ResidualJ??p?.Measure().ResidualJ??heat!.Residual;
            Check(Math.Abs(residual)<=.0003072,"3C ledger");
            rows.Add(new{key,records,mean,recovery=key=="fine"?1:1-Math.Abs(mean-fineMean)/Math.Abs(coarseMean-fineMean),
                max,line,seam,rms=Math.Sqrt(sum/errors.Length),residual,construction=ready-start,advance=end-ready,
                publish=published-end,detail=heat==null?null:Detail(heat)});
        }
        Save("roomSlab",new{rows,checks,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine("ROOM SLAB PASS");
    }
}
