# ED.1B.3B.1 · performance comparison plan

Frozen after corrective implementation 07b523c and before timing. The faults were reproduced on bb9680a. Require live restart conservation, unaltered continuation, actual terrain support, exact half-open boundaries, independent axis expectations and historical numerical parity. No change to time integration or pressure.

Repeat the [3B matrix and gates](ED.1B.3B-plan.md) once. Use an isolated comparison build with the Immediate project source directory overridden to the bb9680a Dynamics export. Preserve the existing Wind binary control. Compare the new direct client with both this rerun and [stored 3B Direct results](evidence/ed.1b.3b/timing/medians.csv). Stored 3B Frozen and Direct give 3A and 3B context respectively. Do not treat different runs as paired trials.

Focus on physical reload, held reads, publication, retained frames and complete atmospheric jobs. Keep point and mask clients separate. Same-state reload isolates operation overhead. Never time an incorrect rollback or invalid lookup as equivalent service. Use the 3B thresholds for the paired lane. Check correctness and report costs even if the corrected path costs more. Keep the architecture, pressure and inventory campaigns separate.
