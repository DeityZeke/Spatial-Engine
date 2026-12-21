# Environmental.Mixing

[Plan](../../docs/ED.1B.2-plan.md) · [Interpretation](../../docs/ED.1B.2.md) · [Timing](../../docs/ED.1B.2-performance.md) · [Checked-in data](../../docs/evidence/ed.1b.2/)

From repository root with the .NET 11 SDK, Windows PowerShell, x64 Edge for offline verification and no other timing campaign running, use

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Mixing/Reproduce.ps1
```

Uses a fresh timestamped artifacts directory. Budget 2 GiB managed, 900 seconds per trajectory and 3600 seconds cumulative numerical work. The script checks elapsed time between commands. The section runner also checks between 300 s intervals. No hard OS watchdog. Use a fresh environment without tiering overrides. The last worker pins JIT options in the child PowerShell process. The browser uses a temporary profile and loopback DevTools port 9627. Open mixing.html directly in Edge or another recent browser supporting DecompressionStream. Only measured combinations can be selected. For paired refinement change Dx then Dz. Use the neutral preset with the 0.08× gain and the tracer preset at 2400 s.

For just the numerical checks from root

```powershell
$env:DOTNET_GCHeapHardLimit='80000000'
dotnet build experiments/Environmental.Mixing -c Release
$dll='experiments/Environmental.Mixing/bin/Release/net11.0/Mixing.dll'
dotnet $dll control
dotnet $dll test
```

Control compiles original Slice, Measurements and Pressure into an aliased assembly, checks SHA256 on LF source and compares archived and fresh states. Current Slice is a controlled copy. Diff against ../Environmental.VerticalMomentum/Slice.cs to see operator placement. Pressure, measurements and historical tests are linked. No runtime changes. Source snapshots 429bd20 and 308a96d contain the pre-mixing parity and first M0 campaign. Current M0 reproduces all non-clock summary columns, planes, tracks, initial, restricted and display records. The initial ledgers precede the extra internal-transfer counters. extended.jsonl contains the paired replay with those counters. Reproduction emits the extended format for both. tests-short-retry.txt and diagnostic.txt preserve preliminary test issues. Supplementary marker capture reproduced marker.csv and line.csv unchanged. Clock costs, console paths and screenshots can vary.

## Reading the evidence

* Keys combine B or C, mixing index 0–3 and a case. Pulse is the default, Coarse/Both/Fine are paired grids. X and Z change one pitch, Step3 and Fine3 halve time. Stable/Neutral change the background. SeedL/R perturb one bottom cell by +10⁻⁵ K. Cell moves the patch by half a pitch. Mirror and Quarter are −/+ quarter. Odd adds a column. Outer doubles width. High doubles lid height. Wide doubles patch width at constant total power.
* base and mixed summary.csv give all-step extrema, first onset, highest face over .01, maximum after cutoff, time-weighted mean of instantaneous maxima, terminal KE, whole-run rates, residuals and the peak row. Units SI per metre span. Q is upward volume per second, net subtracts descent. heat600 is net advected dry static θ relative to 293.15 K, anomaly600 subtracts the reference gradient at the donor, gross600 sums absolute transfers. Add ledger Diff600 / seconds for net dry transport with explicit diffusion. Input is J. Work and KE are J/m² of horizontal domain. Ledger impulse is Pa s. InternalHeat and InternalMix sum unsigned internal face traffic in J. Diff600 and Diff1200 are signed portions. External and residual heat are J/m². Return in summary is historical centre-face U, nearly zero by symmetry. Supplementary return.csv samples layer means on coincident patch edges from display floats in m/s.
* planes.csv has one strongest row plus available fixed faces per time. Widths in metres, Q and Down in m²/s, Runs pipe-separated lengths. Blank means undefined. tracks.csv has section statistics and cumulative transfers. initial.csv samples the bottom layer after step one and W at the first face divided by step two duration. restricted.csv uses zero-based coarse indices. changes.csv gives signed percent differences over absolute first value, blank for small denominators or missing data. Its final two columns are absolute RMS differences over 192 equal supports at 1800 s. The .001 K cutoff for temperature ratio display is supplementary. Always check movement strength before interpreting a width.
* Marker inventory in m² sums to 450000. Above and inside are instantaneous. up600 and down600 are gross cumulative. insideSeconds integrates occupancy fraction including returns. line.csv gives effective diffusivity. Timing CSV definitions are in the [performance notes](../../docs/ED.1B.2-performance.md). *.tmp are intermediate display payloads used by pack, excluded from the checked-in evidence.
