partial class Schedule
{
    static string AssemblyId(string id)=>id switch{
        "Direct" or "Clip"=>"S64Six","Parent" or "Logical"=>"Policy",
        _=>id.StartsWith('W')?"Policy":id};
    static IEnumerable<Case> Cases(bool pilot){
        string[] full=["S64Six","Set","Count","Key","Mask"];
        string[] core=["S64Six","Count","Key","Mask"];
        string[] reads=["Direct","Clip","S64Six","Key","Mask","Parent"];
        string[] sizes=["W4","W8","W16","W32","W64","W128","W256"];
        Case C(string group,string op,int n,int demand,string[] ids,int units=2)=>new($"{group}/{op}/{n}/{demand}",ids,units);
        if(pilot){
            yield return C("pilot","shared",4096,0,["S64Six","Key"]);
            yield return C("pilot","near",4,0,["S64Six","Key"],128);
            yield break;
        }
        foreach(string op in new[]{"isolated","shared","swap","packed","content","coverage","noop"})
            yield return C("publish",op,4096,0,full);
        foreach(var op in new[]{"isolated","shared","swap","content","remote"})
            yield return C("publish",op,65536,0,core);
        foreach(int n in new[]{16,256,1024,16384})yield return C("publish","shared",n,0,core);
        yield return C("original","sparse",4096,0,["Next","S64Six","Count","Key","Mask"]);
        yield return C("original","retire",65536,0,["Next","S64Six","Count","Key","Mask"]);
        yield return C("adverse","collision",4096,0,core);
        foreach(int k in new[]{2,8,32,256,1024})yield return C("batch","burst",4096,k,core);
        yield return C("batch","many",4096,1024,full);
        yield return C("batch","bulkContent",4096,1024,core);
        foreach(string op in new[]{"build","sheetBuild"})foreach(int n in new[]{4096,65536})
            yield return C("creation",op,n,0,core,1);
        foreach(string op in new[]{"axis","perRoot","perStrip","diagonal","follow"})
            yield return C("moving",op,4096,0,core,16);
        yield return C("client","voxel",1,0,["Next","S64Six","Key"],1);
        foreach(string op in new[]{"sweep","shuffle","hot","advance","lookup"})
            yield return C("points",op,65536,0,op=="lookup"?full:core,op is "hot" or "advance"?4096:65536);
        foreach(string op in new[]{"near","early","late","exterior","outside","miss","gap","dense","partial","random"})
            yield return C("rays",op,op=="dense"?4:32,0,reads,op=="random"?128:op is "early" or "near"?128:4);
        foreach(int n in new[]{4,256,4096})yield return C("skip","late",n,0,["Mask","Parent","Logical"],4);
        foreach(string op in new[]{"late","dense","partial"})yield return C("width",op,op=="dense"?4:64,0,sizes,8);
        foreach(string op in new[]{"stable","mixed"})foreach(int q in new[]{0,1,10,100,1000}){
            string[] ids=q<=10?["Clip","S64Six","Key","Mask","Parent"]:["S64Six","Key","Mask","Parent"];
            yield return C("demand",op,4096,q,ids);
        }
        yield return C("demand","variable",4096,100,["Clip","S64Six","Key","Mask","Parent"]);
    }
}
