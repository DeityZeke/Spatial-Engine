using static System.Math;
namespace Rooms;

// Only the experiment needs to rebind a restart to its previous aperture.
sealed partial class Model
{
    internal int Door=>previous;
    internal void Bind(int width)=>Change(width);
}

static partial class Transit
{
    static Model Start(string fixture)
    {
        var m=new Model(Case.All[0],Method.Tuned);
        if(fixture=="Original")
        {
            for(int i=0;i<700;i++)m.Step(m.Run.Input(i));
            return m;
        }
        m.Bind(0);
        for(int y=0;y<10;y++)
        for(int z=0;z<8;z++)
        for(int x=0;x<12;x++)
        {
            bool layer=fixture=="Layer";
            if(layer?y<8:y is <5 or >7||z is <2 or >5||(fixture=="Near"?x<8:x>=4))continue;
            int i=m.a.At(x,y,z);
            m.a.T[i]=layer?1:4;
            m.a.M[i]=layer?1d/192:1d/48;
        }
        return m;
    }

    // Fixed original geometry. Within each room order x, z, then y so that
    // a bucket is precisely one horizontal layer. Pads and scratch are derived.
    sealed class RoomImage
    {
        readonly Image[] fields=new Image[12];
        readonly int door;
        public readonly int Tick;
        public int Payload=>fields.Sum(x=>x.Payload);
        public int Scalars=>fields.Take(4).Sum(x=>x.Payload);
        public string Layout=>string.Join("+",fields.Select(x=>x.Kind));
        static double[] Values(Block a,int j)=>j switch {0=>a.T,1=>a.M,2=>a.P,3=>a.U,4=>a.V,_=>a.W};
        static void Copy(Block a,int k,Span<double> flat,bool write)
        {
            var values=Values(a,k/2);
            for(int y=0;y<10;y++)
            for(int z=0;z<8;z++)
            {
                var row=values.AsSpan(a.At(12*(k%2),y,z),12);
                var target=flat.Slice(96*y+12*z,12);
                if(write)target.CopyTo(row);
                else row.CopyTo(target);
            }
        }
        public RoomImage(Model m,int tick,Form form)
        {
            Tick=tick;door=m.Door;
            Span<double> flat=stackalloc double[960];
            for(int k=0;k<12;k++)
            {
                Copy(m.a,k,flat,false);
                if(form==Form.Still&&k>=6)flat.Clear();
                var codec=(k>=4&&form is Form.Buckets or Form.Peaks or Form.Mean)||form==Form.Still?Form.Best:form;
                fields[k]=new(flat,codec,96);
            }
        }
        public Model Restore(int tick)
        {
            Require(tick==Tick,"wrong clock");
            var m=new Model(Case.All[0],Method.Tuned);
            m.Bind(door);
            Span<double> flat=stackalloc double[960];
            for(int k=0;k<12;k++)
            {
                fields[k].Restore(flat);
                Copy(m.a,k,flat,true);
            }
            return m;
        }
    }

    readonly record struct Reading(double HeatA,double HeatB,double MassA,double MassB,double Low,double Probe);
    static Reading Read(Block a)
    {
        double ha=0,hb=0,ma=0,mb=0,lo=0;
        for(int y=0;y<10;y++)
        for(int z=0;z<8;z++)
        for(int x=0;x<12;x++)
        {
            int i=a.At(x,y,z);
            ha+=a.T[i];hb+=a.T[i+12];
            ma+=a.M[i];mb+=a.M[i+12];
            if(y<5)lo+=a.M[i+12];
        }
        return new(ha*1206/64,hb*1206/64,ma,mb,lo,64*a.M[a.At(13,6,3)]);
    }

