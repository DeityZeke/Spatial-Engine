using Godot;
using SpatialLab.Scaling;
using SpatialLab.Flow;
using V=Godot.Vector3;

internal sealed partial class WindWebLab
{
    bool authority,pairFixture;
    int overlay,inspected=-1;
    InfluenceRun? observed,baseline;
    static readonly string[] Policies=["A0   Rebuild","A1   Unit","A2   Fed faces","−X failure","−Z failure"];
    static readonly string[] Overlays=["Error","Eligible","Expiry Δ","Still","Sharing Δ"];
    int Policy=>candidate==0?0:candidate==4?1:2;
    int Level=>slice<0?B.Height/2:slice;

    void SwitchAuthority(bool value)
    {
        authority=value;pairFixture=false;overlay=0;inspected=-1;
        compare=value;mode=2;fixture=4;axis=value?3:0;
        weatherKind=0;speed=value?.25f:5;edited=false;d=16;
        Choose(value?5:4);
        Build();
    }
    void Preset(int index)
    {
        if(index<3){Choose(Eligibility.Reader(index));BindWeather();return;}
        fixture=4;axis=index==3?1:3;d=16;
        speed=.25f;weatherKind=0;pairFixture=edited=false;compare=true;
        overlay=0;mode=2;
        Build();
    }
    void InspectAt(Vector2 pos)
    {
        var origin=camera.ProjectRayOrigin(pos);
        var ray=camera.ProjectRayNormal(pos);
        if(Mathf.Abs(ray.Y)<.001f) return;
        var hit=origin+ray*((Level+.5f-origin.Y)/ray.Y);
        int x=Mathf.FloorToInt(hit.Z),k=Mathf.FloorToInt(hit.X);
        inspected=x<0 || x>=B.Width || k<0 || k>=B.Length?-1:(k*B.Height+Level)*B.Width+x;
        if(!compare && inspected>=0){compare=true;BindWeather();}
        AdvanceWeather(false);
    }
    void InfluenceMarks(Batch batch)
    {
        if(!compare || observed==null || baseline==null) return;
        if(overlay!=0)
        for(int k=0;k<B.Length;k++) for(int x=0;x<B.Width;x++)
        {
            int i=(k*B.Height+Level)*B.Width+x;
            var here=observed.Audit.Points[i];
            var old=baseline.Audit.Points[i];
            bool show=overlay switch{
                1=>here.Restore,2=>here.Until!=old.Until,
                3=>observed.Data[i].State==AirState.Still || speed==0 && observed.Data[i].State>AirState.Solid,
                _=>here.Shared!=old.Shared || here.Restore!=old.Restore};
            if(show) batch.Dot(new(k+.5f,Level+.5f,x+.5f),.35f,overlay is 1 or 3?Mint:Coral);
        }
        if(inspected>=0) batch.Dot(new(inspected/B.Area+.5f,inspected%B.Area/B.Width+.5f,inspected%B.Width+.5f),.65f,Pink);
    }
    void Inspector()
    {
        if(observed==null || inspected<0 || !compare) return;
        int k=inspected/B.Area;
        var a=observed.Audit.Points[inspected];
        var cell=B.Cell(inspected%B.Width+B.X,inspected%B.Area/B.Width+B.Y,k);
        var v=current.Sample(new(cell.X+.5f,cell.Y+.5f,cell.Z+.5f)).Velocity;
        DrawRect(new(40,166,358,265),new Color("08131ff4"));
        string[] rows=[
            $"Cell   {cell.X}, {cell.Y}, {cell.Z}    /    plane {k}",
            Policy==0?"Transport at actual strength":"Transport at unit strength",
            $"Incoming   {a.Incoming:G6}     Net   {a.Exchange:G5}",
            $"Face   {a.Face}    Share   {a.Shared}",
            $"Remaining    {Math.Max(0,a.OpenUntil-k)} → {Math.Max(0,a.Until-k)} planes",
            $"Sky   {a.Exposed}    Restore   {a.Restore}",
            $"Supply  {Math.Max(0,a.Restoration):G4}    Damping  {Math.Max(0,-a.Restoration):G4}",
            $"World m/s    {v.X:G3}, {v.Y:G3}, {v.Z:G3}",
            "Click outside the slice to clear"];
        for(int i=0;i<rows.Length;i++) DrawString(ThemeDB.FallbackFont,new(55,193+i*27),rows[i],HorizontalAlignment.Left,335,15,i==0?Pink:i==1?Mint:Ink);
    }
    void AuthorityShot()
    {
        Choose(Eligibility.Reader(shot<3?shot:shot==4?1:2));
        compare=true;fixture=4;mode=2;axis=shot==3?1:3;
        overlay=shot switch{5=>2,6=>1,7=>3,8=>4,_=>0};
        d=shot==9?3:16;
        pairFixture=shot==10;
        edited=shot==8;
        weatherKind=shot==11?2:shot==12?3:0;
        speed=shot==7?0:pairFixture?5e-10f:shot<=3?.25f:5;
        smooth=shot!=3;smoke=shot>=11;
        Build();
        if(shot==5 || pairFixture)
        {
            inspected=pairFixture?10:Enumerable.Range(0,B.Area*B.Length)
                .FirstOrDefault(i=>observed!.Audit.Points[i].Until!=baseline!.Audit.Points[i].Until && i%B.Area/B.Width==Level,-1);
            if(inspected<0) inspected=B.Area*32+Level*B.Width+32;
            AdvanceWeather(false);
        }
    }
}
