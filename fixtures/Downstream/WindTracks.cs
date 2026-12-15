using System.Numerics;
using System.Diagnostics;
using SpatialLab.Flow;

namespace SpatialLab.Downstream;

public struct WindPoint
{
    public Vector3 Position, Previous, LastDirection, Recent;
    public int Id, Born, End, Passage, Probe, Far, Attempted;
    public bool Active, Engulfed, Exterior, Unresolved;
    public string Cohort;
    public float Moved, MaxTurn, PassageX, PassageY;
    public readonly string Status => Engulfed ? "engulfed" : Unresolved ? "unresolved" : !Active ? "exited" :
        Moved < .0001f ? "trapped" : "pending";
}

public readonly record struct Attempt(int Step,int Id,Vector3 From,Vector3 Proposed,AirState Evidence);

/// <summary>Fixed 120 Hz movement independent of the host frame clock. Geometry never comes from presentation.</summary>
public sealed class WindTracks
{
    public readonly WindPoint[] Points;
    private readonly Vector3[] positions;
    private readonly AirSample[] answers;
    private readonly int[] indices;
    private readonly int population;
    public int Count, Step, Attempts, AcceptedInvalid, AcceptedClosed, Unavailable, Fallbacks;
    public long Samples, SamplingTicks, MovementTicks;
    public bool Interpolate, Direct, Record;
    public readonly List<Attempt> Incidents = [];
    public readonly List<float> Angles = [], WallTurns = [], GapTurns = [];
    public int FirstNewProbe;
    public long MovingSamples;
    public double Metres;
    public int EditAt = -100;
    public List<float> ExitTurns = [], EditTurns = [];
    public int Horizon = 3840;
    public WindTracks(int population = 512)
    {
        this.population = population;
        Points = new WindPoint[population];
        positions = new Vector3[population];
        answers = new AirSample[population];
        indices = new int[population];
    }
    public void Emit(Vector3 p,string label)
    {
        Points[Count] = new() { Id = Count, Position = p, Previous = p, Recent = p,
            Active = true, Born = Step, Cohort = label };
        Count++;
    }
    public void SheetB()
    {
        for (int y = 8; y < 24; y++)
        for (int x = 16; x < 48; x++) Emit(new(x+.5f,y+.5f,29.5f),"B");
    }
    public void Release(bool duct)
    {
        int side = population switch { 2048 => 2, 8192 => 4, _ => 1 };
        if (Step % 24 != 0 || Step > 78*24) return;
        for (int j = 0; j < side; j++)
        for (int i = 0; i < side; i++)
        {
            Vector3 offset = new(.25f+(i+.5f)*.5f/side,.25f+(j+.5f)*.5f/side,5.5f);
            if (Step % 480 == 0 && (population != 128 || Step == 0))
            {
                for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    int m = Math.Abs(x)+Math.Abs(y);
                    Emit(offset+new Vector3(x,y,0),m == 0 ? "center" : m == 1 ? "inner" :
                        Math.Max(Math.Abs(x),Math.Abs(y)) == 3 ? "outer" : "intermediate");
                }
            }
            for (int a = 0; a < 4; a++)
            {
                if (population == 128 && Step/24%4 != a) continue;
                Emit(offset+(a switch { 1 => Vector3.UnitX, 2 => Vector3.UnitY,
                    3 => Vector3.UnitX*(duct ? 3 : 4), _ => default }), a==0 ? "stream" : "line");
            }
        }
    }

    private static Vector3 Floor(Vector3 p) => new(MathF.Floor(p.X),MathF.Floor(p.Y),MathF.Floor(p.Z));
    public static Vector3 Smooth(DownstreamView view,Vector3 p,Vector3 raw,out bool fallback)
    {
        fallback = false;
        var q = p - new Vector3(.5f);
        var baseCell = Floor(q);
        var t = q-baseCell;
        Vector3 sum = default;
        for (int a = 0; a < 8; a++)
        {
            float weight = ((a&1)==0 ? 1-t.X : t.X)*((a&2)==0 ? 1-t.Y : t.Y)*((a&4)==0 ? 1-t.Z : t.Z);
            if (weight == 0) continue;
            var sample = view.Sample(baseCell+new Vector3((a&1)+.5f,((a>>1)&1)+.5f,(a>>2)+.5f));
            if (sample.State <= AirState.Solid) { fallback = true; return raw; }
            sum += sample.Velocity*weight;
        }
        return sum;
    }

    public static float Angle(Vector3 a,Vector3 b) =>
        MathF.Atan2(Vector3.Cross(a,b).Length(),Vector3.Dot(a,b))*180/MathF.PI;

    // Each step is shorter than one cell per axis. Visit all incident cells at tied crossings.
    public static AirState Sweep(DownstreamView view,Vector3 from,Vector3 to)
    {
        Vector3 cell = Floor(from), delta = Floor(to)-cell;
        if (delta == default) return AirState.Exposed;
        Vector3 times = new(float.PositiveInfinity);
        for (int d=0;d<3;d++)
            if (delta[d]!=0) times[d]=(cell[d]+(delta[d]>0 ? 1 : 0)-from[d])/(to[d]-from[d]);
        while (true)
        {
            float first = Math.Min(times.X, Math.Min(times.Y,times.Z));
            if (!float.IsFinite(first)) return AirState.Exposed;
            int bits=0;
            for(int d=0;d<3;d++) if(times[d]<=first+1e-6f) { bits |= 1<<d; times[d]=float.PositiveInfinity; }
            Vector3 next = cell;
            for(int m=bits;m!=0;m=(m-1)&bits)
            {
                var test = cell;
                for(int d=0;d<3;d++) if((m&(1<<d))!=0) test[d]+=delta[d];
                if (m == bits) next = test;
                if (test.Z >= view.Box.Length) continue;
                var state=view.Sample(test+new Vector3(.5f)).State;
                if (state<=AirState.Solid) return state;
            }
            cell = next;
        }
    }

    public void Advance(WindScene scene,bool timed = false)
    {
        var view = scene.View;
        long begin = timed ? Stopwatch.GetTimestamp() : 0;
        int live = 0;
        for (int i=0;i<Count;i++)
            if (Points[i].Active) { positions[live]=Points[i].Position; indices[live++]=i; }
        view.SamplePositions(positions.AsSpan(0,live),answers);
        Samples += live;
        long middle = timed ? Stopwatch.GetTimestamp() : 0;
        var direct = Direct ? new ResponsiveFlow(scene.Geometry,scene.Flow) : default;
        for (int j=0;j<live;j++)
        {
            ref var point = ref Points[indices[j]];
            var p = positions[j];
            point.Previous = p;
            var response = answers[j];
            if (response.State <= AirState.Solid)
            {
                point.Active=false;
                point.Engulfed=response.State==AirState.Solid;
                point.Unresolved=!point.Engulfed;
                point.End=Step;
                continue;
            }
            var v=response.Velocity;
            if (Direct)
            {
                var a=direct.Sample(new(p.X,p.Y,p.Z));
                if (!a.Resolved) { Unavailable++; continue; }
                v=a.Velocity;
            }
            if (Interpolate)
            {
                v=Smooth(view,p,v,out bool fallback);
                if (fallback) Fallbacks++;
            }
            Vector3 q=p+v/120;
            var check=Sweep(view,p,q);
            if(check<=AirState.Solid)
            {
                if (Record) Incidents.Add(new(Step,point.Id,p,q,check));
                if(check==AirState.Solid) { point.Attempted++; Attempts++; }
                else Unavailable++;
                continue;
            }
            if (Record)
            {
                if (q.Z<scene.Box.Length && scene.Geometry.GetCell(new((int)MathF.Floor(q.X),(int)MathF.Floor(q.Y),(int)MathF.Floor(q.Z)))==PointOccupancy.Occupied)
                    AcceptedInvalid++;
                Metres += (q-p).Length();
                if (v.Length()>=.05f && (q-p).Length()>=.0004f)
                {
                    MovingSamples++;
                    if (point.LastDirection!=default)
                    {
                        float turn=Angle(point.LastDirection,v);
                        Angles.Add(turn);
                        if(p.Z>=9 && p.Z<11) ExitTurns.Add(turn);
                        if(Step-EditAt is >=0 and <12) EditTurns.Add(turn);
                        if(p.Z>=6.5f && p.Z<=7.01f) WallTurns.Add(turn);
                        if(p.Z>=7 && p.Z<8 && p.X>=0 && p.X<1 && p.Y>=0 && p.Y<1) GapTurns.Add(turn);
                        point.MaxTurn=Math.Max(point.MaxTurn,turn);
                    }
                    point.LastDirection=v;
                }
                else point.LastDirection=default;
            }
            point.Position=q;
            if(Step>=Horizon-240) point.Moved+=(q-p).Length();
            if(p.Z<8 && q.Z>=8)
            {
                var cross=Vector3.Lerp(p,q,(8-p.Z)/(q.Z-p.Z));
                point.Passage=Step+1;
                point.PassageX=cross.X;
                point.PassageY=cross.Y;
                point.Exterior=cross.X < -3 || cross.X>=4 || cross.Y < -3 || cross.Y>=4;
                if(scene.Closed && !point.Exterior) AcceptedClosed++;
            }
            if(p.Z<10 && q.Z>=10)
            {
                point.Probe=Step+1;
                if(point.Born>=1440 && !point.Exterior && FirstNewProbe==0) FirstNewProbe=Step+1;
            }
            if(p.Z<14 && q.Z>=14) point.Far=Step+1;
            if(q.Z>=scene.Box.Length) { point.Active=false; point.End=Step+1; }
        }
        Step++;
        if(timed) { SamplingTicks+=middle-begin; MovementTicks+=Stopwatch.GetTimestamp()-middle; }
    }
}
