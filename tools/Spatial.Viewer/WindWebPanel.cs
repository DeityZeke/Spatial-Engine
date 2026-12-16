using Godot;
using SpatialLab.Flow;
using SpatialLab.Scaling;

internal sealed partial class WindWebLab
{
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),Bg);
        DrawSetTransform(Origin,0,Vector2.One*ScaleFactor);
        void Text(float x,float y,string s,int size,Color ink,float max=-1)=>
            DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,max,size,ink);
        void Tab(Rect2 r,string s,bool active=false)
        {
            DrawRect(r,active?Mint:Slate);
            Text(r.Position.X+10,r.Position.Y+23,s,15,active?Bg:Ink,r.Size.X-13);
        }
        if(directional){DrawDirections();return;}
        if(normalized){DrawWeather();return;}
        Tab(Toggle(13),"G1 weather",true);
        Text(26,42,"Wind traversal web",29,Ink);
        Text(346,40,"SPATIAL LAB    /    G0",16,Mint);
        string direction=B.Axis switch{1=>"+X",-1=>"−X",3=>"+Z",_=>"−Z"};
        Text(650,40,$"{B.Width} × {B.Height} × {B.Length} m    /    travel {direction}    /    {source.Scene.Flow.Sample(default).Length():G3} m/s",17,Soft);
        Text(1020,40,edited?"EDITED":"REFERENCE   /   1 m",15,Gold);
        Tab(DirectionEntry,"G2 directions",true);
        string[] labels=[..Names,"Home",$"Recovery  {d} m",raw?"Raw spans":"Condensed",
            new[]{"Glass + web","Wire only","Geometry","Solid + web"}[mode],
            new[]{"Resolution","Speed","Length","State"}[color],
            depth==0?"All depths":$"Side   {1<<(depth-1)} m",slice<0?"All heights":$"Slice   {slice+B.Y} m",
            fixture switch{0 or 4=>edited?"Restore door":"Toggle door",2=>edited?"Add post":"Remove post",
                1=>edited?"Remove cell":"Add cell",_=>"—"},fixture==4?$"Inlet   {direction}":"—",paused?"Resume":"Pause","Reset"];
        for(int i=0;i<labels.Length;i++) Tab(Button(i),labels[i],i==fixture);
        DrawTextureRect(viewport.GetTexture(),view,false);
        DrawRect(view,Slate,false,1);
        DrawRect(new(38,164,474,32),new Color("08131fe8"));
        Text(48,186,$"Edges  {visible.Count:N0} / {web.Edges:N0}      Filtered  {qualifying:N0}      Step  {step}/{B.Length}",14,Ink);
        Text(28,776,color switch{0=>"8 m   ·   4 m   ·   2 m   ·   1 m",1=>"Speed    0 → 3+ m/s",2=>"Length    1 → 16+ m",_=>"Exposed  /  modified  /  still"},15,Soft);
        if(color==0)
        {
            DrawLine(new(27,783),new(57,783),new Color("7779ec"),3);
            DrawLine(new(78,783),new(108,783),Blue,3);
            DrawLine(new(128,783),new(158,783),Mint,3);
            DrawLine(new(175,783),new(205,783),Gold,3);
        }
        Text(270,776,"Split",15,Pink); Text(345,776,"Merge",15,Green);
        Text(423,776,"Route",15,Mint);Text(500,776,"Exchange",15,new Color("bba2ff"));
        Text(618,776,"Stop",15,Coral);Text(696,776,"Recovery",15,Gold);
        Text(826,776,"Wind  /  tracers",15,Ink);
        for(int i=0;i<Layers.Length;i++) Tab(Toggle(i),Layers[i],layers[i]);
        DrawRect(new(1044,152,370,624),Panel);
        Text(1062,184,"Capture",22,Ink);
        Text(1210,184,$"{ratio:F2}× span reduction",15,Mint);
        var w=source.Work;
        void Row(int n,string caption,string value,Color? ink=null)
        {
            Text(1062,216+n*25,caption,15,Soft);
            Text(1232,216+n*25,value,15,ink??Ink,174);
        }
        Row(0,"Vertices / edges",$"{web.Vertices:N0} / {web.Edges:N0}");
        Row(1,"Events / spans",$"{source.Log!.Total:N0} / {web.Spans:N0}");
        Row(2,"Peak / outlet beams",$"{w.PeakBeams:N0} / {w.OutletBeams:N0}");
        Row(3,"Splits / merges",$"{w.Splits:N0} / {w.Merges:N0}");
        Row(4,"Finest / depth",$"{finest} m / {source.Scene.Geometry.Lattice.MaxDepth-System.Numerics.BitOperations.Log2((uint)finest)}");
        Row(5,"Topology",$"{web.Topology/1024d:N1} KiB");
        Row(6,"Reader payload",$"{web.Payload/1024d:N1} KiB",Mint);
        Row(7,"Dense / ratio",$"{source.Dense.PayloadBytes/1024d:N0} KiB / {(double)web.Payload/source.Dense.PayloadBytes:P0}");
        Row(8,"Captured build",$"{buildMs:F2} ms");
        Row(9,"Display CPU",$"{drawMs:F2} ms");
        DrawLine(new(1062,461),new(1394,461),Slate);
        if(selected<0)
        {
            Text(1062,497,"Inspect a connection",20,Ink);
            Text(1062,532,"Click any visible edge or endpoint.",16,Soft);
            Text(1062,566,"Lines show ownership and transfers.",16,Soft);
            Text(1062,592,"Wind arrows show sampled velocity.",16,Soft);
            Text(1062,636,"A branch can have several sources.",16,Soft);
            Text(1062,662,"Use Next link before following it.",16,Soft);
            Text(1062,704,$"Faces  {Math.Min(60000,faces):N0} / {faces:N0}",15,Soft);
            Text(1062,740,"Geometry edits rebuild from scratch.",15,Gold);
        }
        else
        {
            Link edge=web.Edge(selected);
            var a=web.Point(edge.A);var b=web.Point(edge.B);
            Text(1062,491,$"#{selected}    {web.Roles[selected]}    {edge.A} → {edge.B}",18,Ink);
            var cell=B.Cell(B.X+a.X,B.Y+a.Y,a.K);
            var level=source.Scene.Geometry.Lattice.MaxDepth-System.Numerics.BitOperations.Log2((uint)a.Side);
            var pos=B.World(new(B.X+a.X+a.Side*.5f,B.Y+a.Y+a.Side*.5f,B.Inlet+a.K));
            Row(12,"Lattice cell",$"{cell.X}, {cell.Y}, {cell.Z}");
            Row(13,"World anchor",$"{pos.X:g}, {pos.Y:g}, {pos.Z:g}");
            Row(14,$"Depth {level} / side",$"{a.Side} → {b.Side} m");
            Row(15,"Area / axial span",$"{a.Side*a.Side} m² / {b.K-a.K} m");
            Row(16,"In / out edges",$"{incoming.Count} / {outgoing.Count}   ·   link {child+1}");
            if(a.K<B.Length)
            {
                var q=web.At(a.X,a.Y,a.K);
                var v=q.Velocity;
                Row(17,"Reconstructed cell",q.State.ToString(),Mint);
                Row(18,"Resultant m/s",$"{v.X:F2}, {v.Y:F2}, {v.Z:F2}");
            }
            if(selected>=web.TransferStart) Row(19,"Transient debit",web.Transfers[selected-web.TransferStart].ToString("G5"),Gold);
            else Row(19,"Connection",web.Roles[selected] switch{Mark.Split=>"Parent → child",Mark.Merge=>"Child → parent",_=>"Coverage"});
            Row(20,"Index + type",$"{web.EdgeBytes/web.Edges+1} B   ·   site 6 B");
            Text(1062,750,"White selection     Pink in     Mint out",15,Soft);
        }
        string[] moves=["Upstream","Downstream","Next link",isolate?"Show all":"Isolate","Focus","Clear"];
        for(int i=0;i<6;i++) Tab(Action(i),moves[i]);
        Text(26,907,exported??"Right drag   Orbit      WASD + QE   Move      Wheel   Zoom      Shift + wheel   Slice      Ctrl + wheel   Plane      Click   Inspect      O   Export OBJ",16,Soft);
    }
}
