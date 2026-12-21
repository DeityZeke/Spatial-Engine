using Godot;
using Spatial.Observations;
using static Windward.SurveyMap;
namespace Windward;

internal sealed partial class Survey
{
    internal bool Thermal,AirPins;
    internal int Plane,AirLayer,Altitude=1200,Section=-11000,HeatMin=5,HeatMax=30,Alpha=42;
    internal ThermalSurface heatMesh=null!;
    internal Observation<double>? heldAir;
    readonly Label ribbon=new(),legend=new();
    readonly Control plot=new(){CustomMinimumSize=new(330,185)};
    readonly Color[] series=[new("75e0fc"),new("ffcc78"),new("ff8c94"),new("c3f287")];
    RoomChannel Heat=>bench.Heat!;
    EnvironmentRun Run=>bench.Run!;
    RunState Clock=>Run.State;
    internal int SectionMm=>Plane==1?Altitude:Section;
    internal void ShowHeat(bool on)
    {
        Thermal=on;
        if(on)AirPins=true;else heatMesh.Hide();
        nextSample=0;
    }
    void SetupHeat()
    {
        heatMesh=new(root);
        var tools=Row(rail);
        ButtonIn(tools,"thermal","Temperature","Workshop air · two layers",()=>{
            ShowHeat(!Thermal);Open(Thermal?11:-1);
        },()=>Thermal);
        ButtonIn(tools,"heatPage","›","Air controls",()=>Open(Drawer==11?-1:11),()=>Drawer is 11 or 12)
            .SizeFlagsHorizontal=Control.SizeFlags.ShrinkEnd;
        tools.Visible=bench.Heat!=null;
        foreach(var field in new[]{ribbon,legend})
        {
            hud.AddChild(field);field.MouseFilter=Control.MouseFilterEnum.Ignore;
            field.AddThemeFontSizeOverride("font_size",18);
            field.AddThemeStyleboxOverride("normal",Backdrop(12));
        }
        legend.Draw+=()=>{
            for(int i=0;i<150;i++)legend.DrawRect(new(12+i,2,1,6),ThermalSurface.Ramp(i,0,149));
        };
        var page=pages[11];
        var r=Row(page);
        ButtonIn(r,"vision","Overlay","Actual two-layer state",()=>ShowHeat(!Thermal),()=>Thermal);
        ButtonIn(r,"xrayHeat","Through walls","Shared X-ray switch",()=>Hot(Key.Key0),()=>Through);
        r=Row(page);
        void Mode(int id,string label)=>ButtonIn(r,"heat"+id,label,"Air coverage at patch centres",
            ()=>{ShowHeat(true);Plane=id;},()=>Plane==id);
        Mode(0,"Volume");Mode(1,"Height");Mode(2,"Vertical");
        r=Row(page);
        for(int i=0;i<3;i++)
        {
            int n=i;
            ButtonIn(r,"band"+n,new[]{"Both","Lower","Upper"}[n],"Layer visibility",
                ()=>AirLayer=n,()=>AirLayer==n);
        }
        var pos=new VBoxContainer();page.AddChild(pos);
        Slide(pos,"airY","Height   m",.2,4.05,.05,()=>Altitude*.001,v=>Altitude=(int)Math.Round(v*1000));
        r=Row(pos);
        foreach(int mm in new[]{250,1250,3950})
            ButtonIn(r,"height"+mm,mm switch{250=>"Floor",1250=>"Torso",_=>"Ceiling"},"World Y",()=>Altitude=mm);
        var section=new VBoxContainer();page.AddChild(section);
        Slide(section,"airZ","Section Z   m",-15.95,-4.05,.05,()=>Section*.001,v=>Section=(int)Math.Round(v*1000));
        sync.Add(()=>{pos.Visible=Plane==1;section.Visible=Plane==2;});
        Slide(page,"airAlpha","Opacity   %",5,90,1,()=>Alpha,v=>Alpha=(int)v);
        Slide(page,"airMin","Cold end   °C",-20,40,1,()=>HeatMin,v=>HeatMin=Math.Min(HeatMax-1,(int)v));
        Slide(page,"airMax","Hot end   °C",0,80,1,()=>HeatMax,v=>HeatMax=Math.Max(HeatMin+1,(int)v));
        ButtonIn(page,"airDefault","Reset display","5 to 30 °C",()=>{HeatMin=5;HeatMax=30;Alpha=42;AirLayer=Plane=0;});
        LabelIn(page,"FOUNDRY 01    /    Power  kW",16,Dawn);
        r=Row(page);
        foreach(int kw in new[]{0,1,3,5,8,10})
            ButtonIn(r,"kw"+kw,kw==0?"Off":kw.ToString(),"Set power · light with E",()=>Run.SetPower(kw*1000),
                ()=>bench.Heat!=null&&(kw==0?!Clock.Lit:Clock.Power==kw*1000));
        LabelIn(page,"ENVIRONMENT    /    multiplier",16,Sea);
        r=Row(page);
        foreach(int x in new[]{1,5,10,30,60})
            ButtonIn(r,"speed"+x,x+"×","Advance heat and wind together",()=>Run.Accelerate(x),()=>bench.Run?.State.Speed==x);
        r=Row(page);
        ButtonIn(r,"airPause","Pause","Pause heat and wind",()=>Run.Pause(!Clock.Paused),()=>bench.Run?.State.Paused==true);
        ButtonIn(r,"airRate","Step","Simulation interval",()=>Run.Rates(Clock.StepMs==100?200:100,Clock.PublishMs));
        ButtonIn(r,"airPub","Publish","Observation interval",()=>Run.Rates(Clock.StepMs,Clock.PublishMs switch{200=>500,500=>1000,_=>200}));
        sync.Add(()=>{
            if(bench.Heat==null)return;
            Buttons["airRate"].Text=$"Step {1000/Clock.StepMs} Hz";
            Buttons["airPub"].Text=$"Out {1000/Clock.PublishMs} Hz";
        });
        LabelIn(page,"FREE STREAM    /    Outside °C",16,Sea);
        r=Row(page);
        foreach(int temp in new[]{-5,10,30})
            ButtonIn(r,"out"+temp,temp+"°","Set exterior reservoir",()=>
                Run.Prescribe(Clock.Weather with{ExteriorK=temp+273.15}),()=>bench.Run?.State.Weather.ExteriorK==temp+273.15);
        if(bench.Vane!=null)ButtonIn(r,"wind","Wind","Variable or steady westward",()=>
            Run.Prescribe(Clock.Weather with{Variable=!Clock.Weather.Variable}),()=>Clock.Weather.Variable);
        ButtonIn(page,"history","History & measurements","Compare pinned temperatures",()=>Open(12));
        ButtonIn(page,"resetAir","Reset environment","Cold start · reset environment and clear thermal history",()=>{
            Run.Reset();heldAir=null;foreach(var v in map.Readings.Values)v.AirCount=v.AirNext=0;
        });
        var history=pages[12];
        ButtonIn(history,"backAir","‹  Temperature","Back to settings",()=>Open(11));
        ButtonIn(history,"retain","Hold / release air","Compare same world position",()=>{
            heldAir=heldAir==null?Heat.Acquire(out _):null;
        },()=>heldAir!=null);
        LabelIn(history,"PINNED    /    °C over Survey seconds",16,Sea);
        history.AddChild(plot);plot.Draw+=Graph;
        LabelIn(history,"Gaps indicate missed or unavailable data",15);
        ButtonIn(history,"choose","Manage probes","Select and pin up to four",()=>Open(8));
        var row=Row(pages[8]);
        ButtonIn(row,"airPins","Air °C","Show air in the pinned strip",()=>{AirPins=!AirPins;Markers=true;},()=>AirPins);
        ButtonIn(row,"plot","Air history","Pinned series",()=>Open(12));
    }

