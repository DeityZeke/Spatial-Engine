# Reproduce ED.1A

Use the repository root in a clean Windows checkout with SDK 11.0.101, Windows PowerShell and Edge. No Godot, shared runtime build or server needed. Allow 4 GiB free disk for ignored hourly restart files and output. Use a fresh checkout per campaign. Restart paths under artifacts/ed1a are local scratch, shared by all output folders within a checkout. The offline report needs none of them.

[Plan](../../docs/ED.1A-plan.md) · [Results](../../docs/ED.1A.md) · [Timing](../../docs/ED.1A-performance.md) · [Recorded evidence](../../docs/evidence/ed.1a)

```powershell
$p='experiments/Environmental.IslandFidelity'
$e='experiments/Environmental.Island'
$env:ED1_OUT='artifacts/ed1a/results'
$env:DOTNET_GCHeapHardLimit='80000000'
$dll="$p/bin/Release/net11.0/Fidelity.dll"
dotnet build $e -c Release
dotnet build "$p/Control" -c Release
dotnet build $p -c Release
dotnet $dll scalar
foreach ($lane in 'dry','water','readers') { dotnet "$e/bin/Release/net11.0/Island.dll" $lane }
dotnet "$p/Control/bin/Release/net11.0/Control.dll" | Set-Content "$env:ED1_OUT/control.csv" -Encoding ascii
Compare-Object (Import-Csv docs/evidence/ed.1a/baseline.csv) (Import-Csv "$env:ED1_OUT/control.csv") -Property hour,state
```

Require successful builds, controls and an empty comparison. Control links the original ED.0 files and checks 22 archived fields each hour. The A trajectory also checks every historical digest through hour 72. Durations are separate observations. Use one process at a time. Check each exit before proceeding. Series refuses existing case CSVs. The process limit is hexadecimal 80000000 bytes. Stop at 900 seconds per trajectory or 3600 cumulative numerical seconds. Use a quiet machine. Keep the campaign bounded if slower.

```powershell
function Invoke-IslandCases([string]$Cases,[string]$Mode='series') {
    powershell -NoProfile -ExecutionPolicy Bypass -File "$p/Series.ps1" -Binary $dll -Mode $Mode -Cases $Cases
    if ($LASTEXITCODE) { throw "Stopped $Cases" }
}
Invoke-IslandCases 'A720 B72 C168 D72'
```

Run E separately. Expect a nonzero exit with the 50 m/s stop at 43263 s. Retain the 13 valid records. Investigate any different failure before continuing. The archived Warm diagnostic is another intentional failure, described in [the correction note](../../docs/evidence/ed.1a/contrast-correction.txt). Use the two corrected controls below.

```powershell
Invoke-IslandCases 'E72'
```

```powershell
dotnet $dll verify
Invoke-IslandCases 'NoRain72 Sky336 Flat72 Coast168 Dry48 DryFlat24 NoLift48 Short48 Fine24 RH60:48 RH90:48 Terrain72 Exchange72 Drag72 FlatB48 CoastB48 Positive6 Negative6'
Invoke-IslandCases 'acceptedDrag72' drag
Invoke-IslandCases 'worker1:1 worker2:2 worker3:3' bench
dotnet $dll report A B C D E Sky NoRain NoLift Flat Dry DryFlat Coast CoastB FlatB Short Fine RH60 RH90 Terrain Exchange Drag Positive Negative
dotnet $dll paired
dotnet $dll pack A B C D E Drag Exchange Terrain NoRain Sky Flat Coast RH60 RH90
powershell -NoProfile -ExecutionPolicy Bypass -File "$p/VerifyAtlas.ps1" -Replay "$env:ED1_OUT/island.html"
```

The original trajectories used a Release publish of 58bb47f except Positive and Negative after e551f43. The pressure reference display was corrected separately at dead742. The recorded Drag.csv retains two counters that include rejected trials. Use acceptedDrag.csv for accepted impulse and kinetic loss per plan area. A fresh build also fixes those two raw counters. Replaying against all hourly fingerprints checks that the correction leaves physics unchanged. No change to the original ED.0 files. The report consumes saved states without advancing time. Put A first for the default station reference. The later paired command explicitly names both sides.

## Reading the evidence

* Case JSON contains parameters, active count, terrain layer offsets and material IDs in Terrain.cs order. West to east inside south to north, zero based. CSV by case gives per-hour wall and recording ms, phase ticks at the recorded frequency, interval event counts and cumulative steps, solves, extrema and budget gates. Ignore minimum dt at initialization. Cumulative extrema in workers also include the state leading up to their window.
* In profiles, hourly CSVs hold physical state, totals and signed transfers. Gzip CSVs give altitude, station and material partitions. Budgets are per total plan area unless explicitly local. Material storage in mm is a local mean. Material energy relative to 293.15 K includes initial elevation offsets. Difference successive inventories before comparing transfers. Station and material layers are sampled at hour end. Flows, phase amounts and input/output integrate the preceding hour. Empty bounds or ratios indicate unavailable support. Dry solver arrays contain zero water by construction. Use configuration flags to distinguish disabled processes. Peak location has meaning only with positive velocity.
* Summary windows start after hour zero. Daily windows end at 06:00. Daily storedMJ is the day's increment. Hourly storedJ is cumulative. Reversal times are elapsed hours, −1 means absent. In the hourly field contrastKm the units are K·m. Positive shore wind is east. Profiles give upper face speed and flux, while sampled vectors use cell centres. WidthM is the widest east–west active run on the 1200 m plane. Paired widths are contiguous half-maximum spans through the largest sampled positive face anywhere, a separate diagnostic.
* The atlas retains selected times, losslessly compresses quantized display values and embeds hourly and daily text. It reads no external files. Keep the CSVs for analysis. The browser verifier launches its own hidden Edge process with a temporary profile, checks controls and sums decoded liquid and precipitation for every frame against unrounded records within quantization bounds. It writes screenshots beside the replay.
