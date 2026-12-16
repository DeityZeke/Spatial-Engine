using Godot;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;
using V=Godot.Vector3;
using P=System.Numerics.Vector3;
using H=SpatialLab.Scaling.Heading;

internal sealed partial class WindWebLab
{
    static readonly Rect2 DirectionEntry=new(1264,17,150,32);
    static readonly Rect2 PowerD=new(1064,350,325,28);
    static readonly Vector2 DialD=new(1147,247);
    static readonly string[] ReadersD=["D0   Solve","D1   4 near","D2   4 blend","D3   8 near","D4   8 blend"];
    static readonly string[] PlayD=["Manual","Slow","Moderate","Rapid","Oscillate","Combined"];
    bool directional,streakD=true;
    int readerD=4,playD,tickD,displayD,cycleD;
    double bearing=22.5,pivotD;
    P probeD;
    DirectionCache bankD=new();
    DirectionView directionView,controlD;
    readonly DirectionView[] alternatives=new DirectionView[5];
    readonly P[] streamD=new P[480];
    readonly bool[] issuedD=new bool[480];

    void StartDirections()
    {
        directional=true;
        normalized=authority=pairFixture=compare=edited=paused=false;
        mode=2;fixture=4;axis=2;d=16;speed=5;smoke=false;
        readerD=4;playD=tickD=displayD=cycleD=0;
        bearing=22.5;bankD=new();
        shots=["Turn1","Turn2","Turn3","Turn4","Turn5","Turn6","Four","Eight","Reference","Door","Smoke"];
    }
    WebCase DirectionScene()
    {
        cycleD=0;Array.Clear(issuedD);
        probeD=fixture switch{0=>new(.5f,.5f,.5f),2=>new(14.5f,3.5f,8.5f),_=>new(folder!=null && !OS.GetCmdlineUserArgs().Contains("--air-probe")?-13.5f:-14.5f,2.5f,-1.5f)};
        return DirectionalScenes.Get(fixture switch{0=>edited?"closed":"wall",2=>"posts",_=>edited?"door":"ordinary"});
    }
    void BindDirection()
    {
        var s=source.Scene;
        for(int i=1;i<=4;i++) alternatives[i]=bankD.Bind(s,d,i,bearing,speed);
        controlD=default;
        if(compare || readerD==0)
        {
            controlD=bearing%45==0?alternatives[4]:H.Prepare(s,d,bearing).Acquire(speed);
            alternatives[0]=controlD;
        }
        directionView=alternatives[readerD];
        QueueRedraw();
    }
    void StepDirection()
    {
        if(playD==0 || tickD++%3!=0) return;
        double t=(tickD-1)/30d;
        bearing=H.Wrap(playD switch{
            4=>pivotD+Math.Sin(3*t)*8,
            _=>pivotD+t*(playD==1?6:playD==3?72:24)});
        if(playD==5) speed=WeatherRun.Strength(2,t);
        BindDirection();
    }
    void PlayDirection(int value)
    {
        playD=value;tickD=0;pivotD=bearing;paused=false;
    }
    void DirectionShot()
    {
        if(shot==0){PlayDirection(3);pivotD=0;Build();return;}
        if(shot<6) return;
        playD=0;compare=true;displayD=1;
        readerD=shot==6?2:shot==8?0:4;
        bearing=shot>=9?67.5:22.5;
        if(shot==9){edited=true;Build();return;}
        if(shot==10){smoke=true;displayD=0;compare=false;}
        BindDirection();
    }
    void DirectionInput(Vector2 p,bool drag)
    {
        var q=p-DialD;
        if(q.Length()<=84)
        {
            bearing=H.Wrap(Math.Round(Math.Atan2(q.Y,q.X)*180/Math.PI,1));playD=0;
        }
        else if(PowerD.HasPoint(p)){speed=Math.Clamp(Mathf.Round((p.X-PowerD.Position.X)*400/PowerD.Size.X)/10,0,40);playD=0;}
        else if(drag) return;
        else if(view.HasPoint(p))
        {
            var a=camera.ProjectRayOrigin(p-view.Position);
            var v=camera.ProjectRayNormal(p-view.Position);
            if(Math.Abs(v.Y)<1e-5) return;
            var h=a+v*((Level+.5f-a.Y)/v.Y);
            if(h.Z<0 || h.Z>=B.Width || h.X<0 || h.X>=B.Length) return;
            probeD=new(B.X+MathF.Floor(h.Z)+.5f,B.Y+Level+.5f,B.Inlet+MathF.Floor(h.X)+.5f);
        }
        else
        {
            int index=-1;
            for(int i=0;i<20;i++) if(Button(i).HasPoint(p)) index=i;
            for(int i=0;i<14;i++) if(Toggle(i).HasPoint(p)) index=i+20;
            switch(index)
            {
                case -1:return;
                case <5:readerD=index;break;
                case <10:PlayDirection(index-5);break;
                case 10:case 11:case 12:fixture=index==10?4:index==11?0:2;edited=false;Build();return;
                case 13:d=19-d;Build();return;
                case 14:if(fixture!=2){edited=!edited;Build();}return;
                case 15:bearing=H.Wrap(bearing+180);playD=0;break;
                case 16:PlayDirection(5);break;
                case 17:paused=!paused;break;
                case 18:StartDirections();Build();return;
                case 19:directional=false;mode=0;axis=0;fixture=4;mist.Visible=false;Build();return;
                case 20:smooth=!smooth;break;
                case 21:smoke=!smoke;break;
                case 22:streakD=!streakD;break;
                case 23:compare=!compare;displayD=compare?1:0;break;
                case 24:displayD=(displayD+1)%4;compare=displayD==1;break;
                case 25:mode=mode==2?0:2;DrawScene();break;
                case 26:speed=0;playD=0;break;
                case 27:case 28:case 29:case 30:case 31:case 32:
                    bearing=new[]{0,22.5,45,67.5,90,315}[index-27];playD=0;break;
                case 33:QueueFree();return;
            }
        }
        BindDirection();AdvanceDirections(false);
    }

