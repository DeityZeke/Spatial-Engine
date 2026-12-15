using Godot;
using SpatialLab.Refinement;
using System.IO;
using System.Text.Json;
using Direction = SpatialLab.Refinement.Direction;
using Tile = SpatialLab.Refinement.Tile;

internal partial class RefinementLab : Control
{
    private static readonly Color Ink=new("ecf5f8"),Soft=new("a3b9cd"),Sea=new("5ad9bc"),
        Gold=new("ffce72"),Blue=new("68b5ff"),Coral=new("ff806e"),Violet=new("cc98ff"),
        Line=new("294053"),Bg=new("091420"),Panel=new("102334");
    private static readonly Direction[] Compass=[new(0,0,1),new(1,0,1),new(1,0,0),new(1,0,-1),
        new(0,0,-1),new(-1,0,-1),new(-1,0,0),new(-1,0,1)];
    private static readonly string[] Stages=["Clear corridor","Mixed block","Nested detail","One terminal cell",
        "Separate branch","Unavailable brick"];
    private int width=4,level,heading,cursor,shot;
    private bool playing,mask,removing,waiting;
    private double elapsed;
    private string? folder;
    private readonly Traversal solver=new();
    private readonly List<Step> steps=[];
    private readonly List<object> captures=[];
    private readonly Dictionary<int,(Tile T,string Status)> owners=[];
    private readonly Dictionary<int,long> progress=[];
    private Vector2 Origin=>(Size-new Vector2(1440,930)*ScaleFactor)/2;
    private float ScaleFactor=>Math.Min(Size.X/1440,Size.Y/930);
    private Direction Bearing=>Compass[heading];
    private bool Faces=>mask || Bearing.Axes>1;
    private static readonly string[] Shots=["empty","split","nested","branch","unknown","collapse","binary","southeast"];
    private Step Current=>steps[cursor];

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        folder=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--refinement-check="))?.Split('=',2)[1];
        if(folder!=null) CompareBinaryLayout();
        Build();
    }

    // Cross-check only the old four-child partition. Give the structural trial
    // the same projected halo used by the environmental front.
    private void CompareBinaryLayout()
    {
        List<object> rows=[];
        foreach(var (x,y) in new[]{(0,0),(3,4),(7,7),(15,14)})
        {
            var reference=new SpatialLab.Downstream.WindScene(new(0,0,16,16,32));
            reference.Put(x,y,16,true);
            reference.Publish();
            reference.Bind(new(SpatialLab.Flow.BeamLayout.Split));
            var work=reference.Last!;
            var halo=new Scenario(4);
            for(int v=Math.Max(0,y-1);v<=Math.Min(y+1,15);v++)
                for(int u=Math.Max(0,x-1);u<=Math.Min(x+1,15);u++) halo.Edit(new(u,v,16));
            var binary=solver.Run(halo.World.Publish(),halo.Space,2);
            // The old inlet starts at four 8 m tiles. We start at one 16 m tile.
            if(binary.Splits!=work.Splits+1 || binary.Leaves!=work.OutletBeams)
                throw new InvalidOperationException("Binary partition mismatch");
            rows.Add(new{x,y,work.Splits,work.OutletBeams,structuralSplits=binary.Splits,binary.Leaves});
        }
        captures.Add(new{binaryReference=rows});
    }
    private void Build(bool remove=false)
    {
        playing=false;
        if(Bearing.Axes>1){QueueRedraw();return;}
        removing=remove && level>0;
        var s=new Scenario(6,2,Bearing.X!=0?Bearing.X:3*Bearing.Z);
        if(level>0)
        {
            int size=level==1?16:level==2?4:1;
            int p=level==1?16:level==2?20:21;
            s.Edit(new(p,p,64,size));
        }
        if(level>=4) s.Edit(new(49,9,70));
        if(level==5) s.Edit(new(8,44,64,4,true));
        steps.Clear();
        var result=solver.Run(s.World.Publish(),s.Space,width,steps);
        if(result.Open+result.Blocked+result.Unknown!=4096) throw new InvalidOperationException("Area");
        int start=0;
        if(removing)
        {
            start=steps.Count-1;
            foreach(var old in s.Shapes.ToArray()) s.Edit(old,false);
            if(solver.CollapseClear(s.World.Publish()).Active!=1) throw new InvalidOperationException("Restoration");
            level=0;
        }
        Seek(start);
    }
    private void Seek(int index)
    {
        cursor=Math.Clamp(index,0,steps.Count-1);
        owners.Clear();
        progress.Clear();
        progress[0]=0;
        owners[0]=(new(0,0,64),"launch");
        for(int i=1;i<=cursor;i++)
        {
            var e=steps[i];
            switch(e.Kind)
            {
                case "split":
                    owners.Remove(e.Id);
                    int side=e.Side/width;
                    for(int child=0;child<e.Children;child++)
                    {
                        progress[e.FirstChild+child]=e.K;
                        owners.Add(child+e.FirstChild,(new(e.U+child%width*side,e.V+child/width*side,side),"child"));
                    }
                    break;
                case "merge":
                    for(int child=0;child<e.Children;child++) owners.Remove(e.FirstChild+child);
                    owners[e.Id]=(new(e.U,e.V,e.Side),"merge");
                    progress[e.Id]=128;
                    break;
                case "pass" or "restore" or "block" or "unknown":
                    progress[e.Id]=e.Kind switch {"restore"=>128,"pass"=>e.K+e.Side,_=>e.K};
                    if(owners.TryGetValue(e.Id,out var cell)) owners[e.Id]=(cell.T,e.Kind);
                    break;
            }
        }
        if(owners.Count!=Current.Active+Current.Terminal || owners.Values.Sum(x=>x.T.Area)!=4096)
            throw new InvalidOperationException("Viewer ownership");
        QueueRedraw();
    }
    private void Advance()
    {
        int next=cursor+1;
        while(next<steps.Count-1 && steps[next].Kind=="pass" && steps[next].Id!=0) next++;
        Seek(next);
        if(cursor==steps.Count-1) playing=false;
    }
    public override async void _Process(double delta)
    {
        if(waiting) return;
        if(folder!=null)
        {
            width=shot==6?2:4;
            heading=shot==7?1:0;
            level=shot switch {0=>0,1=>1,2=>3,4=>5,_=>4};
            Build(shot==5);
            if(!Faces) Seek(shot==1?steps.FindIndex(e=>e.Kind=="split"):steps.Count-1);
            captures.Add(new{shot,width,heading,level,step=Faces?(Step?)null:Current,entries=Entry.For(Bearing).Cells,owners=Faces?0:owners.Count});
            waiting=true;
            if(DisplayServer.GetName()!="headless")
            {
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder,Shots[shot]+".png"))!=Error.Ok)
                    throw new IOException();
            }
            if(++shot<Shots.Length){waiting=false;return;}
            string label=DisplayServer.GetName()=="headless"?"headless":"rendered";
            File.WriteAllText(Path.Combine(folder,label+".json"),JsonSerializer.Serialize(captures));
            GD.Print("REFINEMENT PASS "+label);
            GetTree().Quit();
            return;
        }
        if(!playing || Faces) return;
        elapsed+=delta;
        if(elapsed>=.62){elapsed=0; Advance();}
    }
    private static Rect2 Button(int i)=>new(36+i*125,87,116,41);
    public override void _GuiInput(InputEvent e)
    {
        if(folder!=null || e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        for(int i=0;i<11;i++)
        {
            if(!Button(i).HasPoint((click.Position-Origin)/ScaleFactor)) continue;
            if(Faces && i<7) return;
            switch(i)
            {
                case 0: if(cursor==steps.Count-1) Seek(0); playing=!playing; elapsed=0; break;
                case 1: playing=false; Advance(); break;
                case 2: level=Math.Min(3,level+1); Build(); playing=true; break;
                case 3: level=4; Build(); playing=true; break;
                case 4: level=5; Build(); playing=true; break;
                case 5: Build(true); playing=true; break;
                case 6: width=6-width; Build(); playing=true; break;
                case 7: heading=(heading+1)%8; mask=false; Build(); break;
                case 8: if(Bearing.Axes>1) { heading=(heading+1)%8; mask=false; Build(); } else mask=!mask; break;
                case 9: level=heading=0; width=4; mask=false; Build(); break;
                case 10: QueueFree(); return;
            }
            QueueRedraw(); AcceptEvent(); return;
        }
    }

    private void Text(float x,float y,string value,int size,Color color)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),value,HorizontalAlignment.Left,-1,size,color);
    private void Box(float x,float y,float w,float h,Color color)=>DrawRect(new(x,y,w,h),color);
    private static Color Hue(string state)=>state switch
    {
        "pass" or "restore"=>Sea,"child"=>Blue,"block"=>Coral,"unknown"=>Violet,"merge"=>new("b7ec68"),_=>Gold
    };
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),Bg);
        DrawSetTransform(Origin,0,Vector2.One*ScaleFactor);
        Text(36,53,"Footprint laboratory",32,Ink);
        Text(430,50,"SPATIAL LAB    /    4B-R",16,Sea);
        Text(993,50,Faces?"ENTRY GEOMETRY     /     4 × 4 × 4":"CARDINAL TRAVERSAL     /     16 m INLET",16,Soft);
        string[] labels=[playing?"Pause":cursor==0?"Launch":"Play","Step",level==0?"Mix block":level<3?"Go deeper":"One cell",
            "Add branch","Unknown","Remove all",width==4?"Wide  4×":"Binary  2×","Travel  "+Bearing.Compass,
            Faces?"Traverse":"Entry mask","Reset","Home"];
        for(int i=0;i<labels.Length;i++)
        {
            Rect2 b=Button(i);
            bool disabled=Faces && i<7;
            DrawRect(b,disabled?Panel:i==0||i is 7 or 8?Sea:Line);
            Text(b.Position.X+12,b.Position.Y+27,labels[i],16,disabled?Soft:i==0||i is 7 or 8?Bg:Ink);
        }
        Box(36,155,675,704,Panel); Box(731,155,673,424,Panel); Box(731,598,673,261,Panel);
        if(Faces){DrawMasks();return;}
        var e=Current;
        Text(68,199,removing?"Reverse refinement":Stages[level],25,Ink);
        Text(500,196,$"{e.Kind.ToUpperInvariant()}   /   {cursor+1} of {steps.Count}",15,Gold);
        foreach(var (tile,status) in owners.Values)
        {
            var r=new Rect2(86+tile.U*9,225+(64-tile.V-tile.Side)*9,tile.Side*9,tile.Side*9);
            Color color=Hue(status);
            DrawRect(r.Grow(-1),color.Darkened(status=="pass"?.55f:.30f));
            DrawRect(r.Grow(-1),color,false,1.3f);
        }
        if(e.Kind is "split" or "revisit")
            DrawRect(new(86+e.U*9,225+(64-e.V-e.Side)*9,e.Side*9,e.Side*9),Gold,false,4);
        Text(86,832,$"U   /   {(Bearing.X==0?"X":"Z")}        V   /   Y up             Finest cell   0.25 m        Area   256 m²",16,Soft);
        Text(761,197,"Coverage along travel",22,Ink);
        Text(1168,196,"INLET    →    EXIT",15,Sea);
        Vector2 P(float u,float v,float k)=>new(779+u*2.6f+k*3.2f,485-v*3.45f+u*.79f-k*.36f);
        foreach(int z in new[]{0,64,128})
            DrawPolyline([P(0,0,z),P(64,0,z),P(64,64,z),P(0,64,z),P(0,0,z)],Soft,1.3f);
        foreach(int x in new[]{0,64}) foreach(int y in new[]{0,64}) DrawLine(P(x,y,0),P(x,y,128),Line,2);
        foreach(var (id,(tile,status)) in owners)
        {
            int u=tile.U,v=tile.V,s=tile.Side;
            float k=e.Kind=="exit" && status is not ("block" or "unknown")?128:progress[id];
            Color color=Hue(status);
            Vector2[] face=[P(u,v,k),P(u+s,v,k),P(u+s,v+s,k),P(u,v+s,k)];
            DrawColoredPolygon(face,new Color(color,.38f));
            DrawPolyline([..face,face[0]],color,1);
            DrawLine(P(u+s*.5f,v+s*.5f,0),P(u+s*.5f,v+s*.5f,k),new Color(color,.42f),1);
        }
        Text(764,562,"0 m                                      16 m                                       32 m",16,Soft);
        bool complete=e.Kind=="exit" || cursor==steps.Count-1;
        float min=owners.Values.Min(x=>x.T.Side)/4f;
        int depth=(int)Math.Round(Math.Log(16/min,width));
        string[] keys=["Depth / size","Active leaves","Generated","Queries","Terminated","Merges","Blocked","Unresolved"];
        string[] vals=[$"{depth} / {min:g} m",$"{e.Active}",$"{e.Records}",$"{e.Queries}",$"{e.Terminal}",$"{e.Merges}",$"{e.Blocked/16d:g} m²",$"{e.Unknown/16d:g} m²"];
        for(int i=0;i<8;i++)
        {
            float x=761+i%4*161,y=634+i/4*79;
            Text(x,y,keys[i],16,Soft); Text(x,y+32,vals[i],22,i==6?Coral:i==7?Violet:Ink);
        }
        float open=4096-e.Blocked-e.Unknown;
        Box(761,773,610,10,Violet); Box(761,773,610*(4096-e.Unknown)/4096,10,Coral);Box(761,773,610*open/4096,10,Sea);
        Text(761,828,$"Incoming  256 m²       {(complete?"Transmitted":"Pending")}  {open/16:g} m²",20,Sea);
        string[] legend=["Incoming / mixed","Child","Passed","Blocked","Unresolved","Recombined"];
        string[] codes=["launch","child","pass","block","unknown","merge"];
        for(int i=0;i<6;i++){Box(45+i*229,891,14,14,Hue(codes[i]));Text(69+i*229,905,legend[i],17,Ink);}
    }

    private void DrawMasks()
    {
        var d=Bearing;
        var m=Entry.For(d);
        Text(68,201,"Incoming cells by height",24,Ink);
        Text(68,233,"Top view   /   north −Z, east +X",17,Soft);
        for(int y=0;y<4;y++)
        {
            int left=130+y%2*280,top=281+y/2*280;
            Text(left,top-10,$"Y = {y}",16,Soft);
            for(int z=0;z<4;z++) for(int x=0;x<4;x++)
            {
                ulong bit=1UL<<Entry.Index(x,y,z);
                bool side=(m.X&bit)!=0,front=(m.Z&bit)!=0;
                var color=side&&front?Gold:side?Blue:front?Sea:Line;
                Box(left+48*x,top+48*z,44,44,color);
                if(side||front) Text(left+48*x+11,top+48*z+29,side&&front?"XZ":side?"X":"Z",16,Bg);
            }
        }
        Text(763,200,"Physical entry faces",23,Ink);
        Vector2 P(int x,int y,int z)=>new(1065+(x-z)*65,365+(x+z-4)*23-(y-2)*43);
        // Reflect the camera toward the inlet to expose both receiving sides.
        for(int y=0;y<4;y++) for(int i=0;i<4;i++)
        {
            if(d.X!=0) DrawColoredPolygon([P(0,y,i),P(0,y+1,i),P(0,y+1,i+1),P(0,y,i+1)],Blue);
            if(d.Z!=0) DrawColoredPolygon([P(i,y,0),P(i,y+1,0),P(i+1,y+1,0),P(i+1,y,0)],Sea);
        }
        for(int a=0;a<=4;a++)
        {
            DrawLine(P(0,0,a),P(0,4,a),Line,2); DrawLine(P(a,0,0),P(a,4,0),Line,2);
            DrawLine(P(0,a,0),P(0,a,4),Line,2); DrawLine(P(0,a,0),P(4,a,0),Line,2);
        }
        Text(762,549,$"Inlet view     /     travel {d.Compass}     /     ({d.X}, 0, {d.Z})",17,Soft);
        Text(765,652,$"{m.Cells} unique cells      {m.Patches} physical faces",24,Ink);
        Text(765,705,$"Projected area     {m.Projection:F3} m²",22,Sea);
        Text(765,767,"Shared cells keep both oriented face contributions.",18,Soft);
        Text(765,807,"Face counts alone cannot determine the beam count.",18,Soft);
        Text(45,903,"Travel cycles eight horizontal directions. Traverse returns to a cardinal experiment. Diagonal views show masks only.",18,Ink);
    }
}
