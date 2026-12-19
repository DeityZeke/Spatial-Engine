param(
    [string]$Godot = 'D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pw0a',
    [switch]$Timing
)
$ErrorActionPreference='Stop'
$oldMode=$env:PW_TEST
$oldOutput=$env:PW_DIR
try {
    $env:PW_DIR=(New-Item -ItemType Directory -Force -Path $Output).FullName
    dotnet build "$PSScriptRoot/Spatial.PlayableWorld.csproj"
    if($LASTEXITCODE){throw 'Build failed'}
    & $Godot --headless --path $PSScriptRoot --import
    if($LASTEXITCODE){throw 'Import failed'}
    function Invoke-WindwardRoute([string]$Mode,[string[]]$Options){
        $env:PW_TEST=$Mode
        & $Godot --path $PSScriptRoot --disable-vsync --quit-after 69000 @Options |
            Tee-Object -FilePath "$env:PW_DIR/$Mode.log"
        if($LASTEXITCODE){throw "$Mode failed"}
        $log=Get-Content "$env:PW_DIR/$Mode.log" -Raw
        if($log -notmatch 'CHECK entered=True|east slope and recovery checked'){throw "$Mode incomplete"}
    }
    Invoke-WindwardRoute checks @('--resolution','1024x768','--fixed-fps','60')
    Invoke-WindwardRoute shots @('--resolution','1600x900','--fixed-fps','60')
    if($Timing){
        Invoke-WindwardRoute paced @('--resolution','1600x900','--max-fps','60')
        Invoke-WindwardRoute uncapped @('--resolution','1600x900','--max-fps','0')
    }
} finally {
    $env:PW_TEST=$oldMode
    $env:PW_DIR=$oldOutput
}
