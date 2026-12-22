using System.Reflection;
using System.Runtime.CompilerServices;
using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var asm=Assembly.LoadFrom(Path.GetFullPath(args[0]));
var types=asm.GetTypes().OrderBy(t=>t.FullName,StringComparer.Ordinal);
var rows=new List<string>{asm.FullName!};
rows.AddRange(asm.GetReferencedAssemblies().Select(x=>"needs "+x.FullName).Order(StringComparer.Ordinal));
rows.AddRange(asm.GetCustomAttributes<InternalsVisibleToAttribute>().Select(x=>"friend "+x.AssemblyName).Order(StringComparer.Ordinal));
static string Attributes(IEnumerable<CustomAttributeData> attributes)=>string.Join(",",attributes.Select(x=>x.ToString()).Order(StringComparer.Ordinal));
const BindingFlags flags=BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
if(asm.GetForwardedTypes().Length!=0)throw new Exception("Unexpected type forwarding");
foreach(var t in types.Where(t=>t.IsVisible||args.Contains("--all"))){
    rows.Add($"{(t.IsVisible?"export":"hidden")} {t.FullName} {t.Attributes} {t.BaseType} {Attributes(t.CustomAttributes)}".TrimEnd());
    foreach(var i in t.GetInterfaces().Select(i=>i.ToString()).Order(StringComparer.Ordinal))rows.Add("  implements "+i);
    foreach(var m in t.GetMembers(flags).OrderBy(x=>x.ToString(),StringComparer.Ordinal)){
        var detail=m switch{
            MethodBase a=>a.Attributes+" "+string.Join(",",a.GetParameters().Select(p=>$"{p.Attributes} {p.Name}={p.DefaultValue} {Attributes(p.CustomAttributes)}"))+
                (a is MethodInfo f?" "+Attributes(f.ReturnParameter.CustomAttributes)+" "+string.Join(",",f.ReturnParameter.GetRequiredCustomModifiers().Select(v=>v.Name)):""),
            FieldInfo f=>f.Attributes+" "+(f.IsLiteral?f.GetRawConstantValue():""),
            _=>""
        };
        rows.Add($"  {m.MemberType} {m} {detail} {Attributes(m.CustomAttributes)}".TrimEnd());
    }
}
if(args.Length>1&&args[1]!="--all"){
    if(!File.ReadLines(args[1]).SequenceEqual(rows))throw new Exception("Dynamics contracts, dependencies or grants changed. Review manifest.");
    Console.WriteLine($"PASS {asm.GetExportedTypes().Length} public types, {rows.Count(x=>x.StartsWith("  ")&&!x.StartsWith("  implements"))} members");
}else foreach(var row in rows)Console.WriteLine(row);
