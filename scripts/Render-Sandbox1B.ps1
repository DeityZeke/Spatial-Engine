# Called by Run-Sandbox1B.ps1 -Rendered. One host per condition.
foreach ($condition in 'original','terrain-compact','terrain-mutable','terrain-published','integrated','timer1','diagnostic') {
    $expanded = $condition -ne 'original'
    $terrain = $condition.StartsWith('terrain-')
    $backend = if ($terrain) { $condition.Substring(8) } else { 'compact' }
    $mode = if ($expanded) { 'expanded' } else { 'ordinary' }
    $trace = $condition -eq 'diagnostic'
    $scoped = $condition -eq 'timer1'
    $options = @("--sandbox-run=$mode","--sandbox-occupancy=$backend","--sandbox-seconds=45")
    if ($expanded) { $options += '--sandbox-expanded' }
    if ($terrain) { $options += '--sandbox-terrain' }
    if ($scoped) { $options += '--sandbox-timer1' }
    if ($trace) { $options += '--sandbox-overlap' } else { $options += '--sandbox-clean' }
    Invoke-ValidatedWorker $condition {
        param($path)
        & $Godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- @options "--sandbox-output=$path" *> "$path.log"
    } {
        param($r)
        $s = $r.Settings
        $seed = if ($expanded) { 71623 } else { 0 }
        $width = if ($expanded) { 1024000 } else { 64 }
        $own = if ($backend -eq "mutable") { "mutable" } else { "published" }
        if ($r.Workload -ne $mode -or $s.Backend -ne $backend -or $s.Expanded -ne $expanded -or
            $s.TerrainOnly -ne $terrain -or $s.Ownership -ne $own -or $s.Seed -ne $seed -or
            $s.Seconds -ne 45 -or $r.Summary.SteadyEnd.ElapsedMs -lt 45000 -or $r.Summary.SteadyEnd.ElapsedMs -gt 46000 -or
            $r.Size.Width -ne $width -or $r.Size.Depth -ne $width -or $s.Bounds.Max.X -ne ($width/2) -or
            $s.PauseTrace -ne $trace -or $s.FaceTrace -ne $trace -or $r.Timer.Scoped -ne $scoped -or
            $r.RuntimeOverrides.DOTNET_TieredCompilation -or $r.RuntimeOverrides.DOTNET_TieredPGO -or
            $r.Viewport -ne '(1440, 930)' -or $r.FrameCap -ne 60 -or $r.Summary.Final.PrivateBytes -gt 4GB) {
            throw "Replay settings mismatch"
        }
        if ($expanded) {
            if ($r.Edits.Count -ne 3 -or $s.Occupied -ne 368122 -or $r.InitialMesh.Demanded -ne 2025 -or
                @($r.Refreshes | Where-Object Stage -eq 'denseReturn').Count -ne 6 -or
                @($r.Refreshes | Where-Object Stage -eq 'warmReturn').Count -ne 5 -or
                ($terrain -and $r.Services.Count) -or (!$terrain -and !$r.Services.Count)) { throw "Incomplete replay" }
            $check = ($r.Refreshes | ForEach-Object { "$($_.Stage) $($_.Work.Prepared) $($_.Work.ExtractedFaces)" }) -join ','
            if ($proof.ContainsKey("render") -and $proof["render"] -ne $check) { throw "Geometry proof mismatch" }
            $proof["render"] = $check
        }
    }
}
