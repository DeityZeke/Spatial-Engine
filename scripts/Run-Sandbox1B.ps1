param([string]$Output = "artifacts/sandbox.1b", [switch]$Rendered,
    [string]$Godot = "D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe")
$ErrorActionPreference = "Stop"
$dir = (New-Item -ItemType Directory -Force "$Output/workers").FullName
if (Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_Tiered') { throw "Clear tiering overrides" }
$proof = @{}
function Invoke-ValidatedWorker($name,$launch,$validate) {
    $path = "$dir/$name.json"
    if (Test-Path $path) { throw "Preserve existing worker $path" }
    foreach ($attempt in 0,1) {
        if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 6MB) { throw "Below 6 GiB available" }
        try {
            & $launch $path
            if ($LASTEXITCODE) { throw "Worker exit $LASTEXITCODE" }
            $data = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
            & $validate $data
            Write-Output "PASS $name"
            return
        } catch {
            $invalid = (New-Item -ItemType Directory -Force "$Output/invalid/$name-$attempt").FullName
            Get-ChildItem -Path "$path*" | Move-Item -Destination $invalid
            $_ | Out-String | Set-Content "$invalid/error.txt"
            if ($attempt -or $_ -match 'proof') { throw }
        }
    }
}
if ($Rendered) {
    . "$PSScriptRoot/Render-Sandbox1B.ps1"
    return
}
$primary = @('compact','mutable','published')
$wide = @('w1-t2','w2-t2','w1-t0','w2-t0')
foreach ($rep in 1..3) {
    foreach ($job in 'A','B','C') {
        $levels = switch ($job) { A {1,10,100,1000} B {1000} C {64,1024,8192} }
        foreach ($level in $levels) {
            $profiles = $primary
            if ($job -eq 'C' -and $level -eq 8192) { $profiles += $wide }
            for ($i=0; $i -lt $profiles.Count; $i++) {
                $backend = $profiles[($i+$rep-1)%$profiles.Count]
                Invoke-ValidatedWorker "$job-$level-$backend-$rep" {
                    param($path)
                    dotnet benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll sandbox.1b $job $backend $level $rep $path
                } {
                    param($r)
                    $scale = if ($job -eq 'A') { $level } else { 1000 }
                    $pop = if ($job -eq 'C') { $level } else { 0 }
                    $own = if ($backend -eq 'mutable') { 'mutable' } else { 'published' }
                    $history = if ($pop -eq 8192 -and $backend -ne 'mutable') { 8 } else { 0 }
                    if ($r.Backend -ne $backend -or $r.Job -ne $job -or $r.Repeat -ne $rep -or $r.Level -ne $level -or
                        $r.Scale -ne $scale -or $r.Bounds.Max.X -ne (512*$scale) -or $r.Seed -ne 71623 -or
                        $r.Ownership -ne $own -or $r.History -ne $history -or $r.Visited -ne $pop -or
                        $r.Timer -ne 'default' -or $r.Diagnostics -ne 'separate' -or $r.Tiered -ne 'default' -or
                        $r.Pgo -ne 'default' -or $r.PrivateMemorySize64 -gt 4GB -or $r.ElapsedMs -le 0 -or
                        ($r.Results | Where-Object { $_.Samples.Count -ne 5 -or $_.Us -le 0 })) { throw "Settings mismatch" }
                    $key = "$job-$pop"
                    $d = $r.Details
                    $rays = @($d.psobject.Properties | Where-Object { $_.Value.Result } | ForEach-Object { $_.Value.Result })
                    $check = @($r.Signature,$r.Occupied,$d.localProof,$d.remoteProof,$d.home.Faces,$d.return.Faces,$rays) | ConvertTo-Json -Depth 8 -Compress
                    if ($proof.ContainsKey($key) -and $proof[$key] -ne $check) { throw "Result proof mismatch" }
                    $proof[$key] = $check
                }
            }
        }
    }
}
