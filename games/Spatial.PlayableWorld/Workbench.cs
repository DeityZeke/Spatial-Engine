using Godot;
using static Godot.Vector3;
using static Godot.Mathf;
using static Windward.Part;
using static Windward.Kit;
using static Godot.Control;
using static System.Diagnostics.Stopwatch;

namespace Windward;

internal sealed class Workbench
{
    readonly Node3D root;
    readonly Motor motor;
    readonly Camera3D camera;
    readonly Landscape land;
    readonly string path;
    public readonly Yard View;
    public SurveyMap? Map {get;private set;}
    public RoomChannel? Heat {get;private set;}
    public EnvironmentRun? Run {get;private set;}
    public WorldJournal? Journal {get;private set;}
    public CourtyardVane? Vane {get;private set;}
    IronStove? stove;
    public long ConstructionSaveTicks,AdvanceTicks,SaveTicks;
    internal bool StoveTarget;
    void StartSite(bool heat,bool wind,bool restore)
    {
        var site=new SettlementSpace(World);
        Map=new(site,path,restore,Journal?.CurrentPath);
        if(!heat&&!wind)return;
        Run=new(heat,wind,heat?RoomChannel.Check(World.Pieces.Values):default);
        if(restore&&Journal?.Head is {} head)Run.Restore(head.Run);
        if(wind)Vane??=new(root);
        if(heat)
        {
            stove??=new(root);
            Heat=new(site,Run);
            stove.Show(Heat.Installed,Run.State.Lit,0);
            if(Heat.Issue!="")Tell(Heat.Issue,10);
        }
        if(Journal?.Recovered==true&&!blocked)Tell("Recovered previous complete generation",10);
    }
    public void Advance(double seconds)
    {
        if(Run==null)return;
        long before=Heat?.PublishTicks??0,start=GetTimestamp();
        Run.Tick(seconds);
        AdvanceTicks+=GetTimestamp()-start-((Heat?.PublishTicks??0)-before);
        stove?.Show(Heat!.Installed,Run.State.Lit,seconds);
        Vane?.Display(Run.SampleStation());
    }
    public readonly Joinery Tool=new();
    public Building World{get;private set;}
    public bool Active{get;private set;}
    public Piece Proposed{get;private set;}
    public string Reason{get;private set;}="";
    public int Target{get;private set;}
    readonly CanvasLayer hud=new(){Layer=3};
    readonly Label panel=new(),hint=new(),notice=new(),cross=new(){Text="+"};
    readonly Label[] slots=new Label[9];
    readonly HBoxContainer bar=new();
    readonly MeshInstance3D[] ghost=new MeshInstance3D[4];
    readonly MeshInstance3D marker=new(){Mesh=new SphereMesh{Radius=.052f,Height=.104f}};
    readonly StandardMaterial3D preview=new(){
        VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha,EmissionEnabled=true};
    readonly PhysicsRayQueryParameters3D ray=new(){CollisionMask=1};
    readonly PhysicsRayQueryParameters3D sight=new(){CollisionMask=1};
    float countdown,autosave;
    double confirm;
    bool blocked;
    static double Now=>GetTimestamp()/(double)Frequency;
    public long EvaluationTicks,Evaluations;
    Piece? previous;
    long revision=-1;
    Vector3 lastFeet;
    bool lastAllowed;
    readonly StyleBoxFlat hot=new(){BgColor=new("efba64"),CornerRadiusTopLeft=10,CornerRadiusTopRight=10,
        CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=9,ContentMarginBottom=9};
    readonly record struct Status(Part Kind,Stock Material,int Grid,bool Snap,bool Joined,int Choices,
        bool Local,int Angle,int Step,Framing Mode,Vector3 Offset,Piece Target,bool Interact,string Reason,Vector2 Size);
    Status? lastStatus;
    int lastSlot=-1;