    void Graph()
    {
        var font=ThemeDB.FallbackFont;
        void Text(float x,float y,string str,Color color)=>plot.DrawString(font,new(x,y),str,HorizontalAlignment.Left,-1,15,color);
        double start=time,min=double.MaxValue,max=double.MinValue;
        foreach(int id in comparison)
        {
            var v=map.Readings[id];
            if(v.AirCount>0)start=Math.Min(start,v.At(0).At);
            for(int i=0;i<v.AirCount;i++)
                if(v.At(i) is {Status:Status.Available} a){min=Math.Min(min,a.Celsius);max=Math.Max(max,a.Celsius);}
        }
        if(min>max){Text(6,50,"Pin an enabled probe in workshop air",Colors.White);return;}
        float width=plot.Size.X-53;
        plot.DrawRect(new(48,8,width,92),new Color("142e40"));
        Text(0,20,$"{max:0.0}",Colors.White);Text(0,100,$"{min:0.0}",Colors.White);
        Text(48,117,$"{start:0.0}s",Colors.White);Text(width-12,117,$"{time:0.0}s",Colors.White);
        for(int n=0;n<comparison.Count;n++)
        {
            int id=comparison[n];var v=map.Readings[id];var color=series[n];
            var p=map.Probes.First(p=>p.Id==id);
            Text(n%2*167,143+n/2*24,$"#{id} {p.Name[..Math.Min(9,p.Name.Length)]}  "+
                (v.AirCount>0&&v.Latest.Status==Status.Available&&v.Latest.Geometry==Heat.Geometry&&v.Latest.Lifetime==Heat.Lifetime&&p.Enabled&&Markers?$"{v.Latest.Celsius:0.0}°":"—"),color);
            Vector2? prev=null;
            for(int i=0;i<v.AirCount;i++)
            {
                var a=v.At(i);
                if(a.Status!=Status.Available){prev=null;continue;}
                var pos=new Vector2(48+(float)((a.At-start)/Math.Max(.1,time-start))*width,
                    98-88*(float)((a.Celsius-min)/Math.Max(.001,max-min)));
                if(prev is {} last&&a.At-v.At(i-1).At<=p.Interval*.0015+.06)plot.DrawLine(last,pos,color,2,true);
                else plot.DrawCircle(pos,2,color);
                prev=pos;
            }
        }
    }

