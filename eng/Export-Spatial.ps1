# Export exactly one committed source selection into a fresh directory.
param(
    [ValidateSet('Occupancy','Core','Objects','Volumes','Observations','Foundation','Dynamics','Supported','Compatibility')]
    [string]$Selection='Foundation',
    [Parameter(Mandatory)][string]$Output,
    [string]$Revision='HEAD'
)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/..").Path
$rev=git -C $repo rev-parse --verify "$Revision^{commit}"
if($LASTEXITCODE){throw 'Unknown revision'}
$paths=@('global.json','Directory.Build.props')
if($Selection -in 'Dynamics','Supported'){
    $paths+='experiments/Environmental.Dynamics/Dynamics.csproj','experiments/Environmental.Dynamics/*.cs'
}
$names=switch($Selection){
    Occupancy {'Core.Next'}
    Core {'Core'}
    Objects {'Objects'}
    Volumes {'Objects','Volumes'}
    Observations {'Objects','Volumes','Observations'}
    Foundation {
        $paths+='eng/SpatialLab.Foundation.slnx'
        'Core.Next','Objects','Volumes','Observations'
    }
    Supported {
        $paths+='eng/SpatialLab.Supported.slnx'
        'Core.Next','Objects','Volumes','Observations'
    }
    Compatibility {
        $paths+='eng/SpatialLab.Runtime.slnx'
        # Flow also compiles the HorizontalShelter.cs input from Wind.
        'Core.Next','Objects','Volumes','Observations','Core','Wind','Flow','Thermal','Smoke','Carrier'
    }
}
if($names -contains 'Core' -or $names -contains 'Core.Next'){$paths+='src/Shared/CellRayStepper.cs'}
foreach($name in $names){
    $paths+="src/Spatial.$name/Spatial.$name.csproj"
    $paths+="src/Spatial.$name/*.cs"
}
$dest=(New-Item -ItemType Directory -Path $Output).FullName
$zip=Join-Path $dest 'sources.zip'
git -C $repo archive --format=zip -o $zip $rev -- $paths
if($LASTEXITCODE){throw 'Missing export inputs'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($zip,"$dest/tree")
"Exported $Selection $rev to $dest/tree"
