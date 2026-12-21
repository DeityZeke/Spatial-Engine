# Environmental source index · immediate 3A control

Use the [living experimental owner](../../experiments/Environmental.Dynamics/README.md) for changes. The [original capsule](../Environmental/README.md) stays at ad49eb1. This 54,821-byte overlay supplies only the 37 Dynamics, adapter and verification files at f9c155b5ad21ea423f250481c6542aee11847956. Original sources, linked Core ray input and SDK settings are unchanged between revisions. No Git access is needed to recover both layers. Use a fresh output directory from the checkout root.

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File archive/Environmental.3A/Recover.ps1
~~~

After recovery the original five trees and the separate immediate reference are under artifacts/ed13b/baseline/experiments. The script runs original controls and builds the immediate host. Run the recovered Numerical Tests executable from the main repository root for a new 3A record set. Legacy report commands refer to paths inside the recovered tree. Large archived viewers and inputs stay with their respective Git revisions. For complete historical campaigns needing files outside the two capsules, export the [pinned tree](https://github.com/DeityZeke/Spatial-Engine/tree/f9c155b5ad21ea423f250481c6542aee11847956) into disposable storage. Run historical architecture inventory and rollback scripts at their own recorded revisions since they inspect the then-current Git tree.

| Original experiment | Recovery path relative to experiments | Retained responsibility |
|---|---|---|
| [ED.0](../../docs/ED.0.md) | Environmental.Island | Original atmosphere and lid, three reference clients |
| [ED.1A](../../docs/ED.1A.md) | Environmental.IslandFidelity | Wet fingerprints and original control |
| [ED.1B.1](../../docs/ED.1B.1.md) | Environmental.VerticalMomentum | Vertical momentum comparison |
| [ED.1B.2](../../docs/ED.1B.2.md) | Environmental.Mixing | Mixing controls, historical composition inputs |
| [ED.1B.3](../../docs/ED.1B.3.md) | Environmental.Transport | Preserved generator and transport reference |
| [ED.1B.3A](../../docs/ED.1B.3A.md) | Environmental.Dynamics and siblings | Immediate comparison host and standalone assemblies |

Regenerate the overlay using Git archive with format zip, compression level 9, pinned f9c155b and pathspec `experiments/Environmental.Dynamics*`. Verify the raw SHA-256 recorded in Recover.ps1. Do not overwrite the shipped archives.
