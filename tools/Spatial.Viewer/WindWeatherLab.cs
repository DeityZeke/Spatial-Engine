using Godot;
using SpatialLab.Scaling;
using SpatialLab.Flow;
using P=System.Numerics.Vector3;
using V=Godot.Vector3;
using Clock=System.Diagnostics.Stopwatch;

internal sealed partial class WindWebLab
{
    static readonly string[] ReaderNames=["Full solve","Unit dense","Unit blocks","Unit graph","Direct blocks"];
    static readonly string[] WeatherNames=["Manual","Ramp","Variable","Gust","Abrupt"];
    bool normalized,smooth=true,smoke,compare;
    int candidate=4,weatherKind,builds,changes,hits,differences,weatherTick;
    float speed=5,error;
    double solveTime,checkTime,readTime;
    long queryCount,samples;
    WeatherCache weather=new(4);
    WeatherView current;
    string lastUpdate="";
    readonly MeshInstance3D mist=new();
    readonly List<V> errors=[];
    static readonly Rect2 SliderArea=new(1065,253,326,28);

    void BindWeather()
    {
        long t=Clock.GetTimestamp();
        var prior=current.Response;
        current=weather.Bind(source.Scene,d,speed,out var work);
        if(work!=null)
        {
            solveTime=Clock.GetElapsedTime(t).TotalMilliseconds;
            builds++;
            queryCount+=work.Queries;
            lastUpdate=prior==null?"Prepared":!prior.Matches(source.Scene,d,prior.Speed)?"Input invalidated":"New solve";
        }
        else {hits++;lastUpdate="Scalar reuse";}
        observed=baseline=null;
        error=0;differences=0;checkTime=0;errors.Clear();
        if(compare)
        {
            t=Clock.GetTimestamp();
            var reference=new WeatherResponse(source.Scene,d,0,speed,out _,out _,out _).Acquire(speed);
            for(int z=0;z<B.Length;z++) for(int y=0;y<B.Height;y++) for(int x=0;x<B.Width;x++)
            {
                var p=B.World(new(B.X+x+.5f,B.Y+y+.5f,B.Inlet+z+.5f));
                var a=reference.Sample(p);var b=current.Sample(p);
                if(WebField.Equal(a,b)) continue;
                differences++;
                float e=P.Distance(a.Velocity,b.Velocity);
                error=Math.Max(error,e);
                if(e>.01*speed && errors.Count<5000) errors.Add(new(z+.5f,y+.5f,x+.5f));
            }
            if(authority)
            {
                baseline=new(source.Scene,d,false,speed);
                observed=Policy==0?baseline:new(source.Scene,d,Policy==2);
            }
            checkTime=Clock.GetElapsedTime(t).TotalMilliseconds;
        }
        QueueRedraw();
    }
    void SetSpeed(float value)
    {
        if(speed==value) return;
        speed=value;changes++;
        BindWeather();
    }
    void WeatherStep()
    {
        if(directional){StepDirection();return;}
        if(normalized && weatherKind!=0 && weatherTick++%3==0)
            SetSpeed(WeatherRun.Strength(weatherKind,(weatherTick-1)/30d));
    }

