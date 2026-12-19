# Environmental.Foundation.2G

Isolated .NET 11 research executable. Run from the repository root in PowerShell. [Plan](../../docs/EF.2G-plan.md) · [Report](../../docs/EF.2G.md) · [Offline dashboard](../../docs/evidence/ef.2g/visual.html).

```powershell
$lab = 'experiments/Environmental.Transit'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Evidence docs/evidence/ef.2g
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Run.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Report.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1"
dotnet build SpatialLab.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output artifacts/ef2g/ordinary
```

Check each exit status. Default destination is artifacts/ef2g/replay. Supply a fresh -Root to Run and Report and the same -Evidence to Verify when retaining prior results. Open visual.html locally. No server, Godot or network required. Timings vary. Run sequentially without concurrent benchmarks. All four timing processes include their own warmup. The pinned directory disables tiering and PGO, with no affinity setting. Each process has a five minute watchdog.

* Attribution.cs replays the five old models and 13 passive B controls. regions and zones cover overlapping supports. door records amounts per 0.1 s interval, including smoke transfer in each direction, signed internal movement into low B, directional air volumes and net heat. Divide by 0.1 for rates. velocity is already a rate per nominal half area. isolation records cumulative direct entry and the rest of the lower ledger including return. Zero arrival means never observed.
* Duct.cs compares a quantum oracle, ordered composition and mixed sections. duct front times use bin starts, quantiles and pulse rows use bin ends. The three local values in pulse are unavailable for Exact (−1). Room threshold times are step ends. Fixed release edges split steps when needed. The receiving consumer takes accumulated marker every fourth step.
* Rooms.cs links the prior Feature and detailed drivers. quality and held are per replay, room and heldTrace sample each second, slices and heldSlices sample mid-depth at selected events. Blank means unavailable or inapplicable. Liner has no room B. Width codes 0/1/2 denote closed/0.5/1 m. ready and transit divide both rooms' smoke by donor eligibility. Air rates are instantaneous m³/s, ab and ba cumulative smoke. See the linked EF.2E Score for threshold and consumer definitions.
* Persistence.cs checks bridge carrier and A-origin volumes, contention, a separate 100 m journey, exact-history growth and serial outlet distributions. One-based room number is the outlet of a prefix of the same eight-region through-flow. history, chain and duct timing columns are instrumented diagnostics.
* Timing.cs writes host settings, raw runtime, pipes and world rows. Three repeats per ordinary worker, three ordinary workers and one controlled process. Report takes within-worker column medians then medians of ordinary medians. Never sum independently timed columns. World registration includes initialization. Queries use a synchronous direct lease or an immutable bin-centre copy. Verification covers archived tables and analytical comparisons. Executable assertions also check internal steps, capacity exhaustion, complete drain and cache retirement.
