using SpatialLab.Smoke;
using System.Security.Cryptography;
namespace Baseline;

static partial class Program
{
    // Exclude CLR padding and preserve floating point bit patterns and DFS order.
    static string Digest(SmokeView view)
    {
        using var bytes = new MemoryStream();
        using var w = new BinaryWriter(bytes);
        foreach(var c in view.Cells)
        {
            w.Write(c.P.X); w.Write(c.P.Y); w.Write(c.P.Z); w.Write(c.H);
            w.Write(c.Mass); w.Write(c.Active); w.Write(c.New); w.Write(c.Eligible); w.Write(c.Slab);
        }
        w.Write(JsonSerializer.Serialize(view.Ledger));
        return Convert.ToHexString(SHA256.HashData(bytes.GetBuffer().AsSpan(0,(int)bytes.Length)));
    }
    static void Jit(){var f=Fresh(); Emit(f); for(int i=0;i<20;i++) f.Advance(.025);}
    static partial void Secondary();
    static partial void Contacts();
}
