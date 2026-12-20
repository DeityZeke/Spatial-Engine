using static System.Math;
namespace IslandLab;
static class Trend
{
    public static void Check(string id,List<Hour> series,StreamWriter windows,StreamWriter coast)
    {
        var days=series.Skip(1).Chunk(24).Where(x=>x.Length==24).ToArray();
        for(int i=0;i<days.Length;i++)
        {
            var day=days[i];
            var dark=day.Skip(12).ToArray();
            int streak=0,longest=0;
            foreach(var h in dark)
            {
                streak=h.Shore<-.05?streak+1:0;
                longest=Max(longest,streak);
            }
            int First(Func<Hour,bool> test)=>dark.FirstOrDefault(test)?.H??-1;
            var min=dark.MinBy(x=>x.Shore)!;
            double peak=day.Take(12).Max(x=>x.Shore);
            coast.WriteLine($"{id},{i+1},{peak},{First(x=>x.BeachT<x.SeaT)},{First(x=>x.AirLand<x.AirSea)},{First(x=>x.Head<0)},{First(x=>x.PressureDifference<0)},{First(x=>x.Shore<0)},{First(x=>x.Shore<-.05)},{longest},{peak>.05 && longest>=2},{min.H},{min.Shore},{min.Upper},{min.Head},{min.PressureDifference}");
            if(i<7)continue;
            double[] Temperatures(int d)=>[days[d].Average(x=>x.Land),days[d].Average(x=>x.Ocean),days[d].Average(x=>x.Air)];
            double DeltaT(int d,int b)=>Temperatures(d).Zip(Temperatures(b),(a,c)=>Abs(a-c)).Max();
            double Water(int d)=>days[d][^1].Vapour+days[d][^1].P.Mass;
            var seven=Enumerable.Range(i-6,7);
            double dt=seven.Max(d=>DeltaT(d,d-1)),dw=seven.Max(d=>Abs(Water(d)-Water(d-1))),
                flux=seven.Max(d=>Abs(days[d][^1].Stored-days[d-1][^1].Stored)/86400),
                totalT=DeltaT(i,i-7),totalW=Water(i)-Water(i-7);
            windows.WriteLine($"{id},{i+1},{dt},{dw},{flux},{totalT},{totalW},{dt<.1 && dw<.05 && flux<5 && totalT<.2 && Abs(totalW)<.1}");
        }
    }
}
