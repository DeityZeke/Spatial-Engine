param(
    [string]$Godot='D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
    [string]$Output='artifacts/pwc/replay',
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
    function Invoke-SurveyCheck([string]$test,[string]$folder,[string]$options){
        $env:PW_DIR=(New-Item -ItemType Directory -Force (Join-Path $dest $folder)).FullName
        $env:PW_TEST=$test
        $env:PW_CLIP=if($Film -and $test -eq 'buildSurvey'){'1'}else{'0'}
        $file="$env:PW_DIR/$test"
        $proc=Start-Process -FilePath $Godot -ArgumentList "--path `"$PSScriptRoot`" --resolution 1920x1080 --disable-vsync --quit-after 20000 $options" -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput "$file.log" -RedirectStandardError "$file.err"
        $log=Get-Content "$file.log" -Raw
        Write-Host $log
        if($proc.ExitCode -or $log -notmatch "$test PASS|BUILD CHECKS PASS" -or (Select-String -Path "$file.err" -Pattern 'ERROR:|Exception')){
            Get-Content "$file.err" -First 14
            throw "$test failed in $dest"
        }
    }
    Invoke-SurveyCheck buildSurveyChecks checks '--headless --fixed-fps 60'
    Invoke-SurveyCheck buildSurvey demo '--fixed-fps 60'
    Invoke-SurveyCheck buildSurveyRestore demo '--fixed-fps 60'
    if($Timing){
        Invoke-SurveyCheck buildSurveyPaced paced '--max-fps 60'
        Invoke-SurveyCheck buildSurveyUnlimited unlimited '--max-fps 0'
    }
    Write-Host "Verified $dest"
}finally{
    $env:PW_TEST=$mode
    $env:PW_DIR=$dir
    $env:PW_CLIP=$clip
}
