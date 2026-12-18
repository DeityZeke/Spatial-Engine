using System.IO.Compression;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Spatial.Viewer")]
[assembly: InternalsVisibleTo("Activity.Bench")] // Trusted checkpoint restoration in 2C only.
namespace SpatialLab.Smoke;

// Trusted sealed lab checkpoints only. Positions are implicit in DFS order.
// Rebuild object links on restore. Scratch values are recomputed before use.
public sealed partial class SmokeField
{
    internal void SaveStart(Stream stream)
    {
        if(geometry.HasValue||vent||half!=16||Decay!=0||Sources!=4||initial!=0||escaped!=0)
            throw new InvalidOperationException();
        using var w=new BinaryWriter(new BrotliStream(stream,CompressionLevel.Fastest));
        w.Write(0x3642534d);w.Write((int)mode);w.Write((int)Policy);w.Write(Seconds);w.Write(issued);
        w.Write(nextMerge);w.Write(Splits);w.Write(Merges);w.Write(Steps);w.Write(Evaluations);w.Write(Transfers);
        foreach(var (key,(p,q)) in emitters)
        {w.Write(key);w.Write(p.X);w.Write(p.Y);w.Write(p.Z);w.Write(q);}
        void Store(Node n)
        {
            w.Write((byte)(n.Kids?.Length??0));w.Write(n.Born);
            if(n.Kids!=null)foreach(var k in n.Kids)Store(k);
            else{w.Write(n.M);w.Write(n.Active);w.Write(n.Eligible);}
        }
        if(pitch>0)for(int i=0;i<mass.Length;i++){w.Write(mass[i]);w.Write(active[i]);}
        else foreach(var n in roots.Values)Store(n);
    }

    internal static SmokeField LoadStart(Stream stream,bool diagnostics=false)
    {
        using var r=new BinaryReader(new BrotliStream(stream,CompressionMode.Decompress));
        if(r.ReadInt32()!=0x3642534d)throw new InvalidDataException();
        var f=new SmokeField((SmokeMode)r.ReadInt32(),policy:(Condensation)r.ReadInt32(),diagnostics:diagnostics)
        {
            Seconds=r.ReadDouble(),issued=r.ReadDouble(),nextMerge=r.ReadDouble(),Splits=r.ReadInt32(),
            Merges=r.ReadInt32(),Steps=r.ReadInt64(),Evaluations=r.ReadInt64(),Transfers=r.ReadInt64()
        };
        for(int i=0;i<4;i++)f.Set(r.ReadInt32(),new(r.ReadInt32(),r.ReadInt32(),r.ReadInt32()),r.ReadDouble());
        void Restore(Node n)
        {
            int size=r.ReadByte();n.Born=r.ReadDouble();
            if(size==0){n.M=r.ReadDouble();n.Active=r.ReadBoolean();n.Eligible=r.ReadBoolean();return;}
            if(n.Slab||n.H==1||size is not(4 or 64)||size==4&&n.H!=4)throw new InvalidDataException();
            n.Kids=new Node[size];f.sites+=size;
            for(int i=0;i<size;i++)
            {
                int h=n.H/4;
                n.Kids[i]=size==4?new(n.P.Shift(1,i),4,0,true):new(Child(n.P,i,h),h,0);
                Restore(n.Kids[i]);
            }
        }
        if(f.pitch>0)for(int i=0;i<f.mass.Length;i++){f.mass[i]=r.ReadDouble();f.active[i]=r.ReadBoolean();}
        else
        {
            foreach(var n in f.roots.Values)Restore(n);
            f.dirty=true;f.Connect();Array.Clear(f.Ticks);
        }
        if(!(Math.Abs(f.Total()-f.issued)<1e-6))throw new InvalidDataException();
        return f;
    }
}
