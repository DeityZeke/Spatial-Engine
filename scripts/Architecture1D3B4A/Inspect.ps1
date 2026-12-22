param([string]$Root='artifacts/b4a/final',[string]$Output='artifacts/b4a/detail')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$folder=(New-Item -ItemType Directory $Output).FullName
$base=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
foreach($id in 'Next','S64','S256','Phases'){
    if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'insufficient free memory'}
    $source=if($id -eq 'Phases'){'Next'}else{$id}
    $work=(New-Item -ItemType Directory "$base/Report-$id-$([guid]::NewGuid())").FullName
    $src="$base/$source/tree/src"
    Copy-Item "$src/Spatial.Core.Next/*.cs","$src/Shared/CellRayStepper.cs","$PSScriptRoot/Layouts.cs","$base/input/Directory.Build.props","$base/input/global.json" $work
    $flags='SPATIAL_NEXT_STEPPER'
    if($id -like 'S*'){$flags+=';SEG'}
    if($id -ne 'Phases'){
        Copy-Item "$PSScriptRoot/Audit.cs","$PSScriptRoot/Measure.cs" $work
        $arg="$folder/$id"
    }else{
        $arg="$folder/phases.csv"
        Copy-Item "$PSScriptRoot/Phases.cs" $work
        $path="$work/OccupancyWorld.cs"
        $text=[IO.File]::ReadAllText($path)
        $ends=@('bool rescan = false;','int bucket = OccupancyView.Partition(key);','var old = current.Find(key);','var block = edit.Freeze();','if (old.Same(block)) continue;')
        $ends+=@('','','changes[pos++] = new(bucket, new(key, block), old.Present);','b.Record.Key));','var rows = length == 0','new Row[length];','old.AsSpan(i).CopyTo','old.AsSpan(i).CopyTo(rows.AsSpan(k));','Last = new(pos, copied, prior, frozen, rescans, partitions);','Discard();','Volatile.Write(ref current, next);')
        for($i=0;$i -lt $ends.Count;$i++){
            $key=$ends[$i]
            if(!$key){continue}
            if(!$text.Contains($key)){throw $key}
            $marker="Phases.Mark($($i+1));"
            if($i -in 9,11){$text=$text.Replace($key,"$marker $key")}
            else{$text=$text.Replace($key,"$key $marker")}
        }
        [IO.File]::WriteAllText($path,$text)
        $path="$work/OccupancyView.cs"
        $text=[IO.File]::ReadAllText($path).Replace('Rows = (Row[]?[])s.Rows.Clone();','Phases.Mark(6); Rows = (Row[]?[])s.Rows.Clone(); Phases.Mark(7);')
        [IO.File]::WriteAllText($path,$text)
    }
    "<Project Sdk=""Microsoft.NET.Sdk""><PropertyGroup><OutputType>Exe</OutputType><DefineConstants>$flags</DefineConstants></PropertyGroup></Project>"|Set-Content "$work/Detail.csproj"
    dotnet build "$work/Detail.csproj" -c Release --nologo
    if($LASTEXITCODE){throw "build $id"}
    dotnet "$work/bin/Release/net11.0/Detail.dll" $arg
    if($LASTEXITCODE){throw "inspect $id"}
}
$work=(New-Item -ItemType Directory "$base/Reorganization-$([guid]::NewGuid())").FullName
Copy-Item "$base/input/src/Spatial.Core.Next/*.cs","$base/input/src/Shared/CellRayStepper.cs","$PSScriptRoot/Layouts.cs","$PSScriptRoot/Screen.cs","$PSScriptRoot/Reorganization.cs","$base/input/Directory.Build.props","$base/input/global.json" $work
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><StartupObject>Reorganization</StartupObject><OutputType>Exe</OutputType><DefineConstants>SPATIAL_NEXT_STEPPER</DefineConstants></PropertyGroup></Project>'|Set-Content "$work/Reorganization.csproj"
dotnet run --project $work -c Release -- "$folder/reorganization.csv"
if($LASTEXITCODE){throw 'events'}