    string BodyHeat()
    {
        string text=Title("PLAYER    /    AIR");
        foreach(var (name,y) in new[]{("Feet",.04f),("Knees",.48f),("Torso",player.Low?.76f:1.03f),("Eyes",player.Low?1.29f:1.64f)})
            text+=$"\n{name}   {Heat.Read(player.Position+Vector3.Up*y,time).Label}";
        return text;
    }

    string ThermalInfo()
    {
        var h=Heat;var a=h.Published.Energy!.Value;
        string txt=Title("WORKSHOP    /    AIR  #"+h.Room.Value)+
            $"\nTwo layers   ·   split at {h.Split*.001:0.00} m"+
            $"\nOutside {Clock.Weather.ExteriorK-273.15:0} °C   ·   {a.ReservoirJ/1e6:+0.00;-0.00;0} MJ\n{Clock.Speed}×   ·   {h.Now*.001:0.0} s   {(Clock.Paused?"PAUSED":"")}";
        if(h.Current is {} o)txt+=$"\nSource {o.Resource}   r{o.Revision}   ·   {h.Now-o.SourceMs} ms old"+
            $"\nUpper   {a.B-273.15:0.00} °C     Lower   {a.A-273.15:0.00} °C";
        if(bench.Vane!=null)txt+="\n"+Ink(Sea,"Courtyard · free stream  "+(Clock.Weather.Variable?"variable":"steady"))+
            "\n"+Run.SampleStation().Label;
        if(h.Issue!="")txt+="\n"+Ink(Dawn,h.Issue);
        txt+="\n\n"+Ink(Dawn,"[b]FOUNDRY 01[/b]   ·   "+(h.Installed?Clock.Lit?"Burning":"Off":"Unavailable"))+
            $"\n{Run.Delivered*.001:0.#} kW now   ·   {Clock.Power*.001:0.#} kW set   ·   {a.SuppliedJ/1e6:0.00} MJ"+
            "\nAim near stove   ·   E to toggle\n\n"+BodyHeat();
        var point=Locked?Point:HitId==0?Aim:Face+Normal*.1f;
        txt+="\n\n"+Title(Locked?"LOCKED POINT":"AIM   /   "+(HitId==0?"FREE":"100 mm OUT"))+
            $"\n{PositionText(point)}\nNow    {h.Read(point,time).Label}";
        if(!Locked&&HitId!=0)txt+="\nSurface    "+h.Read(Aim,time).Label;
        if(heldAir is {} prior)
            txt+=$"\nHeld r{prior.Revision} at {prior.SourceMs*.001:0.0} s\n{h.Sample(prior,point,time).Label}";
        return txt;
    }

    void ThermalHud(Vector2 size,bool build)
    {
        ribbon.Visible=Thermal||Drawer is 11 or 12||Clock.Speed!=1||Clock.Paused;
        legend.Visible=Thermal&&!Minimal&&!build;
        var h=Heat;var a=h.Published.Energy!.Value;
        ribbon.Text=$"AIR    {(Clock.Paused?"PAUSED":Clock.Speed+"×")}   ·   "+(h.Current==null?"Unavailable":
            $"Low {a.A-273.15:0.0}°   High {a.B-273.15:0.0}°   ·   {Run.Delivered*.001:0.#} kW");
        ribbon.ResetSize();ribbon.Position=new((size.X-ribbon.Size.X)/2,build?103:26);
        if(legend.Visible)
        {
            legend.Text=$"{HeatMin}°       {(.5*(HeatMin+HeatMax)):0.#}°        {HeatMax}°C    ·    {(a.A-273.15<HeatMin||a.B-273.15<HeatMin||a.A-273.15>HeatMax||a.B-273.15>HeatMax?"SATURATED":"Gaps excluded")}";
            legend.ResetSize();legend.Position=new((size.X-legend.Size.X)/2,size.Y-65);
            legend.QueueRedraw();
        }
        if(Drawer==12)plot.QueueRedraw();
    }
}