    void AdvanceWeather(bool move=true)
    {
        Batch batch=new(),cloud=new();
        V Project(P p)=>new(p.Z-B.Inlet,p.Y-B.Y,p.X-B.X);
        if(move) tick=(tick+1)%16;
        long t=Clock.GetTimestamp();
        for(int i=0;move && i<tracers.Length;i++)
        {
            var p=tracers[i];
            var world=B.World(p);
            var a=current.Sample(world);
            samples++;
            if(a.State<=AirState.Solid) {Seed(i);continue;}
            var v=B.Local(smooth?current.Smooth(world,a.Velocity,out _):a.Velocity);
            var next=p+v/30;
            bool exit=false;
            int steps=Math.Max(1,(int)Math.Ceiling(v.Length()/6));
            for(int j=1;j<=steps;j++)
            {
                var state=current.Sample(B.World(P.Lerp(p,next,(float)j/steps))).State;
                if(state==AirState.Solid){next=p;break;}
                if(state==AirState.Unresolved){exit=true;break;}
            }
            if(exit){Seed(i);continue;}
            trails[i,tick]=tracers[i]=next;
        }
        if(move) readTime=Clock.GetElapsedTime(t).TotalMicroseconds;
        for(int i=0;i<tracers.Length;i++)
        {
            var p=Project(tracers[i]);
            if(smoke)
            {
                for(int j=0;j<16;j+=2)
                {
                    float radius=.28f+j*.028f;
                    cloud.Puff(Project(trails[i,(tick+16-j)%16]),camera.Basis.X*radius,camera.Basis.Y*radius,.42f-.021f*j);
                }
            }
            else { batch.Line(Project(trails[i,(tick+1)%16]),p,Ink);batch.Dot(p,.11f,Ink); }
        }
        int stride=Math.Max(1,B.Width/16);
        for(int x=0;x<B.Width;x+=stride) for(int z=0;z<B.Length;z+=Math.Max(1,B.Length/20))
        {
            int y=slice<0?B.Height/2:slice;
            var v=B.Local(current.Sample(B.World(new(B.X+x+.5f,B.Y+y+.5f,B.Inlet+z+.5f))).Velocity);
            if(v==default) continue;
            V a=new(z+.5f,y+.5f,x+.5f);
            batch.Arrow(a,a+new V(v.Z,v.Y,v.X)*.19f,Gold);
        }
        if(authority) InfluenceMarks(batch);
        if(!authority || overlay==0) foreach(var p in errors) batch.Dot(p,.32f,Coral);
        mist.Visible=smoke;
        if(smoke) cloud.Upload(mist,true);
        batch.Upload(particles);
        QueueRedraw();
    }

