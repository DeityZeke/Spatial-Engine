namespace Rooms;

enum Mode { Exact, Reduced, Structural, Recovery, Residual }

// Decimal digits are opening widths in half metres, from west to east.
readonly record struct Forcing(int Doors, double Heat, double Smoke, double Impulse = 0, int Source = 0)
{
    public int Width(int edge) => edge switch { 0 => Doors/100, 1 => Doors/10%10, _ => Doors%10 };
}

readonly record struct Replay(string Name, int Steps, int Count = 2)
{
    public static readonly Replay[] All = [
        new("original",1800), new("reversal",1350), new("baseline",750),
        new("impulse",750), new("chain",1000,4)
    ];

    public Forcing At(int i) => Name switch
    {
        "original" => new(i switch { <350 => 0, <550 => 200, <700 => 100, <1000 => 0, _ => 200 },
            i is >=50 and <850 ? 1200 : 0, i is >=200 and <300 ? 1 : 0),
        "reversal" => new(i switch {
            <237 => 0, <241 => 200, <244 => 100, <246 => 0, <251 => 100,
            <483 => 200, <527 => 100, <852 => 200, <861 => 0, _ => 200 },
            i switch { <23 => 0, <386 => 1200, <1042 => 1800, _ => 0 },
            i is >=117 and <217 ? 1 : 0, Source: i>=386 ? 1 : 0),
        "baseline" or "impulse" => new(200, i is >=30 and <480 ? 1200 : 0,
            i is >=100 and <200 ? 1 : 0,
            Name=="baseline" ? 0 : i switch { 317 => .30, 443 => -.30, _ => 0 }),
        "chain" => new(i switch { <163 => 0, <336 => 212, <341 => 101, <354 => 020,
            <612 => 222, <647 => 201, _ => 122 },
            i is >=15 and <680 ? 1200 : 0, i is >=70 and <170 ? 1 : 0),
        _ => throw new ArgumentOutOfRangeException()
    };
}