    public Workbench(Node3D owner,Motor player,Camera3D cam,Landscape terrain,string file,bool demo,bool register=false,bool heat=false,bool wind=false)
    {
        root=owner;motor=player;camera=cam;land=terrain;path=file;View=new(owner);
        owner.AddChild(hud);
        Style(panel,18,"fff0cb");Style(hint,20,"fff0cb");Style(notice,20,"ffd381");
        foreach(var node in new Control[]{panel,hint,notice,cross,bar})
        {
            hud.AddChild(node);node.Visible=false;node.MouseFilter=MouseFilterEnum.Ignore;
        }
        panel.Position=new(27,27);
        cross.AddThemeFontSizeOverride("font_size",30);cross.AddThemeConstantOverride("outline_size",5);
        bar.AddThemeConstantOverride("separation",6);
        for(int i=0;i<slots.Length;i++)
        {
            slots[i]=new();Style(slots[i],18,"fff0cb");bar.AddChild(slots[i]);
        }
        for(int i=0;i<ghost.Length;i++)
        {
            ghost[i]=new(){Visible=false,MaterialOverride=preview,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(ghost[i]);
        }
        marker.MaterialOverride=new StandardMaterial3D{AlbedoColor=new("ffe091"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        root.AddChild(marker);marker.Visible=false;
        World=new(land);
        try
        {
            if(heat||wind){Journal=new(path);World=Journal.Open(land,heat,wind)??Settlement.New(land);}
            else if(File.Exists(path))World=Building.Load(path,land,true);
            else if(demo)World=Settlement.New(land);
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            blocked=true;World=new(land);
            try{if(Journal==null)World=Building.Load(path+".bak",land);}
            catch(Exception fail) when(fail is IOException or InvalidDataException or UnauthorizedAccessException){}
            Tell("Save unavailable · recovery view · F10 twice for new world",12);
            GD.PushWarning(ex.Message);
        }
        World.Refresh=View.Refresh;
        View.Refresh(new([],World.Pieces.Values.Select(m=>m.Data).ToArray()));
        if(demo&&!blocked)Tell(World.Conflicts.Count==0?"B   Build    ·    Meadow beyond the east fence    ·    E   Use":
            $"Your builds kept   ·   {World.Conflicts.Count} settlement placements skipped   ·   See save folder",9);
        if(register)StartSite(heat,wind,!blocked);
    }
    static void Style(Label l,int size,string color)
    {
        l.AddThemeFontSizeOverride("font_size",size);
        l.AddThemeColorOverride("font_color",new(color));
        l.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=new("102334ee"),
            CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10,
            ContentMarginLeft=14,ContentMarginRight=14,ContentMarginTop=9,ContentMarginBottom=9});
    }
    public static void Cottage(Building w,int offset=0)
    {
        void Add(Part k,int x,int z,int a=0,Stock stock=Stock.Timber,float h=0)
        {
            string why=w.Place(Piece.At(k,new(x+offset,.18f+h,z),a,stock));
            if(why!="")throw new InvalidDataException($"{k} at {x},{z} {why}");
        }
        foreach(int x in new[]{7,9})foreach(int z in new[]{-1,-3})Add(Foundation,x,z,0,Stock.Stone);
        Add(Doorway,7,0);Add(Door,7,0);Add(WindowBay,9,0);Add(Shutter,9,0);
        foreach(int z in new[]{-1,-3}){Add(Wall,6,z,2700);Add(Wall,10,z,900);}
        foreach(int x in new[]{7,9})
        {
            Add(Wall,x,-4,1800);
            Add(Roof,x,0,h:2.6f);Add(Roof,x,-4,1800,h:2.6f);
            Add(Ridge,x,-2,h:3.76f);
        }
        Add(Gable,6,-2,2700,h:2.6f);Add(Gable,10,-2,900,h:2.6f);
    }
    public void Tell(string message,float seconds=2)
    {
        notice.Text=message;countdown=seconds;notice.Visible=true;
    }
    public void Save(bool force=false)
    {
        if(blocked){if(force)Tell("Original file protected · F10 twice to start fresh");return;}
        bool write=force||World.Dirty;
        if(!write&&Map?.Dirty!=true&&Run==null)return;
        try
        {
            if(Journal!=null)
            {
                long start=GetTimestamp(),prior=Journal.ConstructionTicks;
                Journal.Commit(World,Run!,write);
                long construction=Journal.ConstructionTicks-prior;
                ConstructionSaveTicks+=construction;
                SaveTicks+=GetTimestamp()-start-construction;
            }
            else if(write){long start=GetTimestamp();World.Save(path);ConstructionSaveTicks+=GetTimestamp()-start;}
            Map?.Save(Journal?.CurrentPath??path,write);
            if(force)Tell(Map?.Dirty==true?"Construction saved · inspection save failed":"Saved   ·   "+World.Pieces.Count+" pieces");
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){Tell("Save failed · "+e.Message,6);}
    }
    bool restoreSettlement;
    void Fresh(bool settlement)
    {
        if(Now>confirm||restoreSettlement!=settlement)
        {
            restoreSettlement=settlement;confirm=Now+4;
            Tell(settlement?"Shift+F10 again within 4 seconds to archive and restore the settlement":
                "F10 again within 4 seconds to archive and clear construction",4);
            return;
        }
        confirm=0;
        try
        {
            if(!blocked)
            {
                if(Journal!=null)Journal.Commit(World,Run!,World.Dirty);
                else World.Save(path);
                Map?.Save(Journal?.CurrentPath??path,true);
            }
            var archive=path+"."+DateTime.UtcNow.Ticks;
            if(Journal!=null)Journal.Archive(archive);
            else if(File.Exists(path))File.Copy(path,archive);
            if(Map!=null&&File.Exists(path+".inspection.json"))
                File.Copy(path+".inspection.json",archive+".inspection.json");
            var next=settlement?Settlement.New(land):new Building(land);
            bool heat=Heat!=null,wind=Vane!=null;
            if(Journal!=null)Journal.Commit(next,new(heat,wind,heat?RoomChannel.Check(next.Pieces.Values):default),true,true);
            else next.Save(path);
            View.Clear();World=next;blocked=false;Tool.Origin=null;Target=0;previous=null;
            World.Refresh=View.Refresh;
            View.Refresh(new([],World.Pieces.Values.Select(m=>m.Data).ToArray()));
            if(Map!=null)
            {
                Heat?.Detach();Map.Detach();
                StartSite(heat,wind,false);
                if(Journal!=null){Run!.Restore(Journal.Head!.Run);Run.Edit(Run.State.Support);}
                Map!.Save(Journal?.CurrentPath??path,true);StoveTarget=false;
            }
            if(settlement)motor.Place(Motor.Spawn);
            Tell(settlement?"Settlement restored · prior file archived":"Construction cleared · prior file archived");
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){Tell(e.Message);}
    }
    void Result(string reason,string success){Tell(reason==""?success:reason,reason==""?.85f:2);previous=null;}
    internal bool Flying;
    internal Func<int,bool>? SurveyBlock;
    bool Obscured()
    {
        if(Target==0||SurveyBlock?.Invoke(Target)!=true)return false;
        Tell($"Blocked   ·   #{Target} is hidden by Survey   ·   I to restore visibility");
        return true;
    }
    public bool InputEvent(InputEvent ev)
    {
        if(blocked&&ev is InputEventMouseButton{ButtonIndex:MouseButton.Left,Pressed:true}&&Active)
        {
            Tell("Recovery view · F10 twice to archive and start fresh");return true;
        }
        if(ev is InputEventMouseButton{Pressed:true} button&&Active)
        {
            if(button.ButtonIndex==MouseButton.Right){Close();return true;}
            if(button.ButtonIndex!=MouseButton.Left)return false;
            if(Reason!=""||previous==null){Tell(Reason!=""?Reason:"Aim at a surface");return true;}
            string why=World.Place(Proposed,Tool.Mode,motor.Position);
            if(why==""&&(Proposed.Kind==Foundation||FloorPanel(Proposed.Kind)))Tool.Origin??=Proposed;
            Result(why,"Built   ·   "+Title(Proposed.Kind));return true;
        }
        if(ev is not InputEventKey{Pressed:true,Echo:false} e)return false;
        var key=e.PhysicalKeycode;
        if(key==Key.B){if(Active)Close();else{Active=true;previous=null;}return true;}
        if(key==Key.F9){Save(true);return true;}
        if(blocked&&(key==Key.E||Active&&key is Key.Delete or Key.C))
        {
            Tell("Recovery view · F10 twice in Build to start fresh");return true;
        }
        if((key==Key.E||Active&&key is Key.C or Key.Delete)&&Obscured())return true;
        if(key==Key.E&&!e.CtrlPressed)
        {
            if(StoveTarget&&Heat is {Installed:true} heat&&!Flying)
            {
                heat.Run.Switch();lastRevision=-1;
                Tell(heat.Run.State.Lit?$"Stove lit   ·   {heat.Run.State.Power/1000d:0.#} kW":"Stove extinguished");
                return true;
            }
            if(Target!=0&&World.Pieces.TryGetValue(Target,out var m)&&m.Data.Leaf&&distance<=3.4f)
                Result(World.Toggle(Target,motor.Position),m.Data.Open?"Closed":"Opened");
            return true;
        }
        if(!Active)return false;
        previous=null;
        if(key is >=Key.Key1 and <=Key.Key9)
        {
            int index=(int)key-(int)Key.Key1;
            if(index<Joinery.Pages[Tool.Page].Length)Tool.Select(Tool.Page,index);
            return true;
        }
        float sign=e.ShiftPressed?-1:1;
        float shift=e.AltPressed?.001f:e.CtrlPressed?.01f:.1f;
        switch(key)
        {
            case Key.Escape:Close();break;
            case Key.F10:Fresh(e.ShiftPressed);break;
            case Key.Tab:Tool.Select((Tool.Page+1)%Joinery.Pages.Length,0);break;
            case Key.R:Tool.Turn=PosMod(Tool.Turn+(int)sign*Joinery.Angles[Tool.Step],3600);break;
            case Key.T:Tool.Step=(Tool.Step+1)%Joinery.Angles.Length;break;
            case Key.X:Tool.Reset();break;
            case Key.G:Tool.Grid=PosMod(Tool.Grid+(int)sign,Joinery.Spacing.Length);break;
            case Key.V:Tool.Snap=!Tool.Snap;break;
            case Key.Q:Tool.Cycle();break;
            case Key.L:Tool.Origin=Target!=0?World.Pieces[Target].Data:null;Tell(Tool.Origin==null?"World axes":"Grid aligned to target");break;
            case Key.M:Tool.Material=(Stock)(((int)Tool.Material+1)%3);break;
            case Key.F:
                Tool.Mode=(Framing)(((int)Tool.Mode+1)%3);
                Tool.Select(Tool.Mode==Framing.Required?1:0,Tool.Mode==Framing.Direct?1:0);break;
            case Key.Pageup:Tool.Trim+=Up*shift;break;
            case Key.Pagedown:Tool.Trim+=Down*shift;break;
            case Key.Left:Tool.Trim+=Left*shift;break;
            case Key.Right:Tool.Trim+=Right*shift;break;
            case Key.Up:Tool.Trim+=Forward*shift;break;
            case Key.Down:Tool.Trim+=Back*shift;break;
            case Key.Delete:if(Target!=0)Result(World.Remove(Target),"Dismantled");else Tell("Aim at editable construction");break;
            case Key.C:if(Target!=0)Result(World.Replace(Target,Tool.Material),"Replaced");break;
            case Key.Z when e.CtrlPressed:case Key.Y when e.CtrlPressed:
                Result(World.History(key==Key.Z,motor.Position),key==Key.Z?"Undone":"Redone");break;
            default:return false;
        }
        return true;
    }
    public void Close()
    {
        Active=false;previous=null;confirm=0;lastStatus=null;panel.Visible=bar.Visible=cross.Visible=hint.Visible=marker.Visible=false;
        foreach(var m in ghost)m.Visible=false;
    }
    float distance;
    public void Hide(bool hidden)
    {
        if(hud.Visible==!hidden)return;
        hud.Visible=!hidden;
        if(hidden){previous=null;marker.Visible=false;foreach(var m in ghost)m.Visible=false;}
    }
    bool Clear(Vector3 from,Vector3 to,int id)
    {
        sight.From=from;sight.To=to;
        using var h=root.GetWorld3D().DirectSpaceState.IntersectRay(sight);
        return h.Count==0||View.Identify(h["collider"].AsGodotObject())==id&&id!=0;
    }
    public void Update(float dt,bool strike,bool flight=false)
    {
        if((autosave+=dt)>=6){autosave=0;Save();}
        countdown-=dt;notice.Visible=countdown>0;
        var size=root.GetViewport().GetVisibleRect().Size;
        void Center(Control control,float y)
        {
            control.ResetSize();control.Position=new((size.X-control.Size.X)/2,y);
        }
        if(notice.Visible)Center(notice,70);
        if(!strike&&lastCamera.Origin.DistanceSquaredTo(camera.GlobalPosition)<1e-8f&&
            lastCamera.Basis.IsEqualApprox(camera.GlobalBasis)&&lastActor.DistanceSquaredTo(motor.Position)<1e-8f&&lastRevision==World.Revision&&
            lastSize==size&&(!Active||previous!=null)&&lastActive==Active)return;
        lastCamera=camera.GlobalTransform;lastActor=motor.Position;lastRevision=World.Revision;lastSize=size;lastActive=Active;
        ray.From=camera.GlobalPosition;
        var dir=-camera.GlobalBasis.Z;
        ray.To=ray.From+dir*12;
        using var hit=root.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        var point=hit.Count==0?ray.To:hit["position"].AsVector3();
        distance=(flight?ray.From:motor.Position+Up*1.1f).DistanceTo(point);
        Target=hit.Count==0||distance>8?0:View.Identify(hit["collider"].AsGodotObject());
        var chest=flight?ray.From:motor.Position+Up*1.33f;
        if(Target!=0&&!Clear(chest,point,Target))Target=0;
        StoveTarget=false;
        if(!flight&&Heat is {Installed:true} air&&distance<=3.4f&&hit.Count>0&&hit["collider"].AsGodotObject()==stove!.Body)
        {
            sight.From=chest;sight.To=point+(point-chest).Normalized()*.02f;
            using var line=root.GetWorld3D().DirectSpaceState.IntersectRay(sight);
            StoveTarget=line.Count>0&&line["collider"].AsGodotObject()==stove!.Body;
        }
        var target=Target!=0?World.Pieces[Target].Data:default;
        string use=target.Leaf&&distance<=3.4f?"E   "+(target.Open?"Close":"Open")+"   ·   ":"";
        if(StoveTarget)use=Run!.State.Lit?"E   Extinguish stove":"E   Light stove";
        string Info()=>StoveTarget?use+"   ·   Foundry 01":Target!=0?$"{use}{Title(target.Kind)} #{Target}   {target.Stock}   {target.Life-target.Wear}/{target.Life}":"";
        if(!Active)
        {
            hint.Visible=use!="";cross.Visible=hint.Visible;
            if(hint.Visible){hint.Modulate=Colors.White;hint.Text=Info();Center(hint,size.Y-125);Center(cross,size.Y/2-21);}
            if(!blocked&&strike&&Target!=0&&distance<1.65f&&
                Forward.Rotated(Up,motor.Facing).Dot((point-chest).Normalized())>.35f)
            {
                if(Obscured())return;
                string reason=World.Hit(Target);
                Result(reason,World.Pieces.TryGetValue(Target,out var part)?$"Hit   ·   {target.Stock}   {part.Data.Life-part.Data.Wear}/{part.Data.Life}":"Broken");
            }
            return;
        }
        if(previous==null||lastFeet!=motor.Position||revision!=World.Revision||point!=lastPoint||dir!=lastDir)
        {
            long start=GetTimestamp();
            lastFeet=motor.Position;lastPoint=point;lastDir=dir;revision=World.Revision;
            Proposed=Tool.Find(World,point,ray.From,dir,flight?ray.From:motor.Position);
            bool permitted=Proposed.P.DistanceTo(chest)<=8.1f&&(Tool.Joined||hit.Count>0);
            if(previous!=Proposed||permitted!=lastAllowed||lastBody.DistanceSquaredTo(lastFeet)>.000004f||cachedRevision!=revision)
            {
                lastAllowed=permitted;lastBody=lastFeet;cachedRevision=revision;
                var plan=World.Plan(Proposed,Tool.Mode);
                Reason=permitted?World.Preview(plan,motor.Position):"Aim closer · 8 m reach";
                if(Reason==""&&Heat?.Installed==true&&plan.Any(p=>IronStove.Conflicts(new(p))))
                    Reason="Stove installation · leave clearance";
                bool valid=Reason=="";
                preview.AlbedoColor=new(1,1,1,.61f);
                preview.Emission=valid?new("308675"):new("df4139");
                for(int i=0;i<ghost.Length;i++)
                {
                    ghost[i].Visible=i<plan.Length;
                    if(i>=plan.Length)continue;
                    var p=plan[i];ghost[i].Mesh=View.Model(p.Kind,p.Stock);ghost[i].Transform=p.Pose;
                }
                previous=Proposed;
            }
            marker.Position=Tool.Marker+Up*.045f;marker.Visible=Tool.Joined;
            EvaluationTicks+=GetTimestamp()-start;Evaluations++;
        }
        Status state=new(Tool.Kind,Tool.Material,Tool.Grid,Tool.Snap,Tool.Joined,Tool.Candidates,
            Tool.Origin!=null,Proposed.Angle,Tool.Step,Tool.Mode,Tool.Trim,target,use!="",Reason,size);
        if(lastStatus==state)return;
        lastStatus=state;
        string info=Info();
        panel.Visible=hint.Visible=cross.Visible=bar.Visible=true;
        Center(cross,size.Y/2-21);
        int grid=Joinery.Spacing[Tool.Grid];
        string snap=Tool.Joined?"Joint  "+Tool.Candidates:Tool.Snap?"Seeking":"Off";
        string axis=Tool.Origin==null?"World":"Local";
        panel.Text=$"W I N D W A R D    /    BUILD    ·    {Tool.Mode}\n"+
            $"{Title(Tool.Kind)}    ·    {Tool.Material}   [M]\n"+
            $"G   {axis} grid  {(grid==0?"off":grid*.001f+" m")}     V   Snap  {snap}\n"+
            $"R   {Proposed.Angle*.1f:0.#}°     T   Step {Joinery.Angles[Tool.Step]*.1f:0.#}°     Q   Cycle\n"+
            $"Offset   {RoundToInt(Tool.Trim.X*1000)}, {RoundToInt(Tool.Trim.Y*1000)}, {RoundToInt(Tool.Trim.Z*1000)} mm\n"+
            "Tab   Kits     F   Framing     X   Reset\nDel   Remove     C   Replace     F9   Save"+
            (flight?"\nFlight   Space / Ctrl   Rise / descend":"");
        hint.Modulate=Reason==""?new("9affda"):new("ff9384");
        hint.Text=(Reason==""?"Click   ·   Place":Reason)+(info==""?"":"      /      "+info);
        Center(hint,size.Y-146);
        if(lastSlot!=Tool.Page*9+Tool.Slot)
        {
            lastSlot=Tool.Page*9+Tool.Slot;
            for(int i=0;i<9;i++)
            {
                slots[i].Visible=i<Joinery.Pages[Tool.Page].Length;
                if(!slots[i].Visible)continue;
                slots[i].Text=$"{i+1}   {Title(Joinery.Pages[Tool.Page][i])}";
                Style(slots[i],18,i==Tool.Slot?"14263b":"f1e4c9");
                if(i==Tool.Slot)slots[i].AddThemeStyleboxOverride("normal",hot);
            }
        }
        Center(bar,size.Y-79);
    }
    Vector3 lastPoint,lastDir,lastBody;
    long cachedRevision=-1;
    Vector3 lastActor;
    Transform3D lastCamera;
    Vector2 lastSize;
    long lastRevision=-1;
    bool lastActive;
}
