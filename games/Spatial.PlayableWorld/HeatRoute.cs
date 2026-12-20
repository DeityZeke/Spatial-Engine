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
        Press(Key.I);Press(Key.F7);yield return 15;
        void Button(string id)=>Tap(s.Buttons[id]);
        Button("thermal");yield return 35;Snapshot("controls");
        Button("history");yield return 8;Button("retain");yield return 18;
        Button("backAir");yield return 8;Button("speed30");yield return 18;
        Button("dismiss");yield return 10;Press(Key.F7);Press(Key.I);
        Press(Key.E);yield return 80;Snapshot("lit");
        Need(h.Lit&&h.Model.State.SuppliedJ>0,"stove ignition");
        LookFrom(new(-7.95f,1.47f,-8.75f),new(-7,.97f,-11));yield return 60;Snapshot("stove");
        Press(Key.I);Press(Key.Key1);yield return 15;
        LookFrom(new(-8.9f,1.9f,-5.9f),new(-7.7f,1.6f,-12));
        yield return 45;Snapshot("volume");
        Press(Key.F7);yield return 10;Button("heatPage");yield return 18;
        Button("heat2");yield return 85;Snapshot("vertical");
        Button("xrayHeat");yield return 15;
        LookFrom(new(-10,5.3f,-3),new(-8,1,-11));yield return 35;Snapshot("through");
        LookFrom(new(-8,3.98f,-5.5f),new(-8,.2f,-10.6f));yield return 16;
        Button("heat1");yield return 15;Button("height1250");yield return 48;Snapshot("horizontal");
        LookFrom(new(-8,.42f,-6),new(-8,3.8f,-11));yield return 15;
        Button("height3950");yield return 40;Snapshot("ceiling");
        LookFrom(new(-8,3.98f,-5.5f),new(-8,.2f,-10.6f));yield return 15;
        Button("height250");yield return 32;Snapshot("floor");
        Button("heat0");yield return 6;Button("vision");yield return 6;Button("page8");yield return 10;
        Button("Free");yield return 8;
        foreach(var (name,y) in new[]{("Floor",.35f),("Middle",1.25f),("Loft",3.8f)})
        {
            LookFrom(new(-8,y,-5),new(-8,y,-9));yield return 14;
            Button("place");yield return 6;Button("name");TypeText(name);yield return 6;Button("pin");yield return 28;
            Need(m.Probes[^1].Name==name&&m.Readings[m.Probes[^1].Id].Latest.Status==Status.Available,"pin "+name);
        }
        Snapshot("body");
        LookFrom(new(-11,1.4f,-6),new(-11,1.4f,-4));yield return 22;
        Button("Surface");yield return 14;Button("place");yield return 8;Button("name");TypeText("Wall");yield return 15;
        Need(m.Readings[4].Latest.Status==Status.Unsupported,"solid support");
        Button("Adjacent");yield return 10;Button("mm100");yield return 45;Snapshot("adjacent");
        Need(h.Read(s.Proposed,0).Status==Status.Available,"clear support");
        Button("pin");yield return 8;
        Button("plot");yield return 20;
        LookFrom(new(-8.7f,2.1f,-6.1f),new(-7,.8f,-11));yield return 70;Snapshot("history");
        Need(s.heldAir!=null&&s.heldAir.SourceMs<h.Current!.SourceMs,"held");
        Button("retain");yield return 8;Need(s.heldAir==null,"release");
        Button("mini");yield return 12;Press(Key.F4);yield return 28;Snapshot("pins");
        foreach(int f in Go(-9,-6))yield return f;
        foreach(int f in Go(-9,-2))yield return f;
        yield return 30;Snapshot("away");
        Press(Key.I);
        var start=h.Model.State;long reads=h.Reads;
        foreach(int f in Go(-9,4))yield return f;
        yield return 120;
        foreach(int f in Go(-9,-5.15f))yield return f;
        foreach(int f in Go(-7,-8.7f))yield return f;
        Need(h.Model.State.UpperK>start.UpperK&&h.Reads==reads,"unobserved evolution");
        GD.Print($"AWAY start={start} end={h.Model.State} reads={h.Reads-reads}");
        foreach(int f in Aim(IronStove.Foot+Vector3.Up*.8f))yield return f;
        Press(Key.I);yield return 35;Snapshot("return");
        Press(Key.F7);yield return 10;Button("heatPage");yield return 14;
        Button("vision");yield return 60;Snapshot("warm");
        Button("dismiss");yield return 8;Press(Key.F7);Press(Key.B);yield return 24;Snapshot("build");Press(Key.B);
        yield return 12;
        Need(b.StoveTarget,"returned to stove");
        Press(Key.E);yield return 20;
        double hot=h.Model.State.UpperK;
        yield return 200;Snapshot("cool");
        Need(!h.Lit&&h.Model.State.UpperK<hot,"cooling");
        Press(Key.E);yield return 8;Need(h.Lit,"relit");b.Save(true);
        GD.Print($"HEAT END {h.Model.State} {h.Lifetime} room={h.Room.Value} view={m.View.Revision}");
    }
}