    void AdvanceDirections(bool move=true)
    {
        Batch batch=new(),cloud=new();
        V Screen(P p)=>new(p.Z-B.Inlet,p.Y-B.Y,p.X-B.X);
        if(move)
        {
            // Eight fixed emitters. Staggered renewal leaves a bounded two-second history.
            for(int j=0;j<8;j++)
            {
                int i=cycleD*8+j;
                streamD[i]=fixture==0?new P(-6+j*1.75f,.5f,-6):
                    fixture==2?new P(8+j*2,3.5f,3):new P(-22+j*5,4.5f,-10);
                issuedD[i]=true;
            }
            cycleD=(cycleD+1)%60;
            tick=(tick+1)%16;
        }
        for(int i=0;i<tracers.Length+streamD.Length;i++)
        {
            bool streak=i>=tracers.Length;
            int index=i-tracers.Length;
            if(streak && !issuedD[index]) continue;
            var p=streak?streamD[index]:tracers[i];
            var a=directionView.Sample(p);
            if(a.State<=AirState.Solid)
            {
                if(streak) issuedD[index]=false;else Seed(i);
                continue;
            }
            if(move)
            {
                var v=smooth?directionView.Smooth(p,a.Velocity):a.Velocity;
                int steps=Math.Max(4,(int)Math.Ceiling(v.Length()/24));
                for(int j=0;j<steps;j++)
                {
                    var next=p+v/(steps*30);
                    if(WindTracks.Sweep(source.Dense,p,next)<=AirState.Solid) break;
                    p=next;
                }
                if(streak) streamD[index]=p;
                else trails[i,tick]=tracers[i]=p;
            }
            if(streak && !streakD) continue;
            var world=Screen(p);
            if(smoke) cloud.Puff(world,camera.Basis.X*.55f,camera.Basis.Y*.55f,.35f);
            else if(streak) batch.Dot(world,.11f,Mint);
            else
            {
                batch.Line(Screen(trails[i,(tick+1)%16]),world,Ink);
                batch.Dot(world,.11f,Ink);
            }
        }
        mist.Visible=smoke;
        if(smoke) cloud.Upload(mist,true);
        for(int x=0;x<B.Width;x++)
        for(int z=0;z<B.Length;z++)
        {
            P p=new(B.X+x+.5f,B.Y+Level+.5f,B.Inlet+z+.5f);
            var v=directionView.Sample(p,out var before);
            var pos=Screen(p);
            if(displayD==1 && compare)
            {
                float e=P.Distance(controlD.Sample(p).Velocity,v.Velocity)/Math.Max(.001f,speed);
                if(e>.05) batch.Dot(pos,.19f+Math.Min(.27f,e*.18f),Gold.Lerp(Coral,Math.Min(1,e)));
            }
            if(displayD==2 && H.Squared(before)>16d*speed*speed) batch.Dot(pos,.4f,Pink);
            if(displayD==3 && speed>0 && v.Velocity.Length()<.01*speed &&
                directionView.First.Read(p).Velocity.Length()>.01 && directionView.Second.Read(p).Velocity.Length()>.01)
                batch.Dot(pos,.4f,Blue);
            if(x%Math.Max(1,B.Width/16)==0 && z%Math.Max(1,B.Length/18)==0 && v.Velocity!=default)
            {
                var u=v.Velocity;
                batch.Arrow(pos,pos+new V(u.Z,u.Y,u.X)*Math.Min(.36f,3/u.Length()),Gold);
            }
        }
        batch.Dot(Screen(probeD),.48f,Pink);
        batch.Upload(particles);QueueRedraw();
    }

