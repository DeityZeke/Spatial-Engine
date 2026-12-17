using SpatialLab;
using SpatialLab.Smoke;
using SpatialLab.Draft;
using static SpatialLab.Draft.Atmosphere;

internal static partial class Program
{
    static readonly DomainPoint flame=new(.125,.375,.125);
    static void Burn(string id,string profile,int pitch=-1,string kind="low",int lane=3,double dt=.025,
        bool save=false,bool compare=false,bool mixing=false)
    {
        bool sequence=kind=="sequence",loaded=kind=="loaded",open=kind is "shaft" or "constant" or "bands";
        var f=loaded?Start(lane):Empty(lane,open);
        Off(f);
        if(kind=="shaft")f.Replace(Obstacle("shaft"));
        f.ProbeY=kind=="high"?32:8;
        f.ShearMixing=mixing;
        var heat=pitch<0?null:new Fire(pitch,flame);
        double speed=sequence?0:loaded?8:open?1:4;
        int mask=sequence?0:3;
        int end=sequence?32:12;
        Grid? balanced=null;
        void Wind(bool edit)
        {
            string route=kind=="high"?"high":"low";
            if(edit&&!open)
            {
                var ports=Ports(route,mask);
                f.Bind(Discharge.Passive,ports);
                if(kind=="W2")balanced=new(ports,true);
            }
            if(kind=="W0")f.Acquire(null,false);
            else if(balanced!=null)f.Acquire(new Lift(f.Support,balanced,speed*.5));
            else f.Acquire(new Local(f.Support,open?kind=="shaft"?"bands":kind:route,speed,mask:mask,shelter:kind=="shaft"?20:0));
        }
        Wind(true);
        if(!sequence&&!loaded)f.Advance(.25);
        double ms=0,joules=0,volume=0,intended=0;
        HeatReading? held=null;
        double? old=null;
        SmokeView? frozen=null;SmokeCell[]? first=null;
        for(int s=0;s<end;s++)
        {
            if(sequence)
            {
                switch(s)
                {
                    case 13:speed=2;Wind(false);break;
                    case 14:mask=1;Wind(true);break;
                    case 15:case 26:mask=3;Wind(true);break;
                    case 18:speed=8;Wind(false);break;
                    case 24:mask=0;Wind(true);break;
                    case 28:speed=-8;Wind(false);break;
                }
            }
            bool on=!loaded&&(sequence?s is >=1 and <21:s<6);
            Fire.Emit(f,0,new(-1,1,-1),on?2:0);
            heat?.Control(flame,on?40000:0);
            joules+=heat?.Watts??0;
            double before=speed<0?f.WestExport:f.EastExport;
            long t=Stamp();
            for(int k=0;k<10;k++)
            {
                f.ObserveTemperature(profile=="off"?null:heat!=null?heat.Reading:new Climate(profile,s+.1*k));
                Advance(f,(int)Math.Round(.1/dt),dt);
                heat?.Advance();heat?.Publish();
            }
            ms+=Ms(t);
            intended+=(speed<0?f.WestExport:f.EastExport)-before;
            if(!open&&mask==3&&kind!="W0")volume+=Math.Abs(speed)*(kind=="high"?4:2);
            if(mask==0)Expect((speed<0?f.WestExport:f.EastExport)==before,"sealed");
            if(s==2)
            {
                held=heat?.Reading;old=held?.Sample(0,.375,0);
                frozen=f.Publish();first=frozen.Cells.ToArray();
            }
            var reading=heat?.Reading;
            if(reading!=null)
            {
                var b=reading.Balance;
                Expect(b.AbsoluteErrorJ<=1e-8*Math.Max(1,joules)&&Math.Abs(b.InjectedJ-joules)<1e-6,"energy");
            }
            Expect(f.MissingTemperatures==0,"uncovered");
            if(sequence||s+1 is 1 or 3 or 6 or 9 or 12)
                Observe(f,id,lane,speed,f.ProbeY.Value,s+1,volume,intended,ms,save,compare,new{
                    profile,pitch,kind,mask,dt,reading?.Balance,reading?.Count,source=reading?.Sample(0,.375,0),
                    adjacent=reading?.Sample(-.125,.375,-.125),thermalSteps=heat?.Steps,
                    f.TemperatureReads,f.MissingTemperatures,f.ShearReads,watts=heat?.Watts});
        }
        Expect(held?.Sample(0,.375,0)==old&&frozen!.Cells.SequenceEqual(first),"retained");
        Console.WriteLine($"{id} {ms:F1} ms");
    }
    static object Temperatures()
    {
        var a=Empty(3);var b=Empty(3);
        foreach(var f in new[]{a,b}){Emit(f);f.Bind(Discharge.Passive,Ports("low"));f.Acquire(new Local(f.Support,"low",4));}
        foreach(string test in new[]{"ambient","missing"})
        {
            b.ObserveTemperature(new Climate(test));Advance(a,40);Advance(b,40);
            Expect(a.Publish().Cells.SequenceEqual(b.Publish().Cells)&&a.WallExit==b.WallExit,"H0");
        }
        Expect(b.MissingTemperatures>0,"unavailable");
        var stale=b.Drift;b.Bind(Discharge.Sealed,[]);Expect(!b.Acquire(stale),"stale carrier");
        foreach(var p in new[]{"off","ambient","cold","hot","local","column","warm","cool","gradient","switch"})
            Burn(p,p);
        foreach(var p in new[]{"warm","cool","cold"})Burn("loaded-"+p,p,kind:"loaded");
        return observations;
    }
    static object Fireplace()
    {
        foreach(int pitch in new[]{4,1,0})Burn("heat"+pitch,"real",pitch);
        Burn("noEffect","off",0);
        foreach(string kind in new[]{"W0","W2","high","constant","bands","shaft","sequence"})Burn(kind,"real",0,kind);
        Burn("fineTime","real",0,dt:.0125,save:true);
        Burn("normalTime","real",0,compare:true);
        Burn("denseSmoke","real",0,lane:0,save:true);
        Burn("adaptiveSmoke","real",0,compare:true);
        return observations;
    }
    static object Shear()
    {
        foreach(int lane in new[]{0,3})
        {
            var f=Empty(lane);f.Seed(_=>1);f.Rise=f.Spread=0;f.ShearMixing=true;
            f.Bind(Discharge.Passive,Ports("low"));f.Acquire(new Local(f.Support,"low",8,inlet:1));
            Advance(f,40);
            Expect(Expand(f.Publish()).Max(c=>Math.Abs(c-1))<=1e-7,"uniform");
        }
        foreach(int speed in new[]{2,8})
        {
            foreach(int top in new[]{21,28,8})
            foreach(bool mix in new[]{false,true})
            {
                string id=$"edge{top}-{mix}";
                Trial(id,3,speed,top,top==8?20:12,top==8?"inside":"",top==8?"remove":"off",configure:f=>f.ShearMixing=mix);
            }
        }
        Burn("bands-base","off",kind:"bands");
        Burn("bands-shear","off",kind:"bands",mixing:true);
        return observations;
    }
}
