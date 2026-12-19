param(
    [string]$Godot = 'D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pw0a',
    [switch]$Timing,
    [switch]$Polish,
    [switch]$CaptureActions
)
$ErrorActionPreference='Stop'
$oldMode=$env:PW_TEST
$oldOutput=$env:PW_DIR
$oldClip=$env:PW_CLIP
try {
    $env:PW_CLIP=if($CaptureActions){'1'}else{'0'}
    $env:PW_DIR=(New-Item -ItemType Directory -Force -Path $Output).FullName
    dotnet build "$PSScriptRoot/Spatial.PlayableWorld.csproj"
    if($LASTEXITCODE){throw 'Build failed'}
    & $Godot --headless --path $PSScriptRoot --import
    if($LASTEXITCODE){throw 'Import failed'}
    function Invoke-WindwardRoute([string]$Mode,[string[]]$Options){
        $env:PW_TEST=$Mode
        $name=if($Mode -eq 'motion'){"motion$($Options[-1])"}else{$Mode}
        $stdout="$env:PW_DIR/$name.log"
        $stderr="$env:PW_DIR/$name.err"
        $proc=Start-Process -FilePath $Godot -ArgumentList "--path `"$PSScriptRoot`" --disable-vsync --quit-after 69000 $($Options -join ' ')" `
            -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru -Wait
        $log=Get-Content $stdout -Raw
        Write-Output $log
        if($proc.ExitCode -or (Select-String -Path $stderr -Pattern 'ERROR:|Exception')){
            Get-Content $stderr -First 12
            throw "$name failed"
        }
        if(!$log -or $log -notmatch 'CHECK entered=True|east slope and recovery checked|LOOKS PASS|actions PASS|motion PASS'){throw "$name incomplete"}
    }
    Invoke-WindwardRoute checks @('--resolution','1024x768','--fixed-fps','60')
    Invoke-WindwardRoute shots @('--resolution','1600x900','--fixed-fps','60')
    if($Polish){
        Invoke-WindwardRoute actions @('--resolution','1280x720','--fixed-fps','90')
        Invoke-WindwardRoute looks @('--resolution','1280x720','--max-fps','0')
        foreach($cap in 60,90,120,144,0){
            Invoke-WindwardRoute motion @('--resolution','1280x720','--max-fps',$cap)
        }
    }
    if($Timing){
        Invoke-WindwardRoute paced @('--resolution','1600x900','--max-fps','60')
        Invoke-WindwardRoute uncapped @('--resolution','1600x900','--max-fps','0')
    }
} finally {
    $env:PW_TEST=$oldMode
    $env:PW_DIR=$oldOutput
    $env:PW_CLIP=$oldClip
}
