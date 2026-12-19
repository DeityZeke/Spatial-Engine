using Godot;
using Windward;
using static Windward.Part;

public partial class Island
{
    // One rendered callback per 90 Hz physics tick. Test longitudinal travel
    // alongside a framed wall, including both landing transitions.
    IEnumerable<int> StairTrial()
    {
        var b=bench!;
        var w=b.World;
        motor.Place(new(7,.02f,16));Home();yield return 40;
        Press(Key.B);Pick(Part.FloorTile);
        foreach(int f in Aim(new(7,0,13),48))yield return f;
        Need(b.Reason==""&&b.Proposed.P.DistanceTo(new(7,0,13))<.002f,"ground floor "+b.Reason);
        Click();yield return 5;Need(w.Pieces.Count==1,"ground placement");
        Pick(Wall);
        foreach(float z in new[]{13f,13.5f})
        {
            foreach(int f in Aim(new(7,.18f,z),45))yield return f;
            Need(b.Reason==""&&b.Proposed.P.DistanceTo(new(7,.18f,z))<.002f,$"wall {z} {b.Proposed} {b.Reason}");
            Click();yield return 8;Need(w.Pieces.Count==5,"wall placement");
            Press(Key.Z,ctrl:true);yield return 5;
        }
        foreach(int z in new[]{13,11,9})
        {
            if(z!=13)Accept(w.Place(Piece.At(Foundation,new(7,.18f,z))));
            Accept(w.Place(Piece.At(Wall,new(8,.18f,z),900)));
        }
        Pick(Stairs);
        foreach(int f in Aim(new(7.48f,.18f,12.1f),48))yield return f;
        Need(b.Reason==""&&b.Proposed.P.DistanceTo(new(7.3f,.18f,12))<.002f,$"wall lane {b.Proposed} {b.Reason}");
        Click();yield return 8;Press(Key.B);
        Need(w.Pieces.Values.Any(m=>m.Data.Kind==Stairs),"stair placement");
        Accept(w.Place(Piece.At(Part.FloorTile,new(7,2.78f,8))));
        foreach(int f in Go(5.7f,16))yield return f;
        foreach(int f in Aim(new(7.2f,1.5f,11),35))yield return f;
        yield return 30;Snapshot("wall-stairs");
        foreach(var (walk,run,sprint) in new[]{(true,false,false),(false,false,false),(false,true,false),(false,true,true)})
        {
            motor.Place(new(7.3f,.19f,13.4f));Home();
            orbit.Pitch=8;
            yield return 45;
            foreach(bool up in new[]{true,false})
            {
                float peak=0,reverse=0,slowest=10,fastest=0;
                int air=0,n=0;
                buildDrive=new(up?Vector2.Up:Vector2.Down,Walk:walk,Run:run,Sprint:sprint);
                for(int i=0;i<600&&(up?motor.Position.Z>8.2f:motor.Position.Z<12.95f);i++)
                {
                    var before=motor.Position;
                    yield return 1;
                    if(before.Z is <8 or >13)continue;
                    float dy=(motor.Position.Y-before.Y)*(up?1:-1);
                    peak=Math.Max(peak,Math.Abs(dy));reverse=Math.Max(reverse,-dy);
                    if(!motor.Body.IsOnFloor())air++;
                    if(before.Z is >9.3f and <11.7f)
                    {
                        n++;slowest=Math.Min(slowest,dy);fastest=Math.Max(fastest,dy);
                    }
                }
                buildDrive=default;
                GD.Print($"Stairs {motor.Gait} up={up} peakMm={peak*1000:F2} reverseMm={reverse*1000:F2} air={air} interiorMm={slowest*1000:F2}..{fastest*1000:F2} n={n} end={motor.Position}");
                Need(up?motor.Position.Z<=8.2f&&motor.Position.Y>2.94f:motor.Position.Z>=12.95f&&motor.Position.Y<.2f,"landing");
                Need(n>20&&air==0&&peak<.075f&&reverse<.01f&&slowest>0,"continuous step");
                yield return 35;
            }
        }
    }
}
