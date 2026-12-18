#:property PublishAot=false
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

static string Hash(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
using var report = File.CreateText(args.Single());
report.WriteLine("library,binary,contract,types,members,dependencies,friends");
foreach(var dir in Directory.GetDirectories("src").Order(StringComparer.Ordinal))
{
    string n = Path.GetFileName(dir);
    string file = $"{dir}/bin/Release/net11.0/{n}.dll";
    if(!File.Exists(file)) continue;
    var asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(file));
    var types = asm.GetExportedTypes();
    int count = types.Sum(t => t.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Public |
        BindingFlags.Instance | BindingFlags.Static).Length);
    var dependencies = asm.GetReferencedAssemblies().Select(x => x.Name!)
        .Where(x => !x.StartsWith("System",StringComparison.Ordinal)).Order(StringComparer.Ordinal);
    var friends = asm.CustomAttributes.Where(x => x.AttributeType.Name == "InternalsVisibleToAttribute")
        .Select(x => x.ConstructorArguments[0].Value!.ToString()).Order(StringComparer.Ordinal);
    report.WriteLine($"{n},{Hash(file)},{Hash($"{dir}/obj/Release/net11.0/ref/{n}.dll")},{types.Length},{count},{string.Join(' ',dependencies)},{string.Join(' ',friends)}");
}
