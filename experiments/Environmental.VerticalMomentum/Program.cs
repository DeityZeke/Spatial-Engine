static partial class Program
{
    static void Main(string[] args)
    {
        if(args[0]=="test")Test();
        else if(args[0]=="pack")Pack(args[1],args[2]);
        else if(args[0]=="timing")Timing(int.Parse(args[1]),args[2]);
        else if(args[0]=="run")Campaign(args[1]);
        else if(args[0]=="symmetry")Symmetry(Directory.CreateDirectory(args[1]).FullName);
        else throw new ArgumentException();
    }
}