    void Choose(int m)
    {
        candidate=m;
        weather=new(m);
        current=default;
        changes=builds=hits=0;queryCount=samples=0;
    }
    bool WeatherClick(Vector2 pos)
    {
        if(SliderArea.HasPoint(pos))
        {
            weatherKind=0;
            SetSpeed(Mathf.Clamp(Mathf.Round((pos.X-1069)*400/318)/10,0,40));
            if(paused) AdvanceWeather(false);
            QueueRedraw();return true;
        }
        if(Toggle(12).HasPoint(pos)){SwitchAuthority(!authority);return true;}
        if(Toggle(13).HasPoint(pos)){if(authority) SwitchAuthority(false);mode=0;return false;}
        if(view.HasPoint(pos)) return false;
        for(int i=0;i<20;i++) if(Button(i).HasPoint(pos))
        {
            if(authority && i<5) Preset(i);
            else if(i<5){Choose(i);BindWeather();}
            else if(i<10){weatherKind=i-5;weatherTick=0;}
            else if(i<14){pairFixture=false;fixture=new[]{4,0,2,5}[i-10];axis=0;edited=false;Build();}
            else if(i==19 && authority) SwitchAuthority(true);
            else if(i==19){Choose(4);speed=5;weatherKind=weatherTick=0;compare=smoke=false;smooth=true;Click(19);}
            else Click(i switch{14=>10,15=>17,16=>16,17=>18,18=>9,_=>19});
            if(paused) AdvanceWeather(false);
            QueueRedraw();return true;
        }
        for(int i=0;i<12;i++) if(Toggle(i).HasPoint(pos))
        {
            switch(i)
            {
                case 0:smooth=!smooth;break;
                case 1:smoke=!smoke;break;
                case 2:compare=!compare;BindWeather();break;
                case 3:mode=mode==2?0:2;DrawScene();break;
                case 4:Click(15);break;
                case 5 when authority: overlay=(overlay+1)%Overlays.Length;compare=true;BindWeather();break;
                case 5:ResetTracers();break;
                case 11 when authority:
                    pairFixture=true;fixture=0;edited=false;mode=2;compare=true;weatherKind=0;speed=5e-10f;Build();break;
                case 10 when authority && pairFixture:
                    weatherKind=0;SetSpeed(MathF.BitIncrement(5e-10f));break;
                default:weatherKind=0;SetSpeed(new[]{0,.25f,1,5,10,20}[i-6]);break;
            }
            if(paused) AdvanceWeather(false);
            QueueRedraw();return true;
        }
        return true;
    }
    void WeatherShot()
    {
        compare=shot>=4;
        Choose(shot<5?shot:4);
        fixture=shot switch{9=>5,10=>2,6=>0,_=>4};
        edited=shot==7;
        axis=shot==8?3:0;
        speed=shot==6?0:shot==8?.25f:5;
        weatherKind=shot==5?2:0;
        smoke=shot==10;
        mode=shot==4?0:2;
        Build();
        if(edited){edited=false;Build();}
    }
    void DrawWeather()
    {
        void Text(float x,float y,string text,int size,Color c)=>DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Left,-1,size,c);
        void Tab(Rect2 r,string label,bool active=false)
        {
            DrawRect(r,active?Mint:Slate);
            Text(r.Position.X+9,r.Position.Y+23,label,15,active?Bg:Ink);
        }
        string dir=B.Axis switch{1=>"+X",-1=>"−X",3=>"+Z",_=>"−Z"};
        Text(26,41,"Normalized wind",29,Ink);
        Text(342,39,authority?"G1A    /    RECOVERY":"G1    /    GLOBAL STRENGTH",16,Mint);
        Text(740,39,$"{(pairFixture?"Pair":Names[fixture])}    /    {dir}    /    E{d}    /    {(authority?Policies[Policy]:ReaderNames[candidate])}",17,Soft);
        Text(1260,39,paused?"PAUSED":"30 Hz tracers",16,Gold);
        for(int i=0;i<5;i++){Tab(Button(i),authority?Policies[i]:ReaderNames[i],(authority?Policy:candidate)==i);Tab(Button(i+5),WeatherNames[i],weatherKind==i);}
        string[] tabs=["Workshop","Wall","Posts","Sparse forest",$"Recovery  {d} m",fixture==4?"Inlet   "+dir:dir+"   fixed",
            fixture==5?"Fixed scene":fixture==2?"Toggle post":"Toggle door",paused?"Resume":"Pause","Home","Reset"];
        if(pairFixture) tabs[6]="Mirror";
        for(int i=0;i<tabs.Length;i++) Tab(Button(i+10),tabs[i],i<4 && fixture==new[]{4,0,2,5}[i]);
        DrawTextureRect(viewport.GetTexture(),view,false);
        DrawRect(view,Slate,false,1);
        if(authority){Inspector();Text(28,776,$"Click slice y = {B.Y+Level} to inspect      /      Shift + scroll   height      /      Gold   velocity      /      {Overlays[overlay]} overlay",16,Soft);}
        else Text(28,776,"Gold   velocity slice        White   passive tracers        Coral   error > 1% of inlet        Shift + scroll   height",16,Soft);
        string[] options=[smooth?"Interpolated":"Raw cells",smoke?"Smoke on":"Smoke off","Compare","Wireframe","Slice","Reseed","Calm","0.25 m/s","1 m/s","5 m/s","10 m/s","20 m/s"];
        if(authority){options[5]=Overlays[overlay];options[11]="Cutoff pair";if(pairFixture) options[10]="Above cutoff";}
        Tab(Toggle(12),authority?"G1 weather":"G1A eligibility",true);
        for(int i=0;i<options.Length;i++) Tab(Toggle(i),options[i],i==0&&smooth || i==1&&smoke || i==2&&compare || i==3&&mode!=2);
        Tab(Toggle(13),"G0 inspector");
        DrawRect(new(1044,152,370,624),Panel);
        Text(1064,187,"Prevailing speed",19,Ink);Text(1064,233,pairFixture?$"{speed:G8} m/s":$"{speed:0.00} m/s",31,Mint);
        DrawLine(new(1069,267),new(1387,267),Slate,6);
        DrawCircle(new(1069+318*speed/40,267),8,Mint);
        void Row(int index,string label,string value,Color? c=null)
        {
            Text(1065,312+index*29,label,15,Soft);Text(1235,312+index*29,value,15,c??Ink);
        }
        Row(0,"Last update",lastUpdate,Gold);
        Row(1,"Response ID",authority?$"A{Policy}  /  #{builds}":$"N{candidate}  /  #{builds}");
        Row(2,"Geometry revision",$"{source.Scene.Geometry.Revision} {(edited?"edited":"seed")}");
        Row(3,"Solves / changes",$"{builds} / {changes}");
        Row(4,"Reuse hits",hits.ToString());
        Row(5,"Geometry queries",$"{queryCount:N0}");
        Row(6,"Tracer samples",$"{samples:N0}");
        Row(7,"Last build",$"{solveTime:F2} ms");
        Row(8,"Particle step",$"{readTime:F1} µs");
        Row(9,"Reader arrays",$"{current.Response.Payload/1024d:F1} KiB");
        Row(10,"Overlay build",$"{buildMs:F2} ms");
        Row(12,"Reference check",compare?$"{checkTime:F2} ms":"Off",Gold);
        Row(13,"Peak error",compare?$"{error:G4} m/s":"—");
        Row(14,"Different cells",compare?$"{differences:N0}":"—");
    }
}
