namespace SpatialLab.Flow;

// Diagnostic observer only. Lane indices index the local transverse plane.
// Exchange records are oriented donor to recipient. The solver keeps its own accumulation order.
internal enum Mark : byte { Pass, Lane, Solid, Interrupt, Stop, Split, Merge, Send, Exchange, Restore, Cue, Inlet, Outlet, Unknown }
internal readonly record struct WindMark(Mark Role,int I,int K,int Side,int Other,double Before,double After,int Steps);

internal sealed class WindCapture(bool retain)
{
    internal readonly List<WindMark> Records=[];
    internal readonly long[] Counts=new long[Enum.GetValues<Mark>().Length];
    internal long Total;
    internal void Emit(Mark role,int i,int k,int side=1,int other=-1,double before=0,double after=0,int steps=0)
    {
        checked { Counts[(int)role]++; Total++; }
        if(!retain) return;
        if(Total>3_000_000) throw new InvalidOperationException("Event cap");
        Records.Add(new(role,i,k,side,other,before,after,steps));
    }
}
