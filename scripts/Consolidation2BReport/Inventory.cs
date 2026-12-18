using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;
using System.Text.RegularExpressions;

// Run at the repository root after building the solution, viewer, comparison and samples.
string root = Directory.GetCurrentDirectory();
var paths = new[]{"src","experiments","examples","tests","tools","benchmarks"}
    .SelectMany(d=>Directory.GetFiles(d,"*.csproj",SearchOption.AllDirectories))
    .Append("scripts/Consolidation2B/Experiment.csproj")
    .Order(StringComparer.Ordinal).ToArray();
var names = paths.ToDictionary(f=>Path.GetFileNameWithoutExtension(f)!);
string Local(string path) => Path.GetRelativePath(root,path).Replace('\\','/');
string Join(IEnumerable<string> fields) => string.Join(" ",fields.Distinct().Order(StringComparer.Ordinal));
var source = Directory.CreateDirectory(args[0]).FullName;
using var writer = new StreamWriter(Path.Combine(source,"projects.tsv"));
using var sources = new StreamWriter(Path.Combine(source,"sources.tsv"));
using var api = new StreamWriter(Path.Combine(source,"types.tsv"));
writer.WriteLine("id\tproject\tdeclaredProjects\tclosure\tbinaryOptions\temitted\tfriendGrants\tfiles\tlinked\tlines\tnonblank\tpublicTypes\totherTypes\tinterfaces\tpublicMethods");
sources.WriteLine("id\tfile\tlinked\tlines");
api.WriteLine("id\tnamespace\ttype\tvisible\tpublicMethods");
IEnumerable<string> Items(string file,string tag) =>
    XDocument.Load(file).Descendants(tag).Select(e=>(string?)e.Attribute("Include")??"");
IEnumerable<string> Edges(string path) => Items(path,"ProjectReference").SelectMany(s=>
    s=="../../src/*/*.csproj" ? names.Where(x=>x.Value.StartsWith("src")).Select(x=>x.Key)
    : new[]{Path.GetFileNameWithoutExtension(s)!});

foreach(var project in paths)
{
    string name=Path.GetFileNameWithoutExtension(project);
    string dir=Path.GetDirectoryName(project)!;
    string[] ids=name=="Modules.Sample" ? ["Next","Objects","Carrier","Wind","Flow","Thermal","Smoke"] : [name];
    foreach(var id in ids)
    {
        string binary=name switch {
            "Modules.Sample"=>$"{args[1]}/clients/bins/{id}/Client.{id}",
            "Spatial.Viewer"=>$"{dir}/.godot/mono/temp/bin/Debug/{id}",
            "Experiment"=>$"{dir}/bin/Release/net11.0/Modules.Bench",
            _=>$"{dir}/bin/Release/net11.0/{id}"
        };
        using var pe=new PEReader(File.OpenRead(binary+".dll"));
        var metadata=pe.GetMetadataReader();
        using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(binary+".pdb"));
        var pdb=symbols.GetMetadataReader();
        var files=pdb.Documents.Select(h=>Local(pdb.GetString(pdb.GetDocument(h).Name)))
            .Where(s=>!s.Contains("/obj/")&&!s.Contains("/.godot/")&&s.EndsWith(".cs")&&File.Exists(s))
            .Distinct().Order(StringComparer.Ordinal).ToArray();
        int lines=0,nonblank=0,linked=0;
        string label=name=="Modules.Sample"?"Client."+id:name;
        foreach(string file in files)
        {
            bool link=!file.StartsWith(Local(dir)+"/");
            var content=File.ReadAllLines(file);
            if(link)linked++;
            lines+=content.Length;
            nonblank+=content.Count(l=>!string.IsNullOrWhiteSpace(l));
            sources.WriteLine($"{label}\t{file}\t{link}\t{content.Length}");
        }
        var closure=new HashSet<string>();
        void Walk(string f){foreach(var edge in Edges(f))if(closure.Add(edge))Walk(names[edge]);}
        Walk(project);
        var friends=Items(project,"InternalsVisibleTo").Concat(files.SelectMany(f=>
            Regex.Matches(File.ReadAllText(f),"InternalsVisibleTo\\(\"([^\"]+)").Select(m=>m.Groups[1].Value)));
        var emitted=metadata.AssemblyReferences.Select(h=>metadata.GetString(metadata.GetAssemblyReference(h).Name)).Where(s=>!s.StartsWith("System"));
        int pub=0,other=0,interfaces=0,methods=0;
        foreach(var h in metadata.TypeDefinitions)
        {
            var t=metadata.GetTypeDefinition(h);
            string type=metadata.GetString(t.Name);
            if(type.StartsWith('<'))continue;
            bool visible=(t.Attributes&TypeAttributes.VisibilityMask) is TypeAttributes.Public or TypeAttributes.NestedPublic;
            if(visible)pub++;else other++;
            if(t.Attributes.HasFlag(TypeAttributes.Interface))interfaces++;
            int count=t.GetMethods().Count(k=>{
                var a=metadata.GetMethodDefinition(k).Attributes;
                return (a&MethodAttributes.MemberAccessMask)==MethodAttributes.Public&&!a.HasFlag(MethodAttributes.SpecialName);
            });
            if(visible)methods+=count;
            api.WriteLine($"{label}\t{metadata.GetString(t.Namespace)}\t{type}\t{visible}\t{count}");
        }
        writer.WriteLine($"{label}\t{Local(project)}\t{Join(Edges(project))}\t{Join(closure)}\t{Join(Items(project,"Reference"))}\t{Join(emitted)}\t{Join(friends)}\t{files.Length}\t{linked}\t{lines}\t{nonblank}\t{pub}\t{other}\t{interfaces}\t{methods}");
    }
}
