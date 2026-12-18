// Untimed differential test against each separately built assembly.
using SpatialLab;
using SpatialLab.Smoke;
using System.Security.Cryptography;
using System.Reflection;
using System.Collections;
using System.Text.Json;

using var input=File.OpenRead("docs/evidence/sandbox.6b/C3-1024.br");
var f=(SmokeField)typeof(SmokeField).GetMethod("LoadStart",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,[input,true])!;
f.AuditEnabled=true;
var options=new JsonSerializerOptions{IncludeFields=true};
var first=f.Publish();
var old=first.Cells.ToArray();
var world=new OccupancyWorld(new DomainLattice(5,5,5,5));
var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
var edges=typeof(SmokeField).GetField("edges",flags)!;
Aperture a=new(1,Surface.Ceiling,-14,-14,1);
Aperture b=new(2,Surface.Ceiling,8,8,2);
SmokeView? held=null;
double[]? outside=null;
for(int i=0;i<120;i++)
{
    if(i is 0 or 20 or 50) f.Bind(Discharge.Passive,[a]);
    if(i is 3 or 23 or 53) f.Bind(Discharge.Passive,[a,b]);
    if(i is 10 or 30 or 60) f.Bind(Discharge.Sealed,[]);
    if(i is 12 or 16)
    {
        world.StageCell(new(2,7,2),i==12);
        f.Replace(world.Publish());
    }
    if(i==34) f.Set(7,new(10,31,10),3);
    if(i==40) f.Remove(7);
    if(i==70){for(int k=0;k<4;k++)f.Remove(k);f.Decay=.15;}
    f.Advance(.025);
    var v=f.Publish();
    if(i==7){held=v;outside=v.Ventilation!.ExteriorMass.ToArray();}
    if(!first.Cells.SequenceEqual(old)||held!=null&&!held.Ventilation!.ExteriorMass.SequenceEqual(outside)
        ||Math.Abs(v.Ledger.Residual)>1e-6)throw new InvalidDataException("Held state or balance");
    using var data=new MemoryStream();
    using var w=new BinaryWriter(data);
    void Write<T>(T value)=>w.Write(JsonSerializer.Serialize(value,options));
    Write(new{v.Ledger,f.Sources,f.Records,f.Links,f.Transfers,f.Splits,f.Merges,f.Evaluations,f.Steps,
        f.Reopened,f.LoadedMerges,f.Groups,f.Supply});
    var ext=v.Ventilation!;
    Write(new{ext.RoofNet,ext.Inventory,ext.WallExit,ext.OuterExit});
    foreach(double mass in ext.ExteriorMass)w.Write(mass);
    foreach(var port in ext.Outlets)Write(port);
    foreach(var c in v.Cells){
        w.Write(c.P.X);w.Write(c.P.Y);w.Write(c.P.Z);w.Write(c.H);w.Write(c.Mass);
        w.Write(c.New);w.Write(c.Active);w.Write(c.Slab);w.Write(c.Eligible);
        var work=f.Inspect(c.P);
        w.Write(work.Request);w.Write(work.Received);w.Write(work.Net);
    }
    var p=new Site(10,31,10);
    var coverage=v.Read(p,out var sampled);
    Write(coverage);
    if(coverage==Coverage.Air) Write(sampled);
    if(i is 0 or 3 or 12 or 16 or 34 or 60 or 119)
    {
        // The old Full implementation predates OrderedContacts.
        foreach(object face in (IEnumerable)edges.GetValue(f)!)
        {
            object Get(string key)=>face.GetType().GetProperty(key,flags)!.GetValue(face)!;
            foreach(var node in new[]{Get("A"),Get("B")}){
                var site=(Site)node.GetType().GetField("P",flags)!.GetValue(node)!;
                w.Write(site.X);w.Write(site.Y);w.Write(site.Z);
            }
            w.Write((double)Get("Area"));w.Write((double)Get("Distance"));w.Write((bool)Get("Up"));
        }
    }
    Console.WriteLine($"{i},{Convert.ToHexString(SHA256.HashData(data.GetBuffer().AsSpan(0,(int)data.Length)))}");
}
