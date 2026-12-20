using System.Runtime.InteropServices;
using System.Security.Cryptography;
namespace IslandLab;
static partial class Checks
{
    public static void Need(bool ok,string name)
    {
        if(!ok)throw new InvalidDataException(name);
    }
    public static double[][] Fields(Atmosphere a)=>[a.Ground,a.Store,a.Sunlight,a.Evap,a.Rainfall,a.RainRate,
        a.U,a.V,a.W,a.Theta,a.Vapour,a.Cloud,a.Tag,a.Pressure];
    public static string Fingerprint(Atmosphere a)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach(double[] x in Fields(a)) hash.AppendData(MemoryMarshal.AsBytes(x.AsSpan()));
        double[] sums=[a.Time,a.Steps,a.Solves,a.Solar,a.Reflected,a.Loss,a.Sensible,a.Evaporated,
            a.Condensed,a.Recycled,a.Deposited,a.MaxSpeed,a.WorstResidual,a.MaxCfl];
        hash.AppendData(MemoryMarshal.AsBytes(sums.AsSpan()));
        using var stream=new MemoryStream();
        new Frame(a).Write(new BinaryWriter(stream));
        hash.AppendData(stream.ToArray());
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
