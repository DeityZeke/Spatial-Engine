using static System.Math;
namespace Rooms;
static partial class Lab
{
    static void Gauges()
    {
        using var rows=Csv("gauges","scene,still,aligned,applications,face,gradient,localK,localC,rate,div,sweeps,pass");
        foreach(var s in Scene.All().Where(x=>x.Name is "building" or "diamond"))
        foreach(bool still in new[]{true,false})
        foreach(bool align in new[]{true,false})
        {
            var policy=align?Strategy.Independent:Strategy.Common;
            World control=new(s,policy),offset=new(s,policy);
            var left=new Ledger(s.Count);var right=new Ledger(s.Count);
            var error=new Difference(s.Count);
            int applied=0;
            for(int t=0;t<s.Steps;t++)
            {
                if(s.Changes[t].Length>0)
                {
                    // Different arbitrary references in the old systems before edits.
                    for(int j=0;j<s.Count;j++)offset.Rooms[j].Shift(0,(offset.Graph.Label[j]-1.5)*128);
                    applied++;
                }
                Forcing f=still?default:s.Input[t];
                control.Prepare(s.Changes[t]);offset.Prepare(s.Changes[t]);
                control.Advance(f);offset.Advance(f);
                left.Check(control,f);right.Check(offset,f);
                error.Observe(control,offset,left,right,t+1);
            }
            bool pass=error.Pass&&(!still||error.Velocity<=1e-10);
            rows.WriteLine($"{s.Name},{still},{align},{applied},{error.Velocity},{error.Gradient},{error.LocalK},{error.LocalC},{error.Gross},{offset.Div},{offset.RoomSweeps},{pass}");
        }
    }
}
