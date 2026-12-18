namespace Rooms;

enum Method { Previous, Zero, Fast, Check4, Tuned, PCG }

readonly record struct Case(string Name,int Scale,int Steps,double Dt)
{
    public static readonly Case[] All=[
        new("original",4,1800,.1),new("impulse",4,750,.1),
        new("grid2",2,120,.1),new("grid4",4,120,.1),new("grid8",8,240,.05)
    ];
    public int Cells=>30*Scale*Scale*Scale;
    public Forcing Input(int i)
    {
        if(Name is "original" or "impulse") return new Replay(Name,Steps).At(i);
        int tick=Scale==8?i/2:i;
        int door=tick switch { <30=>0,<60=>200,<70=>100,<80=>0,_=>200 };
        return new(door,tick is >=5 and <90?1200:0,tick is >=10 and <50?1:0);
    }
}
