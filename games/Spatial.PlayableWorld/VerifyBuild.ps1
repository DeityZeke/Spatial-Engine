param(
    [string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pw0b/replay',
    [switch]$Film,
    [switch]$Timing
)
$ErrorActionPreference='Stop'
$mode=$env:PW_TEST
$dir=$env:PW_DIR
$clip=$env:PW_CLIP
try{
    dotnet build "$PSScriptRoot/Spatial.PlayableWorld.csproj"
    if($LASTEXITCODE){throw 'Build failed'}
    & $Godot --headless --path $PSScriptRoot --import
    if($LASTEXITCODE){throw 'Import failed'}
    $dest=Join-Path $Output (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
    function Invoke-BuilderCheck([string]$test,[string]$folder,[string]$options){
        $env:PW_DIR=(New-Item -ItemType Directory -Force (Join-Path $dest $folder)).FullName
        $env:PW_TEST=$test
        $env:PW_CLIP=if($Film -and $test -eq 'buildTour'){'1'}else{'0'}
        $file="$env:PW_DIR/$test"
        $proc=Start-Process -FilePath $Godot -ArgumentList "--path `"$PSScriptRoot`" --resolution 1280x720 --disable-vsync --quit-after 20000 $options" -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput "$file.log" -RedirectStandardError "$file.err"
        $log=Get-Content "$file.log" -Raw
        Write-Host $log
        if($proc.ExitCode -or $log -notmatch "$test PASS|BUILD CHECKS PASS" -or (Select-String -Path "$file.err" -Pattern 'ERROR:|Exception')){
            Get-Content "$file.err" -First 14
            throw "$test failed in $dest"
        }
    }
    Invoke-BuilderCheck buildChecks checks '--headless --fixed-fps 60'
    Invoke-BuilderCheck buildVillage village '--fixed-fps 60'
    Invoke-BuilderCheck buildTour tour '--fixed-fps 60'
    Invoke-BuilderCheck buildRestore tour '--fixed-fps 60'
    Invoke-BuilderCheck buildStairs stairs '--fixed-fps 90'
    if($Timing){
        Invoke-BuilderCheck buildScale scale '--headless --fixed-fps 60'
        Invoke-BuilderCheck buildPaced paced '--max-fps 60'
        Invoke-BuilderCheck buildUnlimited unlimited '--max-fps 0'
    }
    Write-Host "Verified $dest"
}finally{
    $env:PW_TEST=$mode
    $env:PW_DIR=$dir
    $env:PW_CLIP=$clip
}
