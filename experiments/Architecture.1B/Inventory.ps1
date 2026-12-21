param([string]$Output='artifacts/ar1b/inventory.csv')
$ErrorActionPreference='Stop'
# Count physical, tracked definitions once, including internal research code.
# Public declarations are textual. Nested/partial declarations are not unique CLR types.
$paths=git ls-files 'src/*.cs' 'games/Spatial.PlayableWorld/*.cs' 'experiments/Environmental.Island/*.cs' 'scripts/Consolidation2A/Owners.cs'
$inventory=foreach($group in $paths|Group-Object {($_ -split '/')[1]}){
    $unit=$group.Name
    if($unit -eq 'Spatial.Reference'){continue}
    $body=($group.Group|ForEach-Object {[IO.File]::ReadAllText((Resolve-Path -LiteralPath $_).Path)}) -join [Environment]::NewLine
    $project="src/$unit/$unit.csproj"
    $refs=''
    $bytes=0
    if(Test-Path $project){
        $refs=([regex]::Matches([IO.File]::ReadAllText((Resolve-Path $project).Path),'ProjectReference Include="../([^/]+)')|ForEach-Object {$_.Groups[1].Value}) -join ' '
        $bytes=(Get-Item "src/$unit/bin/Release/net11.0/$unit.dll").Length
    }
    [pscustomobject]@{Unit=$unit;Files=$group.Count;Lines=($body -split "\r?\n").Count;PublicDeclarations=[regex]::Matches($body,'(?m)^\s*public (?:sealed |static |readonly |ref |abstract |partial )*(?:class|struct|enum|interface|record)\b').Count
        FloorUses=[regex]::Matches($body,'\bFloor\(').Count;CheckedUses=[regex]::Matches($body,'\bchecked\b').Count
        GridPointUses=[regex]::Matches($body,'\bGridPoint\b').Count
        References=$refs;ReleaseDLL=$bytes}
}
$inventory|Export-Csv $Output -NoTypeInformation
$original=Get-Content src/Spatial.Core/CellRayStepper.cs
$next=Get-Content src/Spatial.Core.Next/Traversal.cs
if(($original[80..163] -join "\n") -cne ($next[30..113] -join "\n")){throw 'Stepper comparison changed'}
Write-Output 'Identical 84-line suffix from MoveNext to Exit and closing brace.'
