using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var root=Directory.GetCurrentDirectory();
var output=Directory.CreateDirectory(args[1]).FullName;
var tracked=File.ReadLines(args[0]).Select(l=>l.Split('\t')).ToDictionary(x=>x[1],x=>long.Parse(x[0].Split(' ',StringSplitOptions.RemoveEmptyEntries)[3]));
string PathKey(string f)=>Path.GetRelativePath(root,f).Replace('\\','/');
int Lines(string f)=>File.ReadLines(f).Count();
string Join(IEnumerable<string> keys)=>string.Join(" ",keys.Distinct().Order(StringComparer.Ordinal));
StreamWriter Write(string name,string header)
{
    var writer=new StreamWriter(Path.Combine(output,name+".tsv"));writer.WriteLine(header);return writer;
}
var sources=tracked.Keys.Where(f=>f.EndsWith(".cs")).ToDictionary(f=>f,f=>new List<string>());
var counts=sources.Keys.ToDictionary(f=>f,Lines);
var paths=tracked.Keys.Where(f=>f.EndsWith(".csproj")).ToDictionary(f=>Path.GetFileNameWithoutExtension(f));
var projects=paths.Keys.ToDictionary(id=>id,id=>XDocument.Load(paths[id]));
IEnumerable<string> Items(string id,string tag)=>projects[id].Descendants(tag).Select(x=>x.Attribute("Include")!.Value);
string[] Direct(string id)=>Items(id,"ProjectReference").Select(x=>Path.GetFileNameWithoutExtension(x)).ToArray();
var sln=File.ReadAllText("SpatialLab.slnx");
using var table=Write("projects","project\tpath\tsolution\tProjectReference\tprojectClosure\tdeclaredDLLoptions\temittedAssembliesExceptSystem\tfriendGrants\tsources\tlinked\tlinesIncludingLinks\ttopLevelPublicTypes\totherPdbDocuments");
using var symbols=Write("types","project\tnamespace\ttype\tpublicTopLevel\tdeclaredMethodsIncludingAccessors\tfields\tstaticFields");
using var members=Write("imports","consumer\tassembly\ttype\tmember");
foreach(var id in paths.Keys.Order())
{
    string project=paths[id],dir=Path.GetDirectoryName(project)!;
    string dll=id=="Spatial.Viewer"?$"{dir}/.godot/mono/temp/bin/Debug/{id}":$"{dir}/bin/Release/net11.0/{id}";
    using var pdb=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(dll+".pdb"));
    var info=pdb.GetMetadataReader();
    var docs=info.Documents.Select(h=>PathKey(info.GetString(info.GetDocument(h).Name))).ToArray();
    string[] files=docs.Where(sources.ContainsKey).Distinct().ToArray();
    foreach(var f in files)sources[f].Add(id);
    var closure=new HashSet<string>();
    void Walk(string k){foreach(var dep in Direct(k))if(closure.Add(dep))Walk(dep);}
    Walk(id);
    using var pe=new PEReader(File.OpenRead(dll+".dll"));
    var meta=pe.GetMetadataReader();
    string Assembly(AssemblyReferenceHandle handle)=>meta.GetString(meta.GetAssemblyReference(handle).Name);
    var emitted=meta.AssemblyReferences.Select(Assembly).Where(x=>!x.StartsWith("System"));
    foreach(var handle in meta.MemberReferences)
    {
        var m=meta.GetMemberReference(handle);
        if(m.Parent.Kind!=HandleKind.TypeReference)continue;
        var t=meta.GetTypeReference((TypeReferenceHandle)m.Parent);
        if(t.ResolutionScope.Kind!=HandleKind.AssemblyReference)continue;
        string origin=Assembly((AssemblyReferenceHandle)t.ResolutionScope);
        if(paths.ContainsKey(origin))members.WriteLine($"{id}\t{origin}\t{meta.GetString(t.Name)}\t{meta.GetString(m.Name)}");
    }
    int publicCount=0;
    foreach(var h in meta.TypeDefinitions)
    {
        var t=meta.GetTypeDefinition(h);
        if(t.IsNested||meta.GetString(t.Name).StartsWith('<'))continue;
        bool visible=(t.Attributes&TypeAttributes.Public)!=0;
        if(visible)publicCount++;
        int statics=t.GetFields().Count(x=>(meta.GetFieldDefinition(x).Attributes&FieldAttributes.Static)!=0);
        symbols.WriteLine($"{id}\t{meta.GetString(t.Namespace)}\t{meta.GetString(t.Name)}\t{visible}\t{t.GetMethods().Count}\t{t.GetFields().Count}\t{statics}");
    }
    var friends=Items(id,"InternalsVisibleTo").Concat(files.SelectMany(f=>Regex.Matches(File.ReadAllText(f),"InternalsVisibleTo\\(\"([^\"]+)").Select(m=>m.Groups[1].Value)));
    table.WriteLine(string.Join('\t',id,project,sln.Contains(project),Join(Direct(id)),Join(closure),Join(Items(id,"Reference")),Join(emitted),Join(friends),files.Length,
        files.Count(f=>!f.StartsWith(dir.Replace('\\','/')+"/")),files.Sum(f=>counts[f]),publicCount,docs.Length-files.Length));
}
using var inventory=Write("sources","file\tlines\tcompiledIn\tmultiplicity");
foreach(var (file,list) in sources)inventory.WriteLine($"{file}\t{counts[file]}\t{Join(list)}\t{list.Count}");
using var totals=Write("scope","group\tfiles\tgitBlobBytes\tsourceLines");
string Group(string file)
{
    if(file.Contains("evidence/")||file.StartsWith("evidence/"))return "archived-evidence";
    if(file.EndsWith(".cs"))return Path.GetDirectoryName(file)!.Replace('\\','/');
    if(file.EndsWith(".md"))return "markdown";
    if(file.EndsWith(".ps1"))return "powershell";
    return "other";
}
foreach(var g in tracked.GroupBy(p=>Group(p.Key)).OrderBy(g=>g.Key))
    totals.WriteLine($"{g.Key}\t{g.Count()}\t{g.Sum(x=>x.Value)}\t{g.Sum(x=>counts.GetValueOrDefault(x.Key))}");
Console.WriteLine($"{paths.Count} projects, {sources.Count} C# files, {counts.Values.Sum()} lines, shared {sources.Count(p=>p.Value.Count>1)}, unmatched {sources.Count(p=>p.Value.Count==0)}");
