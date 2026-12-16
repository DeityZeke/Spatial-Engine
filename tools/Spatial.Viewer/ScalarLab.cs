using Godot;
using SpatialLab;
using SpatialLab.Downstream;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using Spec=SpatialLab.Scaling.Case;

internal partial class ScalingLab
{
    private static readonly string[] ScalarNames=["Wall","Posts","Sparse","Dense","Clearing","Workshop","Duct"];
    private static readonly int[] Reach=[0,1,2,3,4,8,16];
    private static readonly int[] Divisors=[8,6,4];
    private static readonly Rect2 SwitchLab=new(552,19,267,45);
    private bool scalar,f2;
    private static readonly WindowMode[] Modes=[WindowMode.FXA,WindowMode.R,WindowMode.E,WindowMode.W,WindowMode.C];
    private int windows=4;
    private int strength,filter=3,reach=6,shot;
    private long sampleTicks;
    private static readonly (int Scene,int Index)[] Shots=[(0,6),(0,2),(0,3),(1,6),(1,3),(2,6),(2,3),
        (3,6),(3,3),(4,6),(4,3),(5,6),(5,3),(6,6),(6,3)];
    private World ScalarWorld()
    {
        string name=ScalarNames[scene]+"-"+Reach[reach];
        if(scene is 0 or 6)
        {
            int radius=scene==0?5:3;
            int n=2*radius+1;
            WindScene wall=new(new(0,0,n,n,48));
            for(int y=-3;y<=3;y++) for(int x=-3;x<=3;x++)
                if(x!=0 || y!=0) wall.Put(x+radius,y+radius,8,true);
            wall.Publish();
            return new(name,wall,scene==6);
        }
        if(scene==5)
        {
            // Preserve actual workshop and terrain cells. Rotate the +X view into display coordinates.
            var source=new SandboxWorld(new SandboxSize(64,32,64));
            var box=new WindBox(-32,-8,64,32,64,1){Inlet=-32};
            WindScene lab=new(new(0,0,64,32,64));
            for(int k=0;k<64;k++) for(int y=0;y<32;y++) for(int x=0;x<64;x++)
                if(source.View.GetCell(box.Cell(x-32,y-8,k))==PointOccupancy.Occupied) lab.Put(x,y,k,true);
            lab.Publish();
            return new(name,lab,false);
        }
        return new(scene switch
        {
            1=>Spec.Posts(name),
            2=>new Spec(name,Spacing:16),
            3=>new Spec(name,Spacing:4),
            _=>new Spec(name,Length:256,ForestEnd:128,Clearing:128)
        });
    }

    private void ScalarButtons(int i)
    {
        switch(i)
        {
            case <7: scene=i;break;
            case 9: reach=(reach+1)%Reach.Length;break;
            case 10: strength=(strength+1)%3;break;
            case 11 when f2: windows=(windows+1)%Modes.Length;break;
            case 11: filter=(filter+1)%4;break;
            case 12: policy=policy==0?1:0;Reset();return;
            case 13 when f2: reach=6;strength=windows=layout=0;break;
            case 13: reach=6;strength=filter=0;layout=0;break;
            case 14: windows=4;reach=3;strength=0;filter=3;break;
            case 15: layout=layout==0?2:0;break;
        }
        Rebuild();
    }
    private void Counters(SweepWork w)
    {
        if(w.Windows is {} z)
        {
            long visits=Modes[windows].HasFlag(WindowMode.R)?z.RestoreVisits:w.Scanned;
            Text(52,620,$"Window visits   {z.WindowVisits:N0}      Active   {z.Active:N0}      Recovery visits   {visits:N0}      Adjusted   {w.Recovery:N0}",16,Soft);
            return;
        }
        Text(52,620,$"Cue reads   {w.Lookups:N0}      Candidates   {w.Candidates:N0}      Restored   {w.Recovery:N0}      Sample / tick   {sampleTicks*1e6/System.Diagnostics.Stopwatch.Frequency/Math.Max(1,step):F1} µs",16,Soft);
    }
}
