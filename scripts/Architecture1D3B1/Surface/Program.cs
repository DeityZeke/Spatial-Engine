using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;

var root = Path.GetFullPath(args.Single());
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var path = Path.Combine(root, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                         BindingFlags.Instance | BindingFlags.DeclaredOnly;
static string Attributes(IEnumerable<CustomAttributeData> values) =>
    string.Join(" ", values.Select(a => a.ToString()).Order(StringComparer.Ordinal));
foreach (var file in Directory.GetFiles(root, "*.dll").Order(StringComparer.Ordinal))
{
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
    Console.WriteLine($"assembly {assembly.FullName} {new FileInfo(file).Length}");
    foreach (var r in assembly.GetReferencedAssemblies().Select(a => a.FullName).Order(StringComparer.Ordinal))
        Console.WriteLine($"needs {r}");
    foreach (var grant in assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(g => g.AssemblyName).Order(StringComparer.Ordinal))
        Console.WriteLine($"friend {grant}");
    foreach (var t in assembly.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal))
    {
        var layout = t.StructLayoutAttribute;
        Console.WriteLine($"type {t.FullName} {t.Attributes} {t.BaseType} {layout?.Value}/{layout?.Pack}/{layout?.Size}/{layout?.CharSet} {Attributes(t.CustomAttributes)}");
        foreach (var i in t.GetInterfaces().OrderBy(i => i.FullName, StringComparer.Ordinal)) Console.WriteLine($"interface {i}");
        // Include private fields in declaration order for sequential records and structs.
        foreach (var f in t.GetFields(all).OrderBy(f => f.MetadataToken))
            Console.WriteLine($"field {f.Attributes} {f} {(f.IsLiteral ? f.GetRawConstantValue() : "")} {Attributes(f.CustomAttributes)}");
        foreach (var m in t.GetMembers(all).OrderBy(m => m.ToString(), StringComparer.Ordinal))
        {
            if (m is FieldInfo or Type) continue;
            if (m is MethodBase method)
            {
                if (method.IsPrivate || method.IsAssembly) continue;
                Console.WriteLine($"method {method.Attributes} {method} {Attributes(method.CustomAttributes)}");
                foreach (var p in method.GetParameters())
                    Console.WriteLine($"parameter {p.Attributes} {p} {p.DefaultValue} {Attributes(p.CustomAttributes)}");
                if (method is MethodInfo mi) Console.WriteLine($"returns {Attributes(mi.ReturnParameter.CustomAttributes)}");
            }
            else Console.WriteLine($"{m.MemberType} {m} {Attributes(m.CustomAttributes)}");
        }
    }
}
