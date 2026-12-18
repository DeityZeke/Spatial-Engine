using System.Reflection;
using System.Runtime.Loader;

// Each family gets its original static state, dependencies and output format.
// Process counters remain cumulative across families within the same worker.
var folder = args[0];
var worker = args[1];
foreach (var key in args.Skip(2))
{
    string version = key[..2], family = key[2..];
    string dll = version switch
    {
        "1G" => "Experiment",
        "2B" => "Modules.Bench",
        "2C" or "2D" => "Activity.Bench",
        "2E" => "Cases",
        _ => "Spatial.Benchmarks"
    };
    string project = version == "2E" ? "2E/Cases" : version;
    var path = Path.GetFullPath($"scripts/Consolidation{project}/bin/Release/net11.0/{dll}.dll");
    Console.WriteLine($"{key} {path}");
    var context = new AssemblyLoadContext(key, isCollectible:true);
    var resolver = new AssemblyDependencyResolver(path);
    context.Resolving += (ctx,id) => resolver.ResolveAssemblyToPath(id) is string file
        ? ctx.LoadFromAssemblyPath(file) : null;
    string[] input = [family,worker,Path.Combine(folder,key+worker+".jsonl")];
    var entry = context.LoadFromAssemblyPath(path).EntryPoint!;
    if (entry.Invoke(null, [input]) is int code && code != 0) return code;
    context.Unload();
}
return 0;
