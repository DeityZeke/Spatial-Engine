using System.Diagnostics;

namespace Rooms;

readonly record struct Policy(string Name,int Every=0,int Steps=0,bool Fixed=false,bool Whole=false,bool Thin=false,double Tolerance=2e-8,int Cap=400,bool EditProbe=false)
{
    public static readonly Policy[] Trials=[
        new("P1"),new("Thin",Thin:true),new("F1",1,Fixed:true),new("P2",2,Fixed:true),
        new("P4",4,Fixed:true),new("P8",8,Fixed:true),new("P16",16,Fixed:true),
        new("Q2",2),new("Q8",8),
        new("S1",Steps:1,Fixed:true),new("S2",Steps:2,Fixed:true),
        new("S4",Steps:4,Fixed:true),new("S8",Steps:8,Fixed:true)];
}

readonly record struct Input(int Width,int Source,double Power,double Smoke);

sealed class Network
{
    public readonly Zone[] Zones;
    public readonly Door[] Doors;
    public readonly Policy Policy;
    public readonly long[] Ticks=new long[9];
    public readonly int Rooms;
    public readonly bool Trace;
    readonly int[] west,east;
    readonly double[] offsets;
    int width=-1,last=-1,age;
    public int Sweeps,Events,Elements,Copied,Changes,PeakAge,StepAge,Shifts;
    public double Div,Correction;
    public long Payload=>Zones.Sum(z=>z.Payload)+Rooms*16L+Doors.Length*32L*16;

    public Network(int rooms,Policy policy,bool fork=false,bool reverse=false,bool trace=false,int extent=1)
    {
        Policy=policy; Rooms=rooms; Trace=trace;
        if(fork && (rooms!=4||policy.Whole)) throw new ArgumentException();
        west=new int[rooms]; east=new int[rooms]; offsets=new double[rooms];
        Zones=new Zone[policy.Whole?1:rooms];
        for(int r=0;r<Zones.Length;r++)
        {
            if((r+1)*3>1024*extent || 2.5>256*extent) throw new ArgumentException("outside domain");
            Zones[r]=new(policy.Whole?12*rooms:12,10,8,.25,.1);
        }
        Doors=new Door[rooms-1];
        for(int r=1;r<rooms;r++)
        {
            int l=fork&&r==3?1:r-1;
            bool branch=fork && r>=2;
            Doors[r-1]=new(l,r,Grid(l),Grid(r),Start(l),Start(r),branch?(r==2?1:5):2,branch?2:4);
        }
        if(reverse) Array.Reverse(Zones); // room addressing remains via original edge references
        Reversed=reverse;
    }

    readonly bool Reversed;
    public Zone Grid(int room)=>Zones[Policy.Whole?0:Reversed?Rooms-1-room:room];
    public int Start(int room)=>Policy.Whole?room*12:0;
    long stamp;
    void Mark(int part)
    {
        if(!Trace)return;
        long now=Stopwatch.GetTimestamp();
        Ticks[part]+=now-stamp;
        stamp=now;
    }

    void Geometry(int next)
    {
        width=next;
        Array.Clear(west); Array.Clear(east);
        foreach(var door in Doors)
        {
            door.Change(width);
            west[door.R]|=door.Mask(width);
            east[door.L]|=door.Mask(width);
        }
        if(Policy.Whole) Zones[0].Configure(west,east,0);
        else for(int r=0;r<Rooms;r++) Grid(r).Configure(west,east,r);
    }

    void Refresh(int color)
    {
        if(Policy.Whole || width==0) return;
        foreach(var d in Doors)
        {
            d.Copy(color);
            Events++;
            Elements+=d.Count;
            Copied+=d.Count*(color<0?16:8);
        }
        age=0;
    }

    double Shift()
    {
        double max=0;
        foreach(var d in Doors)
        {
            double delta=d.Mean(false);
            max=Math.Max(max,Math.Abs(delta));
            offsets[d.R]=offsets[d.L]+delta;
        }
        foreach(var d in Doors)
        {
            Grid(d.R).Shift(Start(d.R),offsets[d.R]);
            if(!Policy.Whole)
            {
                d.Shift(offsets[d.L],offsets[d.R]);
                Shifts++;
            }
        }
        return max;
    }

    void Project(int budget,bool edit)
    {
        bool step=Policy.Steps>0, grouped=Policy.Every>0 && !(edit&&Policy.EditProbe);
        double recent=0;
        for(Sweeps=1;Sweeps<=Policy.Cap;Sweeps++)
        {
            double err=0;
            for(int color=0;color<2;color++)
            {
                foreach(var z in Zones) err=Math.Max(err,z.Relax(color));
                if(width>0) PeakAge=Math.Max(PeakAge,++age);
                if(Trace) Mark(3);
                if(!step&&!grouped) Refresh(Policy.Thin?color:-1);
                if(Trace) Mark(4);
            }
            bool end=Policy.Fixed&&Sweeps==budget;
            bool refresh=!step && (!grouped || Sweeps%Policy.Every==0 || end || width==0);
            if(refresh && width!=0)
            {
                if(grouped) Refresh(-1);
                if(Trace) Mark(4);
                err=Math.Max(err,Shift());
            }
            recent=Math.Max(recent,err);
            Correction=recent;
            if(Trace) Mark(5);
            if(end || (!Policy.Fixed && refresh && recent<Policy.Tolerance)) break;
            if(refresh) recent=0;
        }
        if(Sweeps>Policy.Cap) throw new InvalidDataException("cap");
        foreach(var z in Zones) z.Correct();
        if(width!=0 && !Policy.Whole)
            foreach(var d in Doors)
            {
                if(step) d.BalanceNormal();
                d.Normal(false);
            }
    }

    public void Step(int i,Input input,int budget=0)
    {
        if(Trace) stamp=Stopwatch.GetTimestamp();
        Events=Elements=Copied=Changes=PeakAge=StepAge=Shifts=0;
        bool edit=width!=input.Width;
        if(edit) { Geometry(input.Width); age=0; last=-1; }
        Mark(0);
        if(width>0&&!Policy.Whole) foreach(var d in Doors) d.PredictHalo();
        foreach(var z in Zones) z.Predict();
        Mark(1);
        if(width>0&&!Policy.Whole) foreach(var d in Doors) d.Normal(true);
        foreach(var z in Zones) z.BeginPressure();
        Mark(2);
        if(width>0 && !Policy.Whole)
        {
            if(edit || (!Policy.Thin && i-last>=Policy.Steps))
            {
                Refresh(-1);
                last=i;
                if(edit) Changes=Doors.Length;
            }
            StepAge=i-last;
        }
        Mark(4);
        Project(budget,edit);
        Mark(6);
        Div=0;
        foreach(var z in Zones) Div=Math.Max(Div,z.TransferInterior());
        if(!(Div<=1)) throw new InvalidDataException("divergence");
        Mark(7);
        foreach(var d in Doors) d.Transfer();
        int src=input.Source;
        Zone owner=Grid(src);
        for(int z=2;z<6;z++)
        for(int x=2;x<6;x++)
        {
            int j=owner.At(Start(src)+(src==0?x:11-x),0,z);
            owner.Heat[j]+=input.Power*.1/(16*(1206*.25*.25*.25));
            owner.Mass[j]+=input.Smoke*.1/16;
        }
        foreach(var zone in Zones) zone.Apply();
        Mark(8);
    }
}
