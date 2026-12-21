static partial class Program
{
    static void Main(string[] args)
    {
        if(args[0]=="test")Test();
        else throw new ArgumentException();
    }
}
