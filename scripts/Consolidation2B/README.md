# Module Lab and reproduction

[2B findings](../../docs/Consolidation.2B.md) · [Public clients](../../examples/Modules.Sample/Program.cs) · [Live workshop](../../examples/Modules.Sample/Room.cs) · [Offline dashboard](../../docs/evidence/consolidation.2b/index.html)

## Run the laboratory

From the repository root with .NET SDK 11 and Godot 4.7.2 Mono

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://ModuleLab.tscn
```

The left room runs intrinsic smoke with full exterior evaluation. The right room uses the selected observations. Click **Hold frame** to replace the left panel with a snapshot of the right. The comparison continues advancing behind it. **Release** restores synchronization. **Heat** pauses or resumes advancement of the temperature provider in both rooms. An older live observation becomes stale. The two provider rows affect the right smoke owner only. Fixed means 1.5 m/s or 60 °C. Zero Celsius cools relative to ambient. Live wind samples the doorway every four smoke steps or on invalidation. The live heat reading comes from the prior committed observation. A shown age of four wind ticks is after the step, before the next acquisition. Missing and Stale withdraw the corresponding influence. They leave intrinsic behavior active.

Use **Step** to apply inputs or **Run** for a five-second experiment. Reset restores the emitter, open door and separate balanced duct. Door and source buttons affect both rooms. The duct illustrates two-cell thermal advection independently of the room's material conduction. Clean view hides diagnostics. Rendering, history toggles and live timing are outside canonical performance measurements. Binaries stay loaded in Godot.

## Use only the needed binaries

Build Release once. [Modules.Sample.csproj](../../examples/Modules.Sample/Modules.Sample.csproj) uses explicit DLL references. For example

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet build examples/Modules.Sample -c Release -p:Route=Carrier -o artifacts/my-air
dotnet artifacts/my-air/Client.Carrier.dll Spatial.Carrier
```

Use an empty output directory per route. See [Clients.ps1](Clients.ps1) for all seven exact commands and runtime allowlists. A consumer can copy the example's statements for one route without the inspection harness. The [object owner](../../src/Spatial.Objects/ObjectIndex.cs) accepts signed half-open bounds and returns total hits, even if the ID span is short. Serialize writes and retain the view for past queries. The [carrier](../../src/Spatial.Carrier/Carrier.cs) copies faces, validates indices, preserves fixed boundary rates and verifies balance before exposing a span. Keep topology, geometry version, units, admissible step, external donor values and quantity accounting with the requesting application. See Duct in Room.cs.

## Rebuild reports without running measurements

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2B/Report.ps1 -Source docs/evidence/consolidation.2b -Dest artifacts/report2b
```

The archive includes one failed first check and its successful correction. Read screens.csv for 2B gates. The common reporter's pairs.csv uses older absolute floors. Never compare different influences as equivalent physics. Each family has its own machine.json or a client allowlist. Client JSONL files derive from checked stdout. Joint timer conversion uses the recorded 10 MHz Windows clock.

## Independent replication

Use fresh paths. The corrected checkout omits the original fixture error. From Windows PowerShell

```powershell
$base='artifacts/modules-new'
$lab='scripts/Consolidation2B'
dotnet build SpatialLab.slnx -c Release
if($LASTEXITCODE){throw 'Build'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Clients.ps1" -Output "$base/clients"
if($LASTEXITCODE){throw 'Clients'}
foreach($tier in 'Quick','Standard','Extended','Research','Visual'){
    powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Run.ps1" -Tier $tier -Output "$base/$tier"
    if($LASTEXITCODE){throw $tier}
}
foreach($tier in 'Quick','Historical'){
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier $tier -Output "$base/verify$tier"
    if($LASTEXITCODE){throw $tier}
}
dotnet run -c Release --project tests/Next.Tests -- proof
dotnet run -c Release --project tests/Next.Tests -- concurrent
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Report.ps1" -Source $base -Dest artifacts/new-report2b
```

Use -Godot to change the executable. For the independent [PE and PDB inventory](../Consolidation2BReport/Inventory.cs), also build Next.Sample and the four standalone experiment samples in Release, with their listed prerequisites. Then run `dotnet run --file scripts/Consolidation2BReport/Inventory.cs -c Release -- artifacts/inventory2b artifacts/modules-new`. The source inventory uses the new clients/bins outputs, deliberately omitted from version control. The measurement harness links Room.cs, the prior timing loop and a copy of the frozen solver with unrelated using directives removed. The new libraries use none of these links.
