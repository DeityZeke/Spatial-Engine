using SpatialLab.Smoke;
using static SpatialLab.Draft.Atmosphere;

internal static partial class Program
{
    sealed class Jet(object support,int top,double speed):SmokeDrift(support,Math.Abs(speed))
    {
        public override double Normal(Site p,int axis,int w,int h)=>axis!=0?0:
            speed*Math.Max(0,Math.Min(p.Y+h,top)-Math.Max(p.Y,top-4))/h*
            Math.Max(0,Math.Min(p.Z+w,4)-Math.Max(p.Z,-4))/w;
    }
    static void SetSource(SmokeField f,string pos,bool on)
    {
        if(!on){Off(f);return;}
        int x=pos=="inlet"?-12:pos=="outlet"?12:0;
        for(int i=0;i<4;i++)f.Set(i,new(x-1+i%2,pos=="base"?1:5,(pos=="side"?8:0)-1+i/2),.5);
    }
    static readonly List<object> observations=[];
    static readonly Dictionary<int,(Result R,double[] Cells,double Q)> control=[];
    static void Observe(SmokeField f,string id,int lane,double speed,int top,int sec,double volume,double intended,
        double ms,bool save,bool compare,object? heat=null)
    {
        var v=f.Publish();var cells=Expand(v);var r=Read(v,cells,top);
        double stream=0,above=0,ceiling=0;
        for(int i=0;i<cells.Length;i++)
        {
            int y=i/32%32;
            if(y>=28)ceiling+=cells[i]/64;
            if(y>=top)above+=cells[i]/64;
            else if(y>=top-4&&i/1024 is >=12 and <20)stream+=cells[i]/64;
        }
        double q=v.Ledger.Escaped;
        if(save)control[sec]=(r,cells,q);
        object? error=null;
        if(compare)
        {
            var c=control[sec];
            error=Error(r,cells,c.R,c.Cells,q,c.Q);
        }
        observations.Add(new{id,lane,speed,top,sec,volume,intended,other=q-intended,stream,mean=stream/16,
            above,ceiling,r,v.Ledger,f.UpAtLayer,f.DownLayer,f.UpAtStream,f.DownStream,f.Feed,f.Lift,f.Across,f.BackAcross,
            f.EastExport,f.WestExport,f.Steps,f.Records,f.Splits,f.Merges,f.CurrentRate,ms,error,heat,
            ports=v.Ventilation?.Outlets.ToArray()});
        Guard();
    }
    static void Trial(string id,int lane,double speed,int top,int end,string pos="",string life="off",
        bool pair=false,double dt=.025,bool save=false,bool compare=false,Action<SmokeField>? configure=null)
    {
        bool loaded=pos=="",arch=id.Contains("arch");
        var f=loaded?Start(lane):Empty(lane);
        Off(f);f.ProbeY=top;
        Aperture[] ports=top==8?Ports("low"):[new(0,Surface.West,top-8,-4,8),new(1,Surface.East,top-8,-4,8)];
        f.Bind(Discharge.Passive,ports);
        void Bind(double u)
        {
            SmokeDrift d=top==8?new Local(f.Support,arch?"arch":"low",u):new Jet(f.Support,top,u);
            foreach(int x in new[]{-16,0,16})
            {
                double carrier=0;
                for(int y=0;y<32;y++)for(int z=-16;z<16;z++)carrier+=d.Normal(new(x,y,z),0,1,1)/16;
                Expect(Math.Abs(carrier-2*u)<1e-8,"cut");
            }
            Expect(f.Acquire(d),"drift");
        }
        Bind(speed);configure?.Invoke(f);
        if(!loaded){f.Advance(.25);Expect(f.Publish().Ledger.Current==0,"clean");}
        double volume=0,intended=0,u=speed,ms=0,emission=0;
        for(int s=0;s<end;s++)
        {
            if(s==6&&life is "reverse" or "stopWind"){u=life=="reverse"?-speed:0;Bind(u);}
            bool emit=life switch{"off"=>false,"pulse"=>s==0,"alternate"=>s<12&&s%2==0,"remove"=>s<12,_=>true};
            SetSource(f,pos,emit);
            emission+=emit?(life=="pulse"?1:2):0;
            double before=u<0?f.WestExport:f.EastExport;
            long t=Stamp();
            int ticks=(int)Math.Round(1/dt);
            if(emit&&life=="pulse"){Advance(f,ticks/2,dt);Off(f);Advance(f,ticks/2,dt);}
            else Advance(f,ticks,dt);
            ms+=Ms(t);
            intended+=(u<0?f.WestExport:f.EastExport)-before;volume+=2*Math.Abs(u);
            int sec=s+1;
            if(sec is 1 or 3 or 6 or 12 or 20 or 30 or 60 or 120 ||sec==end)
                Observe(f,id,lane,speed,top,sec,volume,intended,ms,save||pair&&lane==0,compare||pair&&lane==3);
        }
        if(!loaded)Expect(Math.Abs(f.Publish().Ledger.Emitted-emission)<1e-8,"source lifetime");
        Console.WriteLine($"{id} C{lane} {speed} {end}s {ms:F0} ms");
    }
    static object Sensitivity()
    {
        foreach(int top in new[]{8,21,28})foreach(int lane in new[]{0,3})
            Trial("top"+top,lane,2,top,12,pair:true);
        foreach(double u in new[]{0,.25,.5,1,4,6,8,12,16})
            Trial("top8",3,u,8,u is 0 or 8?120:12);
        Trial("long",3,2,8,60);
        foreach(int top in new[]{18,21,22,28})foreach(int u in new[]{0,2,6})
            if(u!=2||top is 18 or 22)Trial("top"+top,3,u,top,12);
        foreach(int u in new[]{2,6})Trial("arch",3,u,8,12);
        return observations;
    }
    static object Capture()
    {
        List<object> points=[];
        foreach(int u in new[]{0,1,2,4,6,8,12})
        {
            double x=0,y=0;
            while(y<1){x+=.001*u;y+=.0015;}
            Expect(Math.Abs(x-u/1.5)<.02,"trajectory");
            points.Add(new{u,x,ideal=u/1.5});
            foreach(string pos in new[]{"base","inside","inlet","outlet","side"})
            {
                if(pos is not ("base" or "inside")&&u is not (2 or 8 or 12))continue;
                bool pair=pos=="inside"&&u is 2 or 8;
                if(pair)Trial(pos,0,u,8,20,pos,"remove",true);
                Trial(pos,3,u,8,20,pos,"remove",pair);
            }
        }
        foreach(string life in new[]{"pulse","alternate","continue","reverse","stopWind"})
            Trial(life,3,6,8,20,"inside",life);
        foreach(int u in new[]{1,12})
        {
            Trial("half",3,u,8,6,"inside","continue",dt:.0125,save:true);
            Trial("step",3,u,8,6,"inside","continue",compare:true);
        }
        return new{points,observations};
    }
}