    sealed class Trial
    {
        readonly RoomImage initial;
        readonly ulong first;
        readonly Form form;
        readonly bool skip;
        readonly string key;
        public Model Current;
        double heatA,heatB,massA,massB,heatError,massError,div,netError,gross;
        double initialK,initialC,maxK,maxC,speedError,heatFluxError;
        int arrival=-1,low=-1,expected=-1,expectedLow=-1,wrong,checks=1,peak;
        bool exact=true;
        public Trial(Model source,int start,string fixture,string schedule,Form codec,bool sleep=false)
        {
            skip=sleep;form=codec;
            key=$"{fixture},{schedule},{(skip?"Skip3s":form)}";
            initial=new(source,start,codec);
            peak=initial.Payload;
            Current=initial.Restore(start);
            first=Current.Hash();
            var r=Read(source.a);
            heatA=r.HeatA;heatB=r.HeatB;massA=r.MassA;massB=r.MassB;
        }
        public void Restart(int tick)
        {
            var packet=new RoomImage(Current,tick,form);
            peak=Max(peak,packet.Payload);
            Current=packet.Restore(tick);
            checks++;
        }
        public void Advance(int tick,Forcing input)
        {
            if(skip&&tick<30)return; // Negative control, only on the unforced patch.
            Current.Step(input);
            var f=Current.Flux;
            if(input.Doors==0)Require(f.Equals(default(Exchange)),"closed exchange");
            heatA+=input.Heat*.1-f.Energy;heatB+=f.Energy;
            massA+=input.Smoke*.1-f.Mass;massB+=f.Mass;
            div=Max(div,Current.Divergence);
        }
        public void Compare(Model control,Reading reference,int tick,StreamWriter trace,bool before,bool repeat=false)
        {
            static bool Same(double x,double y)=>BitConverter.DoubleToInt64Bits(x)==BitConverter.DoubleToInt64Bits(y);
            var a=Current.a;
            var r=Read(a);
            heatError=Max(heatError,Max(Abs(r.HeatA-heatA),Abs(r.HeatB-heatB)));
            massError=Max(massError,Max(Abs(r.MassA-massA),Abs(r.MassB-massB)));
            Require(heatError<=1e-8*Max(1,heatA+heatB)&&massError<=1e-8*Max(1,massA+massB),"restart ledger");
            var b=control.a;
            foreach(int i in a.Cells)
            {
                if(exact)exact=Same(a.T[i],b.T[i])&&Same(a.M[i],b.M[i])&&Same(a.P[i],b.P[i])&&
                    Same(a.U[i],b.U[i])&&Same(a.V[i],b.V[i])&&Same(a.W[i],b.W[i]);
                maxK=Max(maxK,Abs(a.T[i]-b.T[i]));
                maxC=Max(maxC,64*Abs(a.M[i]-b.M[i]));
                speedError=Max(speedError,Max(Abs(a.U[i]-b.U[i]),Max(Abs(a.V[i]-b.V[i]),Abs(a.W[i]-b.W[i]))));
            }
            exact&=control.Door==Current.Door;
            if(before)
            {
                if(!repeat){initialK=maxK;initialC=maxC;}
            }
            else
            {
                var f=control.Flux;
                gross+=f.SmokeAB+f.SmokeBA;
                netError+=Abs(Current.Flux.Mass-f.Mass);
                heatFluxError+=Abs(Current.Flux.Energy-f.Energy);
            }
            if(arrival<0&&r.MassB>=.1)arrival=tick;
            if(low<0&&r.Low>=.1)low=tick;
            if(expected<0&&reference.MassB>=.1)expected=tick;
            if(expectedLow<0&&reference.Low>=.1)expectedLow=tick;
            if((r.Probe>=.1)!=(reference.Probe>=.1))wrong++;
            if(!repeat&&tick%10==0)trace.WriteLine($"{key},{tick/10},{r.HeatB},{r.MassB},{r.Low},{r.Probe},{reference.MassB},{reference.Low},{reference.Probe}");
        }
        public void Finish(StreamWriter rows)
        {
            Require(first==initial.Restore(initial.Tick).Hash(),"snapshot alias");
            bool Near(int a,int b)=>a<0||b<0?a==b:Abs(a-b)<=30;
            bool detector=Near(arrival,expected)&&Near(low,expectedLow)&&wrong==0&&maxK<=.5&&maxC<=.05&&netError<=Max(1e-8,.05*gross);
            if(skip)Require(!exact&&!detector,"invalid quiescence control");
            else if(form is Form.Raw or Form.Runs or Form.Sparse or Form.Best)
                Require(exact&&detector&&maxK==0&&maxC==0&&speedError==0&&netError==0&&heatFluxError==0,"room restart");
            rows.WriteLine($"{key},{initial.Layout},{initial.Payload},{initial.Scalars},{peak},{checks},{initialK},{initialC},{maxK},{maxC},{speedError},{arrival},{low},{expected},{expectedLow},{wrong},{netError},{gross},{heatFluxError},{div},{heatError},{massError},{exact},{detector},{Current.Hash():X16}");
        }
    }

    static void RoomsTest()
    {
        using var rows=Csv("room","fixture,schedule,form,layout,bytes,scalarBytes,peakBytes,checkpoints,initialK,initialC,maxK,maxC,maxFace,arrivalTick,lowTick,expectedTick,expectedLowTick,wrong,netL1,gross,heatL1,div,heatError,massError,exact,detector,endHash");
        using var trace=Csv("trace","fixture,schedule,form,time,heatB,massB,lowerB,probe,expectedB,expectedLower,expectedProbe");
        Require(Read(Start("Near").a)==Read(Start("Far").a),"paired inventory");
        foreach(string fixture in new[]{"Near","Far","Layer","Original"})
        foreach(string schedule in new[]{"Once","Cycles"})
        {
            bool original=fixture=="Original";
            int start=original?700:0,end=original?1800:400;
            var baseline=Start(fixture);
            var trials=new List<Trial>();
            foreach(var form in new[]{Form.Raw,Form.Runs,Form.Sparse,Form.Best,Form.Mean,Form.Buckets,Form.Peaks,Form.Still})
                trials.Add(new(baseline,start,fixture,schedule,form));
            if(fixture=="Near"&&schedule=="Once")trials.Add(new(baseline,start,fixture,schedule,Form.Best,true));
            for(int tick=start;tick<=end;tick++)
            {
                if(tick>start)
                {
                    int i=tick-1;
                    Forcing input=original?baseline.Run.Input(i):new(i<120?200:i<170?0:100,0,0);
                    baseline.Step(input);
                    foreach(var tr in trials)tr.Advance(i,input);
                }
                var r=Read(baseline.a);
                foreach(var tr in trials)tr.Compare(baseline,r,tick,trace,tick==start);
                if(schedule=="Cycles"&&tick>start&&tick<end&&tick%100==0)
                    foreach(var tr in trials)
                    {
                        tr.Restart(tick);
                        tr.Compare(baseline,r,tick,trace,true,true);
                    }
            }
            if(original)Require(baseline.Hash()==0x03E41BE7C5C4E807UL,"changed historical control");
            foreach(var tr in trials)tr.Finish(rows);
        }
    }
}
