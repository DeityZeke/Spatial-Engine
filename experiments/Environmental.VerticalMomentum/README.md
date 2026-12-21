# Reproducing ED.1B.1

Windows PowerShell from the root of the environmental-dynamics-1b-1 checkout. .NET SDK 11.0.101. Use a fresh output directory. The project builds independently and links unchanged ED.1A numerical source files and ED.0 Lid.cs. No runtime library references. The historical driver reads the two archived hourly CSVs relative to the repository root. Keep the original files and their names intact.

```powershell
$lab='experiments/Environmental.VerticalMomentum'
$out='artifacts/vertical-'+[guid]::NewGuid().ToString('N')
$exe="$lab/bin/Release/net11.0/Vertical.dll"
$env:DOTNET_GCHeapHardLimit='80000000'
dotnet build "$lab/Vertical.csproj" -c Release
dotnet $exe test
dotnet $exe symmetry "$out/coasts"
dotnet build "$lab/Vertical.csproj" -c Release -p:Order=reverse
dotnet $exe symmetry "$out/coasts"
dotnet build "$lab/Vertical.csproj" -c Release
dotnet $exe run $out
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Timing.ps1" -OutDir "$out/timing"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Analysis.ps1" -OutDir $out
dotnet $exe pack $out "$lab/Viewer.html"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Replay "$out/atmosphere.html"
```

Check each exit status and inspect the stop column before analysis. Do not run the two builds simultaneously. The alternate build wraps the historical substitution only for the flat Order diagnostic. The last step uses headless Edge, an isolated temporary profile and a free loopback port (default 9583). The resulting file itself requires no server. The checked-in [viewer](../../docs/evidence/ed.1b.1/atmosphere.html) already contains all playback data.

## Evidence dictionary

* [Cases](Campaign.cs) pins all inputs. B and C refer to section formulations. CoastB under coasts is the historical 3D refined coast. Times are seconds since the start unless labelled hours. JSONL contains one JSON object per line.
* summary.csv has one row per complete trajectory. Peak W in m/s, when in seconds, position at x centre and top face ASL. Width is contiguous W ≥ half the peak on that plane. Centre weights that segment by W. Down is the most negative W. Onset and reach use W > .01. After uses strictly later times than source cutoff. Low and lowMin are signed extremes including rest at the centre cut averaged over 300 m. Return is the minimum above the low band. MaxLow scans all cuts. Inflow uses both patch edges. Ascent and descent are windward and lee extrema on the ridge. Accel is the largest positive time difference of the spatial maximum divided by dt. Location can change. Zero in unused ridge or patch diagnostics carries no inference.
* q600 and q1200 are upward volume per second per metre alongshore averaged over the entire interval. Positive downward magnitude equals q minus net. Gross heat is the sum of absolute donor transfers of ρ cp θ, in W per metre, net is signed upwards. This reference matters for gross heat. Anomaly uses the donor's local background. Errors are absolute maxima. wall includes instrumentation, observations and partial recording in seconds. Stop is blank on success. Ignore the superseded invalid-signed-gross.csv for heat magnitude.
* ledgers.jsonl stores integrated plane terms, split work in J/m² and impulses in Pa s. Multiply directional Heat and Anomaly accumulators by ρ cp. Rise and Sink in m². Divide integrated quantities by elapsed seconds for mean rates. Divide timer fields by Frequency for seconds.
* series.jsonl includes the forcing, bottom indices, elapsed times, cumulative diagnostics and per-frame samples. Input is prescribed flux, zero for interactive slabs. frames.gz is a single little-endian sequence in series file order then frame order. Each frame contains U, W, θ and p′ as four contiguous float32 arrays of X × Z each, vertical index fastest. Ignore blocked slots. Computation uses doubles. Profiles report per-layer horizontal extrema and top-face absolute W nearest-rank percentiles over open cells including calm, connected runs above .01 in cells delimited by vertical bars, rates and fractions. Tracks record the all-plane centroid and standard deviation weighted by W above .01, instantaneous plane integrals, domain mean lowest 300 m anomaly and pressure jump across the central cut. Zero motion has blank centroid.
* coasts records full 3D alongshore variances and 1200 m plan maps every 15 minutes. Section contains the paired uniform B on the same grid. growth.csv takes hourly W standard deviation and log ratio to the preceding hour when positive. symmetry-pairs.csv compares actual face maps with optional north reflection. sensitivity.csv screens independent refinement pairs. Width qualification additionally requires the cell count and repeated refinement tests.
* timing contains raw worker samples, per-worker medians, summary and settings. First pass 0, warm rehearsal −1, reported repetitions 1–3. Pinned worker 4 is diagnostic. See the [cost report](../../docs/ED.1B.1-performance.md) for timing boundaries. The 2 GiB managed limit is hexadecimal in the scripts. Use a bounded external run time if reproducing on slower systems. Scenario checks guard elapsed time between captures.
