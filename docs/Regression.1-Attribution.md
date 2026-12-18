# Regression.1 · Locating the cost of a face transfer

[Investigation](Regression.1.md) · [Source variants](../scripts/Regression1/Variant.ps1) · [All workers](evidence/regression.1/launches.csv)

## What changed

The earlier local comparison found 8.141 versus 12.921 s, including a separate 29.241 s outlier at the suspected transition. It is preserved in artifacts/Consolidation-comparison. All numbers below are from fresh processes.

* **2f6fc2d → 16f7191.** No change to Adaptive.cs. d73a23e and a88f6cc added optional verified-dry exterior skipping, lazy exterior arrays, activation, release, compatibility export and counters, including related changes to replenishment and clearing at retirement. e51cc47 added trusted restoration access. The sealed C3 run has no exterior. Median 8.195 → 8.441 s under the 1B settings.
* **16f7191 → c09383c.** Verified direct parent. Adaptive.cs makes the edge list replaceable, moves clearing into Full, dispatches reconstruction, counts constructed and derived links and extracts a capturing local function. Connectivity.cs adds the mode, reusable spare and dirty slot tables, optional codes, stored and derived contact metrics, ordered enumeration and contact inspection. SmokeField counts derived links and spare capacity. SmokeAudit enumerates all logical contacts. Profile and default Full remain unchanged. Median 8.441 → 13.320 s. All three workers on either side were within 4% of one another on their own revision.
* **c09383c → 2d2f7b1.** Only 7c3ec60 adds the inspection iterator for reconstruction owners. The ordinary loop is unchanged. Fresh 2F median 13.217 s, range 12.986–29.320 s, **unstable**. The high worker consumed comparable CPU to elapsed. Its cumulative pauses were about 2 ms. Its cause remains unresolved. No change in SDK pin, common build settings, Smoke project, Face or Node definition, original fire caller or installed Core. HEAD before the experiment was 2F.

## One-factor screens on 2F

| Change | Advance s | Interpretation |
|---|---:|---|
| R1 / R5 ordinary inline transplant | 8.537 | Recovered with mode branch, mutable edges, all current counters and Hybrid intact |
| R2 captured function taking in Face | 14.365 | No recovery from this parameter change alone |
| R3 instance helper with explicit ref counter | 13.325 | Removing lexical capture alone did not recover |
| R4 shared function with AggressiveInlining | 8.344 | Fastest single screen, no copied numerical source |
| R6 stable span, readonly references | 11.025 | Partial improvement, additional collection lifetime constraint |

One worker per exploratory variant. The 0.193 s R1–R4 gap alone cannot rank them. R1 is already the specialized Full/Patch case. No further variants were needed. The selected proposal uses the R4 source with the current layout, edge ownership and ordinary dispatch. A single source modification restores the old execution pattern on the measured optimized build. The same counters and results rule out a reduction in recorded simulation work.

## What the JIT emitted

Windows x64, .NET 11.0.1. The disassembly workers exercise a short C3 plume repeatedly. Their timings are excluded. The runtime's own machine instructions include vector moves for copying structs. All implementations remain scalar C#.

* [H0 FullOpts](evidence/regression.1/asm-H0-jit-1.asm) emits a 2,981-byte Prepare with direct field loads from each 40-byte element.
* [H2 FullOpts](evidence/regression.1/asm-H2-jit-1.asm) emits 2,422 bytes plus a separate 798-byte local method. Ordinary blocks IG55–56 move 32 bytes and another eight bytes into a stack argument, pass its address in RDX, the receiver in RCX and captured state by address in R8, then call the helper and check the list version. Hybrid has its own call after iterator access. The helper saves five general registers and four XMM registers, reserves 128 bytes, reloads fields and updates the checked counter through RSI. This is stack work without a new heap closure.
* [R1 FullOpts](evidence/regression.1/asm-R1-jit-1.asm) emits 3,447 bytes for Prepare. Only the experimental iterator calls the helper. [R4 FullOpts](evidence/regression.1/asm-R4-jit-1.asm) emits 4,305 bytes with neither call. Ordinary iteration addresses the element directly and loads references, scalars and direction. Some stack stores remain. Relative to H2's two bodies this costs 1,085 additional bytes of generated code in this listing. The source retains one calculation.
* [Default H2](evidence/regression.1/tier-H2-jit-1.asm) includes instrumented Tier 0, OSR and Tier 1 bodies. The final captured Tier 1 Prepare still contains calls. Its larger layout and profile context differ from FullOpts. The probe cannot determine what code was executing at every point in a different, long process.

The source-level trigger was extracting the ordinary calculation into a separately executed helper. The intervention simultaneously changes calls, copies, code layout and register allocation. No independent cycle counts establish the share of each. Bounds/version checks and the list iterator remain. No evidence identifies devirtualization, the mode branch, field layout, a specific spill or PGO alone as the cause. The diagnostic cap excludes R2 disassembly, so whether its readonly parameter eliminated a particular physical copy remains unknown. Dividing complete elapsed by evaluations gives an amortized cost only.
