using System.Diagnostics;
using System.Text.Json;
using SpatialLab.Smoke;

internal static partial class Program
{
    static readonly int[] Models=[0,1,3];
    static string StartPath(int i,int t)=>Path.Combine(output,$"C{i}-{t}.br");
    static SmokeField Load(int i,int t=1024,bool trace=false)=>SmokeField.LoadStart(File.OpenRead(StartPath(i,t)),trace);
    static void Starts()
    {
        List<object> rows=[];
        foreach(int lane in Models)
        {
            using var old=JsonDocument.Parse(File.ReadAllBytes(
                "docs/evidence/sandbox.6a-c/"+(lane==3?"alternatives":"controls")+".json"));
            long start=Stamp();
            var f=Lane(lane);Source(f);
            long init=Stamp()-start;
            SmokeField? restored=null;
            for(int t=1;t<=1024;t++)
            {
                for(int k=0;k<40;k++)f.Advance(.025);
                if(restored!=null)
                {
                    for(int k=0;k<40;k++)restored.Advance(.025);
                    Check(f.Publish().Cells.SequenceEqual(restored.Publish().Cells),"resumed");
                    restored=null;
                }
                if(t%64==0)Budget();
                if(t is not (3 or 18 or 54 or 128 or 419 or 1024))continue;
                var v=f.Publish();Audit(v);
                var oldRow=old.RootElement.GetProperty("data").GetProperty("rows")[(t-1)*2+(lane==0?0:1)];
                Check(oldRow.GetProperty("Records").GetInt32()==f.Records&&
                    oldRow.GetProperty("Current").GetDouble()==v.Ledger.Current,"sealed history");
                var profile=Profile(Expand(v,out _));
                double diff=profile.Select((x,j)=>Math.Abs(x-oldRow.GetProperty("profile")[j].GetDouble())).Max();
                Check(diff<=1e-9,"old profile");
                double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if(t is 128 or 1024)
                {
                    f.SaveStart(File.Create(StartPath(lane,t)));
                    restored=Load(lane,t);
                    Check(v.Cells.SequenceEqual(restored.Publish().Cells),"stored state");
                }
                rows.Add(new{lane,t,f.Records,init,ms,diff,v.Ledger});
                if(t==1024)
                {
                    f.Advance(.025);restored!.Advance(.025);
                    Check(f.Publish().Cells.SequenceEqual(restored.Publish().Cells),"deep resume");
                }
            }
            Console.WriteLine($"C{lane} verified");
        }
        Archive(rows);
    }
}
