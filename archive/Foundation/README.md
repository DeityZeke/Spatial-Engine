# Environmental.Foundation lab · EF.0 through EF.3C

Frozen reference for room circulation, pressure, transport and grouping. [Index](../README.md) · [Manifest](manifest.json) · [Files and hashes](files.csv) · [Original evidence inputs](evidence.csv) · [Findings](../../docs/RESEARCH.md)

Use Windows PowerShell and .NET SDK 11.0.101 in a clean checkout. Choose an absent destination. Default recovery checks hashes, reconstructs the original relative paths, validates the retained data, builds each of 13 independent Release hosts and runs a representative original numerical job per host. It checks the declared CSV against stored output after newline normalization and invokes the 11 original evidence verifiers. No timing campaign, Git access, game installation or active implementation is needed. Use `-SourceOnly` for integrity-checked extraction alone.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File archive/Foundation/Recover.ps1 -Destination artifacts/ef-history
```

`sources.zip` contains the original SpatialLab implementation at af6ce69. No third-party code or license change is introduced. Keep the manifest and scripts with the ZIP. For standalone verification supply the directory containing the ef.* folders via `-Evidence`. See evidence.csv for every required CSV, HTML and text file. Retain all original dashboards and measurements in docs/evidence. The ZIP includes historical README files with original working-directory assumptions. Run the listed project operations from the extracted root. Old full campaign scripts can use Git to identify the original checkout and create timing datasets. Use the historical revision for those campaigns and their report links.

### Build and witness contracts

Use `dotnet build experiments/Environmental.<host> -c Release` followed by `dotnet experiments/Environmental.<host>/bin/Release/net11.0/<project>.dll <new-output>` and the options from manifest.json. Project equals host except Foundation builds EF.dll. No generator beyond SDK metadata, implicit usings and target framework attributes. Target net11.0. The recovered csproj files define the exact link sets. Use the entire unit to keep them intact.

* Foundation references Core.Next, Flow, Carrier, HeatRoom sources and the WindScene fixture. Flow uses Core and HorizontalShelter. Both Core projects use the shared ray stepper.
* Rooms and Coupling supply shared reference code for the convergence and pressure suite. Hierarchy also uses Flow. Features, Observations and Transit share earlier source and Core/Next inputs. Observations also uses Flow. Condensation links Transit and pressure inputs.
* Grouping uses Rooms, Coupling and Convergence. MovementReuse combines these and Grouping with ThroughFlow. These are experimental formulations. [EF.2H](../../docs/EF.2H.md) preserves failures of room condensation. [EF.3C](../../docs/EF.3C.md) preserves the stale heat feedback error above 10 K and loss of savings with frequent changes. Numeric controls are tied to the original platform. A discrepancy on another runtime needs investigation.

### Rollback

Recover into an empty folder. Copy **only** rows with restore=True from that folder to the same relative paths in a separate empty staging directory. Compare SHA-256 and original membership, then review for collisions before restoring missing paths. Never overwrite living shared sources. [Test-Archive.ps1](../../scripts/Architecture1D3B3/Test-Archive.ps1) exercises this against the original commit and demonstrates missing and corrupted bundle rejection. Rebuild the restored projects. For complete historical reproduction use the ZIP's pinned dependencies. Recovery adds storage and cannot reclaim Git history.
