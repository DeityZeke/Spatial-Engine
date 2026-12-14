[CmdletBinding()]
param([string]$Directory = 'artifacts/sandbox.1a',
      [string[]]$Names = @('clean','timer1','faces','movement','standard-1','standard-2','standard-3'))
$ErrorActionPreference = 'Stop'

function Get-Distribution([double[]]$Values) {
    if (!$Values.Count) { return @{ Count = 0 } }
    [Array]::Sort($Values)
    [ordered]@{
        Count = $Values.Count
        Median = $Values[[Math]::Ceiling($Values.Count * .5) - 1]
        P95 = $Values[[Math]::Ceiling($Values.Count * .95) - 1]
        P99 = $Values[[Math]::Ceiling($Values.Count * .99) - 1]
        Maximum = $Values[-1]
    }
}

# Sort and merge wall-clock ranges before adding time, even if two edits shared one draw.
function Get-UnionDuration($Intervals) {
    $last = [double]::NegativeInfinity
    $total = 0.0
    foreach ($span in ($Intervals | Sort-Object { $_.Begin })) {
        $total += [Math]::Max(0.0, $span.End - [Math]::Max($last, $span.Begin))
        $last = [Math]::Max($last, $span.End)
    }
    $total
}

function Get-Overlap($Intervals, $Pauses) {
    $hits = 0
    $intersections = foreach ($span in $Intervals) {
        $matched = $false
        foreach ($pause in $Pauses) {
            $begin = [Math]::Max($span.Begin, $pause.StartMs)
            $end = [Math]::Min($span.End, $pause.StartMs + $pause.DurationMs)
            if ($end -le $begin) { continue }
            $matched = $true
            @{ Begin = $begin; End = $end }
        }
        if ($matched) { $hits++ }
    }
    [ordered]@{ Slow = @($Intervals).Count; Intersecting = $hits
        SlowMs = Get-UnionDuration $Intervals
        PauseMs = Get-UnionDuration @($intersections)
    }
}

function Get-RefreshStats($Refreshes, [double]$TicksPerMs) {
    $result = [ordered]@{}
    $result.Total = Get-Distribution @($Refreshes | ForEach-Object { ($_.Work.Finished - $_.Work.Started) / $TicksPerMs })
    foreach ($phase in 'Discovery','Reconcile','Occupancy','Surface','Build','Submit','Retirement') {
        $name = $phase + 'Ticks'
        $result[$phase] = Get-Distribution @($Refreshes | ForEach-Object { $_.Work.$name / $TicksPerMs })
    }
    $result
}

$reports = foreach ($name in $Names) {
    $path = Join-Path $Directory "$name.json"
    if (Test-Path -LiteralPath "$path.gz") {
        $file = [IO.File]::OpenRead("$path.gz")
        try {
            $stream = [IO.Compression.GZipStream]::new($file, [IO.Compression.CompressionMode]::Decompress)
            $reader = [IO.StreamReader]::new($stream)
            try { $r = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
        } finally { $file.Dispose() }
    } elseif (Test-Path -LiteralPath $path) {
        $r = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    } else { continue }
    $begin = $r.Summary.Start
    $end = $r.Summary.SteadyEnd
    $ticks = $r.TickFrequency / 1000.0
    $refresh = @($r.Refreshes)
    $edits = [ordered]@{}
    foreach ($stage in ($r.Edits | Group-Object Stage)) {
        $edits[$stage.Name] = [ordered]@{ Draw = Get-Distribution $stage.Group.UntilPostDrawMs
            Rebuilt = @($stage.Group.Rebuilt | Sort-Object -Unique) }
    }
    $phases = [ordered]@{}
    foreach ($group in ($refresh | Group-Object Stage)) {
        $phases[$group.Name] = Get-RefreshStats $group.Group $ticks
    }
    $overlap = $null
    if ($r.Pauses.Available) {
        $spans = [ordered]@{
            Frames = @($r.Frames | Where-Object { $_.Stage -ne 'retirement' -and $_.FrameMs -ge 20 } |
                ForEach-Object { @{ Begin = $_.ElapsedMs - $_.FrameMs; End = $_.ElapsedMs } })
            Edits = @($r.Edits | Where-Object UntilPostDrawMs -ge 5 |
                ForEach-Object { @{ Begin = $_.AtMs; End = $_.AtMs + $_.UntilPostDrawMs } })
            Preparation = @($refresh | ForEach-Object {
                $duration = ($_.Work.Finished - $_.Work.Started) / $ticks
                if ($duration -ge 2) { @{ Begin = $_.AtMs; End = $_.AtMs + $duration } }
            })
            Faces = @($r.FaceIntervals | Where-Object DurationMs -ge 1 |
                ForEach-Object { @{ Begin = $_.AtMs; End = $_.AtMs + $_.DurationMs } })
            Writer = @($r.Services | Where-Object { $_.Stage -ne 'retirement' -and $_.Milliseconds -ge 2 } |
                ForEach-Object { @{ Begin = $_.AtMs - $_.Milliseconds; End = $_.AtMs } })
        }
        $overlap = [ordered]@{}
        if (!$r.FaceIntervals.Count) { $spans.Remove('Faces') }
        foreach ($key in $spans.Keys) { $overlap[$key] = Get-Overlap $spans[$key] $r.Pauses.Events }
    }
    [ordered]@{
        Name = $name
        ScopedTimer = $r.Timer.Scoped
        TracedFaces = $r.FaceIntervals.Count
        ElapsedMs = $end.ElapsedMs
        CpuMs = $end.ProcessCpuMs - $begin.ProcessCpuMs
        MiBPerSecond = ($end.Allocated - $begin.Allocated) / 1MB * 1000 / $end.ElapsedMs
        Collections = @(($end.Gen0 - $begin.Gen0),($end.Gen1 - $begin.Gen1),($end.Gen2 - $begin.Gen2))
        PauseMs = $end.TotalPauseMs - $begin.TotalPauseMs
        InitialMs = ($r.InitialMesh.Finished - $r.InitialMesh.Started) / $ticks
        Frame = $r.Summary.Frame
        EditToDraw = $r.Summary.EditToPostDraw
        EditStages = $edits
        Refresh = Get-RefreshStats $refresh $ticks
        RefreshStages = $phases
        ReentryMs = Get-Distribution @($refresh | Where-Object { $_.Work.Entered -gt 0 -and $_.Work.Left -eq 0 } |
            ForEach-Object { ($_.Work.Finished - $_.Work.Started) / $ticks })
        PeakPrepared = ($refresh.Work.Prepared | Measure-Object -Maximum).Maximum
        Created = ($refresh.Work.Created | Measure-Object -Sum).Sum
        Retired = ($refresh.Work.Retired | Measure-Object -Sum).Sum
        FinalPrepared = $refresh[-1].Work.Prepared
        Overlap = $overlap
    }
}
$file = Join-Path (Resolve-Path -LiteralPath $Directory).Path 'summary.json'
[IO.File]::WriteAllText($file, ($reports | ConvertTo-Json -Depth 9))
