using System.Numerics;
using System.Runtime.CompilerServices;
using static System.Math;
namespace Rooms;

enum Kind { Tuned, Floor, Layers, Feature, Hybrid }
readonly record struct Scene(string Name,double Dt=.1)
{
    public static readonly string[] Unseen=["weaker","moved","higher","late"];
    public bool Single=>Name=="liner";
    public double H=>Name=="higher"?3:2.5;
    public double W=>Single?4:3;
    public double D=>Single?3:2;
    public double Source=>Single?1.25:Name=="moved"?2:1;
    public int Count=>Single?1:2;
    public double Volume=>W*H*D;
    public int Steps=>(int)Round((Single?120:Name=="reversal"?135:Name=="impulse"?75:180)/Dt);
    public Forcing At(int i)
    {
        int tick=(int)Floor(i*Dt*10+1e-7);
        if(Single) return new(0,tick<600?1200:0,tick is >=200 and <300?1:0);
        if(Name is "reversal" or "impulse")
        {
            var f=new Replay(Name,Steps).At(tick);
            if(Name=="impulse")
                f=f with {Impulse=i==(int)Ceiling(31.7/Dt-1e-7)?.30:i==(int)Ceiling(44.3/Dt-1e-7)?-.30:0};
            return f;
        }
        var orig=new Replay("original",1800);
        var input=orig.At(tick);
        return input with { Heat=Name=="weaker"?input.Heat*.5:input.Heat,
            Doors=Name=="late"?orig.At(tick-100).Doors:input.Doors };
    }
}

// Extend the linked EF.2D control only for the two changed supports.
sealed partial class Model
{
    public Model(Scene scene):this(new Case(scene.Name,4,scene.Steps,scene.Dt),Method.Tuned)
    {
        Grid=null; Cold=false;
        if(scene.H==2.5) return;
        a=new(24,(int)(4*scene.H),8,.25,scene.Dt);
        rows=new Row[a.Cells.Length];
        rhs=new double[a.P.Length];
    }

    public void Custom(Forcing f,int start)
    {
        if(previous!=f.Width(0)) Change(f.Width(0));
        a.Predict(); Project();
        Divergence=a.TransferInterior();
        if(!(Divergence<=1e-5)) throw new InvalidDataException("Divergence");
        Flux=Transfer();
        for(int z=2;z<6;z++)
        for(int x=start;x<start+4;x++)
        {
            int i=a.At(x,0,z);
            a.Heat[i]+=f.Heat*dt/(16*capacity);
            a.Mass[i]+=f.Smoke*dt/16;
        }
        a.Apply();
    }
}

// Historical liner and passive scalar from EF.0. Tracer uses the same directed
// air faces as the temperature update, with no vertical drift or removal.
sealed class Liner
{
    public readonly HeatRoom.Room Room=new();
    public readonly HeatRoom.Flow Flow;
    public readonly double[] Mass=new double[HeatRoom.Room.Size];
    readonly double[] delta=new double[HeatRoom.Room.Size];
    public Liner(double dt)=>Flow=new(Room,dt);
    public void Step(Forcing f,double dt)
    {
        Flow.Step(f.Heat);
        Array.Clear(delta);
        for(int axis=0;axis<3;axis++)
        {
            var v=axis==0?Flow.U:axis==1?Flow.V:Flow.W;
            int d=axis==0?1:axis==1?HeatRoom.Room.Row:HeatRoom.Room.Plane;
            foreach(int i in Room.Faces[axis])
            {
                double m=dt*4*v[i]*Mass[v[i]>=0?i:i+d];
                delta[i]-=m; delta[i+d]+=m;
            }
        }
        foreach(int i in Room.Heater) delta[i]+=f.Smoke*dt/16;
        foreach(int i in Room.Air) Mass[i]+=delta[i];
    }
}

sealed partial class Trial
{
    public readonly Kind Kind;
    public readonly Scene S;
    public readonly Model? Grid;
    public readonly Simple? Simple;
    public readonly Liner? Liner;
    public readonly Sections? Small;
    public readonly Patch? Local;
    public Exchange Flux;
    public long Iterations;
    public int Width;
    public double Div;
    public Trial(Kind kind,Scene s)
    {
        Kind=kind;S=s;
        if(kind==Kind.Hybrid)
        {
            if(s!=new Scene("original")) throw new NotSupportedException();
            Local=new();
        }
        switch(kind)
        {
            case Kind.Tuned:
                if(s.Single) Liner=new(s.Dt);
                else if(s.Name=="fine") Grid=new Model(new Case("fine",8,(int)(12/s.Dt),s.Dt),Method.Previous){Grid=new(8),Cold=false};
                else Grid=new(s);
                break;
            case Kind.Floor: Simple=new Simple("floor",s.Dt);break;
            default: Small=new(s,kind==Kind.Layers);break;
        }
    }

    public void Advance(Forcing f)
    {
        Width=f.Width(0);
        if(Grid is {} g)
        {
            if(S.Name is "higher" or "moved") g.Custom(f,(int)(S.Source*4)-2);
            else g.Advance(f);
            Flux=g.Flux;Iterations+=g.Iterations;Div=Max(Div,g.Divergence);
        }
        else if(Liner is {} l)
        {
            l.Step(f,S.Dt); Iterations+=l.Flow.Sweeps; Div=Max(Div,l.Flow.MaxDivergence);
        }
        else if(Simple!=null) Flux=Simple.Step(Width,f.Heat,f.Smoke);
        else Flux=Small!.Step(f);
        if(Local!=null)
        {
            Div=Max(Div,Local.Step(Width,Flux));
            Iterations=Local.Iterations;
        }
    }

    // The historical Read exposes only lower B. Inspect both donor arrays
    // read-only here without changing the measured historical implementation.
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="m")]
    static extern ref double[] Donors(Simple simple);
}
