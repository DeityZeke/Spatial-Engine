namespace HeatRoom;

static class Chart
{
    public static void Write(string path, Experiment run)
    {
        using var svg = File.CreateText(path);
        void Text(int x, int y, string label, string color="#abc3d7", int size=14) =>
            svg.WriteLine($"<text x='{x}' y='{y}' fill='{color}' font-size='{size}'>{label}</text>");
        svg.WriteLine("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 1140 348' font-family='Segoe UI, sans-serif'><rect width='1140' height='348' fill='#101b29' rx='12'/>");
        Text(24,34,"AIR AND LINING    /    °C", "#ebf7ff",17);
        (string Label, string Color, Func<Reading,double> Value)[] series = [
            ("Hottest cell","#ff976a",r=>r.Max), ("Air mean","#ffdb78",r=>r.Mean),
            ("Coldest cell","#51dacc",r=>r.Min), ("Liner mean","#ad9bff",r=>r.WallMean)];
        for (int i=0;i<series.Length;i++) Text(450+i*165,34,series[i].Label,series[i].Color,16);

        void Plot(int x, string title, int from, int to, int height, double unit, string suffix)
        {
            Text(x,80,title,"#eef6ff",17);
            for (int j=0;j<=4;j++)
            {
                int y=288-46*j;
                Text(x-34,y+5,$"{20+height*j/4.0:0.#}");
                svg.WriteLine($"<path d='M{x} {y}h295' stroke='#2c4055'/>");
            }
            Text(x,316,$"{from/unit:0.#} {suffix}");
            Text(x+240,316,$"{to/unit:0.#} {suffix}");
            foreach (var line in series)
            {
                svg.Write($"<polyline fill='none' stroke='{line.Color}' stroke-width='2.4' points='");
                for (int column=0;column<=590;column++)
                {
                    int i=from+(int)Math.Round((to-from)*column/590.0);
                    double value=i==0 ? 0 : line.Value(run.Data[i-1].R);
                    svg.Write($"{x+column/2.0:F1},{288-184*value/height:F2} ");
                }
                svg.WriteLine("'/>");
            }
        }
        Plot(55,"Arrival and fill",0,120*run.Hz,16,run.Hz,"s");
        Plot(435,"Accumulation and settling",120*run.Hz,run.OffTick,12,60*run.Hz,"min");
        Plot(815,"Cooling after shutoff",run.OffTick,run.End.Tick,6,60*run.Hz,"min");
        svg.WriteLine("</svg>");
    }
}
