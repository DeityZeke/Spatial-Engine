using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

// Offline evidence only. Inspect PE metadata without loading either implementation.
Console.WriteLine("component,files,lines,nonblank,publicTypes,internalTypes,interfaces,abstractClasses,publicMethods,externalAssemblyEdges");
foreach(var name in new[]{"Spatial.Core","Spatial.Core.Next"}){
    var dir="src/"+name;
    using var file=File.OpenRead($"{dir}/bin/Release/net11.0/{name}.dll");
    using var pe=new PEReader(file);
    var md=pe.GetMetadataReader();
    int pub=0,other=0,interfaces=0,abstracts=0,methods=0;
    foreach(var h in md.TypeDefinitions){
        var t=md.GetTypeDefinition(h);
        var n=md.GetString(t.Name);
        if(n.StartsWith('<')||n.Contains("DisplayClass"))continue;
        var access=t.Attributes&TypeAttributes.VisibilityMask;
        if(access is TypeAttributes.Public or TypeAttributes.NestedPublic)pub++;else other++;
        if(t.Attributes.HasFlag(TypeAttributes.Interface))interfaces++;
        else if(t.Attributes.HasFlag(TypeAttributes.Abstract)&&!t.Attributes.HasFlag(TypeAttributes.Sealed))abstracts++;
        if(access!=TypeAttributes.Public&&access!=TypeAttributes.NestedPublic)continue;
        foreach(var id in t.GetMethods()){
            var a=md.GetMethodDefinition(id).Attributes;
            if((a&MethodAttributes.MemberAccessMask)==MethodAttributes.Public&&!a.HasFlag(MethodAttributes.SpecialName))methods++;
        }
    }
    var edges=md.AssemblyReferences.Select(h=>md.GetString(md.GetAssemblyReference(h).Name)).Count(n=>!n.StartsWith("System"));
    Print(name,Directory.GetFiles(dir,"*.cs"),$"{pub},{other},{interfaces},{abstracts},{methods},{edges}");
}
foreach(string dir in new[]{"tests/Next.Tests","examples/Next.Sample","scripts/Consolidation2A","tools/Spatial.Viewer"}){
    Print(dir,Directory.GetFiles(dir,dir.StartsWith("tools")?"Consolidation*.cs":"*.cs"),",,,,,");
}
static void Print(string name,string[] files,string metrics){
    var lines=files.SelectMany(File.ReadLines).ToArray();
    Console.WriteLine($"{name},{files.Length},{lines.Length},{lines.Count(s=>!string.IsNullOrWhiteSpace(s))},{metrics}");
}
