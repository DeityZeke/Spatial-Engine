using Godot;
using Windward;
using static Windward.Part;
using static Godot.Vector3;

public partial class Island
{
    // Drive Godot's input dispatch and GUI hit testing. A software cursor
    // records the synthetic pointer since viewport captures exclude the OS cursor.
    Label? pointer;
    void Dispatch(InputEvent input)
    {
        using(input)
        {
            SetProcessInput(true);
            try{GetViewport().PushInput(input,true);}
            finally{SetProcessInput(false);}
        }
    }
    void Hover(Vector2 p,MouseButtonMask mask=0)
    {
        if(pointer!=null){pointer.Visible=true;pointer.Position=p+new Vector2(3,25);}
        Dispatch(new InputEventMouseMotion{Position=p,GlobalPosition=p,ButtonMask=mask});
    }
    void Pointer(Vector2 p,bool down,MouseButton button=MouseButton.Left)
        =>Dispatch(new InputEventMouseButton{Position=p,GlobalPosition=p,Pressed=down,ButtonIndex=button,Factor=1});
    void Tap(Control control,float x=.5f)
    {
        Need(control.IsVisibleInTree(),"missing "+control.Name);
        var p=control.GlobalPosition+control.Size*new Vector2(x,.5f);
        Hover(p);Pointer(p,true);Pointer(p,false);
    }
    void TypeText(string text)
    {
        foreach(char c in text)
        {
            var k=(Key)char.ToUpperInvariant(c);
            Dispatch(new InputEventKey{Keycode=k,PhysicalKeycode=k,Unicode=c,Pressed=true});
            Dispatch(new InputEventKey{Keycode=k,PhysicalKeycode=k,Unicode=c});
        }
        Dispatch(new InputEventKey{Keycode=Key.Enter,PhysicalKeycode=Key.Enter,Pressed=true});
    }
    IEnumerable<int> SurveyUx()
    {
        var s=survey!;var b=bench!;var m=b.Map!;var w=b.World;
        pointer=new(){Text="➤",Rotation=-2.32f,MouseFilter=Control.MouseFilterEnum.Ignore};
        var screen=new CanvasLayer{Layer=40};AddChild(screen);screen.AddChild(pointer);
        pointer.AddThemeFontSizeOverride("font_size",26);pointer.AddThemeConstantOverride("outline_size",6);
        pointer.Visible=false;
        void TapId(string id)=>Tap(s.Buttons[id]);
        void Mouse(){Press(Key.F7);pointer.Visible=s.Cursor;}
        yield return 12;
        foreach(int f in Go(-9,3))yield return f;
        yield return 18;Snapshot("normal");
        Press(Key.I);yield return 14;Snapshot("toolbar");
        Mouse();yield return 6;
        Need(s.Cursor&&Input.MouseMode==Input.MouseModeEnum.Visible,"release");
        Hover(s.Buttons["layer1"].GetGlobalRect().GetCenter());yield return 12;Snapshot("hover");
        TapId("layer1");yield return 8;
        Need(s.Surface==Tint.None,"toolbar activation");
        TapId("layer1");yield return 15;Snapshot("stock");
        TapId("style");yield return 8;
        var slider=s.Sliders["alpha"];
        var start=slider.GetGlobalRect().GetCenter();
        var end=start-Vector2.Right*50;
        float yaw=orbit.Yaw;
        Hover(start);Pointer(start,true);Hover(end,MouseButtonMask.Left);Pointer(end,false);yield return 12;
        Need(s.Opacity<.4f&&orbit.Yaw==yaw,"mouse drag "+s.Opacity);
        Snapshot("slider");TapId("dismiss");yield return 4;Mouse();
        Need(!s.Cursor&&Input.MouseMode==Input.MouseModeEnum.Captured,"capture");
        foreach(int f in Go(-11,-2.7f))yield return f;
        foreach(int f in Aim(new(-11,1.54f,-4)))yield return f;
        yield return 12;Snapshot("context");
        int panel=s.Target;
        Need(panel>0&&w.Pieces[panel].Data.Kind==InfillPanel&&w.Pieces[panel].Data.Wear==0,"mouse did not punch");
        Mouse();TapId("details");yield return 14;Snapshot("expanded");
        TapId("details");TapId("layer6");yield return 12;
        Need(s.Grid&&s.Drawer==6,"grid controls");Snapshot("grid");
        TapId("layer8");yield return 12;Snapshot("surface");
        Need(s.ProposedReading.Piece==panel,"inside");
        TapId("place");yield return 6;TapId("name");TypeText("Wall");yield return 8;
        Need(m.Probes.Count==1&&m.Probes[0].Name=="Wall","text entry");
        TapId("pin");TapId("Adjacent");yield return 10;TapId("mm100");yield return 10;
        Need(s.ProposedReading.Piece==0&&s.Offset==100,"outside");
        Snapshot("adjacent");TapId("place");yield return 6;TapId("name");TypeText("Air");yield return 6;
        TapId("Free");yield return 8;
        Tap(s.number);Dispatch(new InputEventKey{PhysicalKeycode=Key.A,Keycode=Key.A,CtrlPressed=true,Pressed=true});
        TypeText("8200");yield return 10;
        Need(s.Depth==8200&&s.ProposedReading.Piece==0,"free distance "+s.Depth+" "+s.Proposed);
        Snapshot("free");TapId("place");yield return 6;TapId("name");TypeText("Room");yield return 6;TapId("pin");yield return 12;
        Snapshot("pins");
        Press(Key.Escape);yield return 6;Need(s.Cursor&&s.Drawer==-1,"escape dismisses drawer first");
        Press(Key.Escape);yield return 6;Need(!s.Cursor,"escape releases cursor");
        Mouse();TapId("page8");yield return 8;
        Need(s.comparison.SequenceEqual(new[]{1,3}),"explicit selection");
        TapId("dismiss");yield return 6;Mouse();
        // Make sure collision and wear remain protected even at the punch event.
        Press(Key.Key9);s.Height=-2;yield return 16;
        Need(s.Blocked(panel)&&s.ActionId==panel,"hidden physical wall");
        long untouched=w.Revision;
        Click();yield return 38;Press(Key.B);yield return 14;
        Need(b.Target==panel,"physical authority");
        Press(Key.M);Press(Key.C);Press(Key.Delete);yield return 10;Snapshot("blocked");
        Need(w.Revision==untouched,"hidden damage, removal or replacement");
        Press(Key.B);Press(Key.Key9);yield return 10;
        Press(Key.L);Press(Key.B);yield return 12;
        Need(s.ActionId==panel&&!s.Blocked(panel),"visible target");
        Press(Key.Delete);yield return 36;Snapshot("edit");
        Need(!w.Pieces.ContainsKey(panel)&&m.Readings[1].Last.Piece==0&&m.Probes[0].Name=="Wall","fixed measurement after removal");
        Press(Key.Z,ctrl:true);yield return 12;Press(Key.Y,ctrl:true);yield return 12;Press(Key.Z,ctrl:true);yield return 38;
        Need(m.Readings[1].Last.Piece==panel,"restored wall");
        // Keep a locked reference while pointing Build at a different piece.
        foreach(int f in Aim(new(-12.04f,1.5f,-3.91f),40))yield return f;
        yield return 6;
        Snapshot("locked");
        Need(s.Target==panel&&b.Target!=panel&&b.Target>0&&s.ActionId==b.Target,$"distinct locked and physical targets {s.Target}/{panel} {b.Target}/{s.ActionId}");
        Press(Key.B);Press(Key.L);
        foreach(var p in new Vector2[]{new(-11,0),new(-9,0),new(-9,-2.1f)})
            foreach(int f in Go(p.X,p.Y))yield return f;
        int door=w.Pieces.Values.Single(n=>n.Data.Kind==Door&&n.Data.X==-9000&&n.Data.Z==-4000).Data.Id;
        // Initial door is open, close via its actual hinge-side leaf.
        foreach(int f in Aim(w.Pieces[door].Bounds.GetCenter(),30))yield return f;
        Need(b.Target==door,"aim at open leaf "+b.Target);Press(Key.E);yield return 24;
        Need(!w.Pieces[door].Data.Open,"interact");
        foreach(int f in Aim(new(-9,1.3f,-4),30))yield return f;
        Mouse();TapId("page8");yield return 6;TapId("Surface");yield return 8;
        TapId("place");yield return 8;TapId("name");TypeText("Threshold");yield return 6;
        TapId("pin");yield return 6;TapId("rate");yield return 6;TapId("rate");yield return 6;
        var threshold=m.Probes[3];
        Need(threshold.Interval==5000&&s.ProposedReading.Piece==door,"threshold placement");
        var h=m.Readings[threshold.Id];
        void AssertDoor(bool occupied)
        {
            var color=s.DrawnColor(threshold.Id);
            var expected=new Color(occupied?"ffcf59":"50efad");
            Need(color is {} c&&Math.Abs(c.R-expected.R)<.01&&Math.Abs(c.B-expected.B)<.01,"submitted marker "+color);
            Need((h.Last.State==Spatial.Next.PointOccupancy.Occupied)==occupied&&
                s.WatchText.Split("Threshold").Last().Contains(occupied?"Occupied":"Empty"),"strip, comparison and reading");
        }
        AssertDoor(true);Mouse();
        for(int i=0;i<2;i++)
        {
            // The opened leaf moves away from the reticle. Drive the ordinary
            // construction command for closure without disturbing the camera.
            var pose=orbit.Camera.GlobalTransform;int count=h.Count;long fast=m.SampleCount;
            if(i==0){Press(Key.E);Press(Key.F4);}else Accept(w.Toggle(door,motor.Position));
            yield return 15;AssertDoor(i==0);
            long rebuilds=s.Refreshes;
            for(int frame=0;frame<306&&h.Count==count;frame++)yield return 1;
            Need(h.Count==count+1&&m.SampleCount>fast+4&&s.Refreshes==rebuilds&&pose.IsEqualApprox(orbit.Camera.GlobalTransform),$"stationary refresh {h.Count}/{count} {s.Refreshes}/{rebuilds} pose {pose.IsEqualApprox(orbit.Camera.GlobalTransform)}");
            AssertDoor(i!=0);
            yield return 10;Snapshot(i==0?"measuredOpen":"measuredClosed");
        }
        Mouse();TapId("pause");yield return 8;
        Need(s.DrawnColor(4) is { } paused&&Math.Abs(paused.R-paused.G)<.01,"paused marker");
        TapId("visible");yield return 8;Need(s.DrawnColor(4)==null,"hidden marker");
        TapId("visible");TapId("pause");yield return 8;AssertDoor(true);
        TapId("mini");pointer.Visible=false;yield return 12;Snapshot("minimal");
        Press(Key.I);long taken=m.SampleCount;yield return 12;
        Need(taken==m.SampleCount&&s.DrawnColor(4)==null,"disabled");
        Press(Key.I);yield return 10;AssertDoor(true);
        LookFrom(new(-8,2,1),new(-8,0,0));yield return 10;
        Mouse();TapId("page8");yield return 8;
        TapId("place");yield return 8;TapId("name");TypeText("Outside");yield return 8;
        TapId("Free");yield return 8;
        void Depth(int mm)
        {
            Tap(s.number);Dispatch(new InputEventKey{PhysicalKeycode=Key.A,Keycode=Key.A,CtrlPressed=true,Pressed=true});
            TypeText(mm.ToString());
        }
        Depth(3000);yield return 8;Mouse();
        foreach(int mm in new[]{0,360})
        {
            float x=-6+mm*.001f;
            LookFrom(new(x,7.68f,-10.99f),new(x,4.68f,-11));yield return 10;
            Need((s.ProposedReading.Piece>0)==(mm!=0)&&s.ProposedReading.State==Spatial.Next.PointOccupancy.Occupied,"chimney sample "+s.Proposed);
            Mouse();TapId("place");yield return 8;TapId("name");TypeText(mm==0?"Bore":"Brick");yield return 8;
            Snapshot(mm==0?"bore":"brick");Mouse();
        }
        Need(m.Probes.Count==7,"seven workshop probes");
        Press(Key.Tab);Press(Key.Backspace);
        LookFrom(new(-5.74f,9,-10.68f),new(-6,6.5f,-11));yield return 14;
        Mouse();TapId("page6");yield return 6;TapId("flue");yield return 18;Snapshot("published");
        TapId("size2");yield return 20;Snapshot("quarter");TapId("size3");yield return 20;Snapshot("fine");
        TapId("dismiss");yield return 6;Mouse();Press(Key.Backspace);
        LookFrom(new(-6,6,-5),new(-9,-2,-10));yield return 10;
        Mouse();TapId("page7");yield return 10;Snapshot("regions");
        var pos=s.list.GetGlobalRect().GetCenter();
        float zoom=tune.Distance;double scroll=s.list.GetVScrollBar().Value;
        Hover(pos);Pointer(pos,true,MouseButton.WheelDown);Pointer(pos,false,MouseButton.WheelDown);yield return 10;
        Need(s.list.GetVScrollBar().Value>scroll&&tune.Distance==zoom,"list scroll");
        Tap(s.search);TypeText("Cellar");yield return 10;Need(s.list.ItemCount==1,"search");
        pos=s.list.GlobalPosition+new Vector2(66,15);Hover(pos);Pointer(pos,true);Pointer(pos,false);yield return 8;
        Need(s.Area==4,"list selection");TapId("island");yield return 10;
        TapId("page9");yield return 8;TapId("slice");s.Height=-1.4f;s.Thickness=2;yield return 18;Snapshot("cellar");
        TapId("axis0");yield return 10;Need(s.Axis==0,"vertical");
        TapId("isolate");TapId("axis1");s.Height=5.7f;
        LookFrom(new(-9,10,-2),new(-9,4,-9));yield return 20;Snapshot("roof");
        TapId("layer10");yield return 10;Snapshot("combined");
        TapId("exit");pointer.Visible=false;yield return 8;
        Need(!s.Active&&!s.Cursor&&Input.MouseMode==Input.MouseModeEnum.Captured,"exit");
        b.Save(true);
        File.WriteAllText(Path.Combine(output,"survey.txt"),SurveyStamp(m));
    }
}
