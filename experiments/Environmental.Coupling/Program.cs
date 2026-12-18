using System.Diagnostics;
using System.Globalization;
using System.Runtime;

namespace Rooms;

static partial class Study
{
    static string path="";
    static StreamWriter Csv(string file,string columns)
    {
        StreamWriter w=new(Path.Combine(path,file+".csv"));
        w.WriteLine(columns);
        return w;
    }

    static Input At(string scenario,int i)
    {
        int t=i/10;
        int width=t switch {<35=>0,<55=>2,<70=>1,<100=>0,_=>2};
        double power=t is >=5 and <85?1200:0, smoke=t is >=20 and <30?1:0;
        return scenario switch
        {
            "pulse"=>new(2,0,t is >=15 and <35?1800:0,smoke),
            "rapid"=>new(i switch { <350=>0,<356=>2,<361=>1,<366=>0,<371=>2,<378=>0,_=>2},0,power,smoke),
            "reverse"=>new(2,t>=35?1:0,t is >=5 and <100?1200:0,smoke),
            "closed"=>new(0,0,power,smoke),
            "line" or "fork" or "large"=>new(2,0,power,smoke),
            _=>new(width,0,power,smoke)
        };
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        path=args[0];
        Directory.CreateDirectory(path);
        if(args[1]=="check") Diagnose();
        else Measure(int.Parse(args[1]));
    }

    static string Phase(int i)=>i switch
    {
        <50=>"rest",<200=>"heating",<350=>"internal",<370=>"opening",<550=>"full",
        <700=>"partial",<720=>"closing",<1000=>"isolated",<1020=>"reopen",_=>"decay"
    };

    public static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidDataException(message);
    }

    static Policy[] Selected=>Policy.Trials.Where(p=>p.Name is "P2" or "P4" or "Q2").ToArray();
}
