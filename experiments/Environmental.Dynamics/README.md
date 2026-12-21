# Environmental Dynamics · ED.1B.3A

This is a private experimental assembly. Build with the repository SDK. Only the optional adapter needs Next. No composition script, game host, occupancy framework or frozen sources are needed to build Dynamics.

~~~powershell
dotnet build experiments/Environmental.Dynamics -c Release
dotnet build experiments/Environmental.Dynamics.Next -c Release
~~~

See [the model contracts](../../docs/ED.1B.3A.md), [measurements](../../docs/ED.1B.3A-performance.md) and [archive](../../archive/Environmental/README.md). State is mutable, private to one simulation owner and single writer. Publish only at accepted boundaries. Do not pass mutable arrays to unrelated readers.

## Reproduction from repository root

Use new output folders and run from the recorded main revision with Windows PowerShell and SDK 11.0.101. The verification host imports test definitions directly from preserved experiments. A fresh clone needs the recovery step to materialize the separate historical controls. The assembly under test never imports them. Archive recovery also verifies the original generated file. Recovery builds its own projects outside the supported solution.

~~~powershell
$env:DOTNET_GCHeapHardLimit='80000000'
$root='artifacts/ed13a'
powershell -NoProfile -ExecutionPolicy Bypass -File archive/Environmental/Recover.ps1 -Destination "$root/frozen" -Verify
if ($LASTEXITCODE) {throw 'recovery'}
$check='experiments/Environmental.Dynamics.Check'
dotnet build $check -c Release
if ($LASTEXITCODE) {throw 'build'}
$exe="$check/bin/Release/net11.0/Comparison.dll"
dotnet experiments/Environmental.Dynamics.Tests/bin/Release/net11.0/Dynamics.Tests.dll "$root/standalone"
if ($LASTEXITCODE) {throw 'standalone'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$check/Evidence.ps1" -Run "$root/standalone"
if ($LASTEXITCODE) {throw 'records'}
foreach($mode in 'contracts','prior','sections','islands') {
    dotnet $exe $mode "$root/rechecked"
    if ($LASTEXITCODE) {throw $mode}
}
powershell -NoProfile -ExecutionPolicy Bypass -File "$check/Timing.ps1" -OutDir "$root/timing"
if ($LASTEXITCODE) {throw 'timing'}
dotnet $exe analyze "$root/timing"
if ($LASTEXITCODE) {throw 'analysis'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$check/Inspector.ps1" -Dir "$root/timing"
~~~

For a different archive destination, pass an absolute path to its experiments directory as the MSBuild HistoryRoot property on the comparison build. The source comparison intentionally fails if a manifest entry changes after this checkpoint. A future change needs a new reviewed baseline. Keep the original capsule and numerical columns intact. Do not compare wall times of verification runs. The two numerical lanes can overlap, the timing workers run serially. No forced GC.

Output map

* standalone writes the original Transport records and an optional frame stream. The test host has no Next dependency. Evidence checks all rows with clock and allocation exclusions documented in its output.
* contracts and prior write to stdout. sections writes one hash over concatenated native little-endian arrays and counters per case. islands writes hourly hashes using the historical fingerprint function. A nonzero exit invalidates a partial file.
* timing writes all attempts into a fresh directory. Analyze compresses measured repetitions to worker medians and paired differences. Inspector embeds the paired CSV in an offline page. The directory retains the raw records and activity logs.
* To exercise compatibility without the verification project use the tested constructors and owned inputs in [Replay](../Environmental.Dynamics.Check/Replay.cs), [Contracts](../Environmental.Dynamics.Check/Contracts.cs) and [Timing](../Environmental.Dynamics.Check/Timing.cs) as examples within the experimental assembly. No public API is being promised.
