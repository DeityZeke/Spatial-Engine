# Reuse 1B's two native timing formats and per-window statistics without touching the frozen report.
$ErrorActionPreference='Stop'
$source=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/../../Consolidation1BReport/Program.cs"
$reader=$source.Substring(0,$source.IndexOf('foreach(string csv in Directory.'))
$reader=$reader.Replace('var family=Str(rows[0],"family");','var family=Path.GetFileNameWithoutExtension(file)[..^1];')
$summary=$source.Substring($source.IndexOf('var results=new List<Summary>'))
$summary=$summary.Substring(0,$summary.IndexOf('// Only apply'))
$summary=$summary.Replace('a.Length>=3&&a.All','a.Length==3&&RangeOk(a)&&RangeOk(duplicate)&&a.All')
$types=$source.Substring($source.IndexOf('record Window('))
$here=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/Analysis.txt"
$here.Replace('/*READERS*/',$reader).Replace('/*SUMMARY*/',$summary).Replace('/*TYPES*/',$types) | Set-Content "$PSScriptRoot/obj/Program.cs" -Encoding UTF8
