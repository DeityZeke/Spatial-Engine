using Godot;
using Windward;
using Spatial.Observations;
using static Godot.Vector3;

public partial class Island
{
    IEnumerable<int> HeatRoute()
    {
        var b=bench!;var h=b.Heat!;var s=survey!;var m=b.Map!;
        if(film)
        {
            pointer=new(){Text="➤",Rotation=-2.32f,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
            var screen=new CanvasLayer{Layer=40};AddChild(screen);screen.AddChild(pointer);
            pointer.AddThemeFontSizeOverride("font_size",26);pointer.AddThemeConstantOverride("outline_size",6);
        }
        yield return 12;
        Need(h.Installed&&h.Current!=null,"stove "+h.Issue);
        b.Tell("",0);
        foreach(int f in Go(-9,3))yield return f;
        yield return 65;Snapshot("outside");
        LookFrom(new(-7,2.1f,4.4f),new(-6.8f,2,.5f));yield return 25;Snapshot("vane");
        Need(b.Vane!.Reading==h.Run.SampleStation(),"vane station");
        Press(Key.I);Press(Key.F7);yield return 12;Tap(s.Buttons["heatPage"]);yield return 20;
        Snapshot("station");
        Press(Key.F7);Press(Key.I);if(orbit.Free)Press(Key.F4);yield return 8;
        foreach(var p in new Vector2[]{new(-9,0),new(-9,-5.15f),new(-8,-7)})
            foreach(int f in Go(p.X,p.Y))yield return f;
        foreach(int f in Aim(IronStove.Foot+Vector3.Up))yield return f;
        yield return 24;Snapshot("inside");
        foreach(int f in Go(-7,-8.7f))yield return f;
        foreach(int f in Aim(IronStove.Foot+Vector3.Up*.8f))yield return f;
        yield return 85;Snapshot("cold");
        Need(b.StoveTarget,"stove aim "+motor.Position+" "+orbit.Camera.Position);
        Press(Key.I);Press(Key.F7);yield return 15;
        void Button(string id)=>Tap(s.Buttons[id]);
        Button("thermal");yield return 112;Snapshot("controls");
        Button("wind");yield return 12;Button("out-5");yield return 24;
        Need(h.Run.State.Weather==new Weather(268.15,false,43)&&b.Vane!.Reading==h.Run.SampleStation(),"changed weather");
        Snapshot("winter");
        Button("out10");yield return 10;
        Button("history");yield return 8;Button("retain");yield return 18;
        Button("backAir");yield return 8;Button("speed30");yield return 54;
        Button("dismiss");yield return 10;Press(Key.F7);Press(Key.I);
        if(pointer!=null)pointer.Visible=false;
        Press(Key.E);yield return 100;Snapshot("lit");
        Need(h.Run.State.Lit&&h.Run.State.Energy!.Value.SuppliedJ>0,"stove ignition");
        LookFrom(new(-7.95f,1.47f,-8.75f),new(-7,.97f,-11));yield return 110;Snapshot("stove");
        Press(Key.I);Press(Key.Key1);yield return 15;
        LookFrom(new(-8.9f,1.9f,-5.9f),new(-7.7f,1.6f,-12));
        yield return 45;Snapshot("volume");
        Press(Key.F7);yield return 10;Button("heatPage");yield return 18;
        Button("heat2");yield return 153;Snapshot("vertical");
        Button("xrayHeat");yield return 15;
        LookFrom(new(-10,5.3f,-3),new(-8,1,-11));yield return 35;Snapshot("through");
        LookFrom(new(-8,3.98f,-5.5f),new(-8,.2f,-10.6f));yield return 16;
        Button("heat1");yield return 15;Button("height1250");yield return 80;Snapshot("horizontal");
        LookFrom(new(-8,.42f,-6),new(-8,3.8f,-11));yield return 15;
        Button("height3950");yield return 80;Snapshot("ceiling");
        LookFrom(new(-8,3.98f,-5.5f),new(-8,.2f,-10.6f));yield return 15;
        Button("height250");yield return 74;Snapshot("floor");
        Button("heat0");yield return 6;Button("vision");yield return 6;Button("page8");yield return 10;
        Button("Free");yield return 8;
        foreach(var (name,y) in new[]{("Floor",.35f),("Middle",1.25f),("Loft",3.8f)})
        {
            LookFrom(new(-8,y,-5),new(-8,y,-9));yield return 14;
            Button("place");yield return 18;Button("name");TypeText(name);yield return 20;Button("pin");yield return 55;
            Need(m.Probes[^1].Name==name&&m.Readings[m.Probes[^1].Id].Latest.Status==Status.Available,"pin "+name);
        }
        Snapshot("body");
        LookFrom(new(-11,1.4f,-6),new(-11,1.4f,-4));yield return 22;
        Button("Surface");yield return 14;Button("place");yield return 8;Button("name");TypeText("Wall");yield return 15;
        Need(m.Readings[4].Latest.Status==Status.Unsupported,"solid support");
        Button("Adjacent");yield return 10;Button("mm100");yield return 94;Snapshot("adjacent");
        Need(h.Read(s.Proposed,0).Status==Status.Available,"clear support");
        Button("pin");yield return 8;
        var panel=s.HitId;
        Need(panel>0,"wall selection");
        var saved=h.Current!;
        var point=RoomChannel.Location(m.Probes[3].Point);
        Accept(b.World.Remove(panel));yield return 88;Snapshot("removed");
        Need(saved.Read(point).Status==Status.Unsupported&&h.Current!.Read(point).Status==Status.Available&&
            saved.Check(m.View,saved,RoomChannel.Temperature,h.Now,9999999)==Status.Incompatible,"old structure");
        Accept(b.World.History(true,motor.Position));yield return 61;Snapshot("repaired");
        Need(h.Current!.Read(point).Status==Status.Unsupported,"wall restored");
        Button("plot");yield return 20;
        LookFrom(new(-6,3.8f,-11),new(-6,.3f,-11.02f));yield return 45;Snapshot("bore");
        Need(h.Read(new(-6,1.5f,-11),0).Status==Status.Available&&
            h.Read(new(-5.65f,1.5f,-11),0).Status==Status.Unsupported,"flue");
        LookFrom(new(-9,1.4f,-2),new(-9,1.25f,-1));yield return 54;Snapshot("unsupported");
        LookFrom(new(-8.7f,2.1f,-6.1f),new(-7,.8f,-11));yield return 125;Snapshot("history");
        Need(s.heldAir!=null&&s.heldAir.SourceMs<h.Current!.SourceMs,"held");
        Button("retain");yield return 8;Need(s.heldAir==null,"release");
        Button("mini");if(pointer!=null)pointer.Visible=false;yield return 12;Press(Key.F4);yield return 28;Snapshot("pins");
        foreach(int f in Go(-9,-6))yield return f;
        foreach(int f in Go(-9,-2))yield return f;
        yield return 30;Snapshot("away");
        Press(Key.I);
        var start=h.Run.State;long reads=h.Reads;
        foreach(int f in Go(-9,4))yield return f;
        yield return 120;
        foreach(int f in Go(-9,-5.15f))yield return f;
        foreach(int f in Go(-7,-8.7f))yield return f;
        Need(h.Run.State.Energy!.Value.B>start.Energy!.Value.B&&h.Reads==reads,"unobserved evolution");
        GD.Print($"AWAY start={start} end={h.Run.State} reads={h.Reads-reads}");
        foreach(int f in Aim(IronStove.Foot+Vector3.Up*.8f))yield return f;
        Press(Key.I);yield return 35;Snapshot("return");
        Press(Key.F7);yield return 10;Button("heatPage");yield return 14;
        Button("vision");yield return 126;Snapshot("warm");
        Button("out-5");yield return 18;
        Button("dismiss");yield return 8;Press(Key.F7);if(pointer!=null)pointer.Visible=false;Press(Key.B);yield return 60;Snapshot("build");Press(Key.B);
        yield return 12;
        Need(b.StoveTarget,"returned to stove");
        Press(Key.E);yield return 20;
        double hot=h.Run.State.Energy!.Value.B;
        yield return 275;Snapshot("cool");
        Need(!h.Run.State.Lit&&h.Run.State.Energy!.Value.B<hot,"cooling");
        Press(Key.E);yield return 8;Need(h.Run.State.Lit,"relit");b.Save(true);
        GD.Print($"HEAT END {h.Run.State} {h.Lifetime} room={h.Room.Value} view={m.View.Revision}");
    }
}
