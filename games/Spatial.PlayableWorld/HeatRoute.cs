using Godot;
using Windward;
using Spatial.Observations;
using static Godot.Vector3;

public partial class Island
{
    IEnumerable<int> HeatRoute()
    {
        var b=bench!;var h=b.Heat!;var s=survey!;var m=b.Map!;
        yield return 12;
        Need(h.Installed&&h.Current!=null,"stove "+h.Issue);
        b.Tell("",0);
        foreach(int f in Go(-9,3))yield return f;
        yield return 24;Snapshot("outside");
        foreach(var p in new Vector2[]{new(-9,0),new(-9,-5.15f),new(-8,-7)})
            foreach(int f in Go(p.X,p.Y))yield return f;
        foreach(int f in Aim(IronStove.Foot+Vector3.Up))yield return f;
        yield return 24;Snapshot("inside");
        foreach(int f in Go(-7,-8.7f))yield return f;
        foreach(int f in Aim(IronStove.Foot+Vector3.Up*.8f))yield return f;
        yield return 32;Snapshot("cold");
        Need(b.StoveTarget,"stove aim "+motor.Position+" "+orbit.Camera.Position);
        Press(Key.E);yield return 80;Snapshot("lit");
        Need(h.Lit&&h.Model.State.SuppliedJ>0,"stove ignition");
    }
}