    static string FormatWind(P v)=>$"{v.X:F2}   {v.Y:F2}   {v.Z:F2}";
    void DrawDirections()
    {
        void Text(float x,float y,string label,int size,Color ink,float width=-1)=>
            DrawString(ThemeDB.FallbackFont,new(x,y),label,HorizontalAlignment.Left,width,size,ink);
        void Tab(Rect2 r,string label,bool on=false)
        {
            DrawRect(r,on?Mint:Slate);
            Text(r.Position.X+9,r.Position.Y+22,label,15,on?Bg:Ink,r.Size.X-12);
        }
        Text(26,41,"Directional wind",29,Ink);
        Text(320,39,"G2    /    HORIZONTAL RESPONSE",16,Mint);
        Text(750,39,$"{Names[fixture]}     /     {ReadersD[readerD]}     /     E{d}     /     {PlayD[playD]}",17,Soft);
        Text(1280,39,paused?"Paused":"Live    30 Hz",16,Gold);
        for(int i=0;i<5;i++)
        {
            Tab(Button(i),ReadersD[i],i==readerD);
            Tab(Button(i+5),PlayD[i],i==playD);
        }
        string[] actions=["Workshop","Wall","Posts",$"Recovery  {d} m",fixture==2?"Fixed posts":(edited^(fixture==0))?"Close door":"Open door",
            "Reverse","Combined",paused?"Resume":"Pause","Reset","G0 inspector"];
        for(int i=0;i<10;i++) Tab(Button(i+10),actions[i],i==0 && fixture==4 || i==1 && fixture==0 || i==2 && fixture==2 || i==6 && playD==5);
        DrawTextureRect(viewport.GetTexture(),view,false);
        DrawRect(view,Slate,false,1);
        Text(28,776,$"Click to inspect   /   Shift + scroll height   {Level+B.Y} m    /    Gold vectors    /    Mint streaks    /    Pink probe",16,Soft);
        string[] options=[smooth?"Interpolated":"Raw cells","Smoke","Streaklines","Compare",new[]{"Vectors","Error","Clamped","Cancellation"}[displayD],
            "G0 wireframe","Calm","0°","22.5°","45°","67.5°","90°","315°","Home"];
        for(int i=0;i<14;i++) Tab(Toggle(i),options[i],i switch{0=>smooth,1=>smoke,2=>streakD,3=>compare,5=>mode==0,_=>false});
        DrawRect(new(1044,152,370,718),Panel);
        DrawCircle(DialD,67,Slate);
        var pair=directionView.Weights;
        for(int j=0;j<8;j++)
        {
            var unit=Vector2.FromAngle(j*Mathf.Pi/4);
            bool active=readerD!=0 && (j==pair.A || j==pair.B);
            DrawCircle(DialD+unit*64,active?6:3,active?Mint:Soft);
        }
        var arrow=Vector2.FromAngle((float)(bearing*Math.PI/180))*55;
        DrawLine(DialD,DialD+arrow,Gold,3,true);DrawCircle(DialD+arrow,5,Gold);
        Text(1138,175,"N",14,Soft);Text(1220,252,"E",14,Soft);
        Text(1250,217,$"{bearing:F1}°",27,Ink);
        Text(1250,250,$"{speed:F1} m/s",19,Gold);
        Text(1250,279,"Drag the dial",14,Soft);
        Text(1066,340,"Inlet strength",16,Soft);
        DrawRect(new(1064,361,325,5),Slate);DrawCircle(new(1064+speed*325/40,363),7,Mint);
        var v=directionView.Sample(probeD,out var before);
        Text(1064,406,$"Probe   {probeD.X}   {probeD.Y}   {probeD.Z}     /    {v.State}",16,Ink,335);
        var one=directionView.First;var two=directionView.Second;
        void Row(int i,string label,string value,Color color)
        {
            Text(1064,437+i*25,label,14,Soft,132);Text(1197,437+i*25,value,15,color,205);
        }
        Row(0,$"{one.Angle:F1}°  ×  {pair.First:F3}",FormatWind(one.Read(probeD).Velocity),Mint);
        Row(1,$"{two.Angle:F1}°  ×  {pair.Second:F3}",FormatWind(two.Read(probeD).Velocity),Mint);
        Row(2,"Unclipped",FormatWind(before),Soft);
        Row(3,"Published",FormatWind(v.Velocity),Gold);
        Row(4,"Local speed",$"{v.Velocity.Length():F2} m/s",Gold);
        for(int j=1;j<=4;j++) Row(4+j,ReadersD[j],FormatWind(alternatives[j].Sample(probeD).Velocity),readerD==j?Mint:Ink);
        if(compare || readerD==0)
        {
            var r=controlD.Sample(probeD).Velocity;
            double mag=r.Length()*v.Velocity.Length();
            string angle=mag>1e-8?$"{Math.Acos(Math.Clamp(P.Dot(r,v.Velocity)/mag,-1,1))*180/Math.PI:F1}°":"—";
            Row(9,"D0 reference",FormatWind(r),Ink);
            Row(10,"Difference",$"{P.Distance(r,v.Velocity):F3} m/s    {angle}",Coral);
        }
        else Row(9,"D0 reference","Enable Compare",Soft);
        Text(1064,736,$"Eight cached   /   {bankD.Payload/1048576d:F2} MiB",16,Mint);
        for(int j=0;j<8;j++) Text(1064+168*(j/4),767+25*(j%4),$"{45*j,3}°    {bankD[j]!.Payload/1024d:F0} KiB",14,Soft);
    }
}
